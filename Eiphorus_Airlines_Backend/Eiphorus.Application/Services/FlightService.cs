using Eiphorus.Application.DTOs.Flights;
using Eiphorus.Application.Interfaces;
using Eiphorus.Application.Mapping;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Application.Services;

/// <summary>
/// Uçuş arama ve listeleme servis implementasyonu.
/// </summary>
public class FlightService : IFlightService
{
    private readonly IFlightRepository _flightRepository;
    private readonly IRepository<Airport> _airportRepository;
    private readonly ISeatSeedingService _seatSeedingService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<FlightService> _logger;

    public FlightService(
        IFlightRepository flightRepository,
        IRepository<Airport> airportRepository,
        ISeatSeedingService seatSeedingService,
        IUnitOfWork unitOfWork,
        ILogger<FlightService> logger)
    {
        _flightRepository = flightRepository;
        _airportRepository = airportRepository;
        _seatSeedingService = seatSeedingService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<IEnumerable<FlightResponse>> SearchFlightsAsync(
        FlightSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.FromCode) ||
            string.IsNullOrWhiteSpace(request.ToCode))
            throw new ArgumentException("Departure and arrival airport codes are required.");

        if (!Enum.TryParse<CabinClass>(
                request.TravelClass.Replace(" ", ""),
                ignoreCase: true,
                out var cabinClass))
            throw new ArgumentException($"Invalid travel class: {request.TravelClass}");

        // Parse trip type — "round-trip" → RoundTrip, anything else → OneWay
        var tripType = string.Equals(request.TripType, "round-trip", StringComparison.OrdinalIgnoreCase)
            ? TripType.RoundTrip
            : TripType.OneWay;

        _logger.LogInformation(
            "SEARCH: fromCode={From} toCode={To} date={Date} class={Class} passengers={Pax} tripType={TripType}",
            request.FromCode, request.ToCode, request.DepartureDate, cabinClass, request.Passengers, tripType);

        // Search flights — repository filters by status, route, date, cabin price, AND trip type
        var flights = await _flightRepository.SearchFlightsAsync(
            request.FromCode,
            request.ToCode,
            request.DepartureDate,
            cabinClass,
            tripType,
            cancellationToken);

        var flightList = flights.ToList();

        _logger.LogInformation(
            "SEARCH RESULT: {Count} flight(s) found for {From} -> {To} on {Date}",
            flightList.Count, request.FromCode, request.ToCode, request.DepartureDate);

        // Map to response — price is calculated per cabin class
        return flightList.Select(f =>
        {
            var price = cabinClass switch
            {
                CabinClass.Economy        => f.PriceEconomy ?? 0,
                CabinClass.PremiumEconomy => f.PricePremiumEconomy ?? 0,
                CabinClass.Business       => f.PriceBusiness ?? 0,
                CabinClass.First          => f.PriceFirst ?? 0,
                _                         => 0
            };
            return f.ToResponse(price);
        });
    }

    public async Task<FlightResponse?> GetFlightByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var flight = await _flightRepository.GetByIdAsync(id, cancellationToken);
        return flight?.ToResponse();
    }

    public async Task<IEnumerable<FlightResponse>> GetAllFlightsAsync(
        CancellationToken cancellationToken = default)
    {
        var flights = await _flightRepository.GetAllAsync(cancellationToken);
        return flights.Select(f => f.ToResponse());
    }

    public async Task<IEnumerable<FlightResponse>> GetFlightsByDateAndRouteAsync(
        string departureCode,
        string arrivalCode,
        DateOnly flightDate,
        CancellationToken cancellationToken = default)
    {
        // Get all airports to find IDs by codes
        var airports = await _airportRepository.GetAllAsync(cancellationToken);
        
        var departureAirport = airports.FirstOrDefault(a => 
            a.Code.Equals(departureCode, StringComparison.OrdinalIgnoreCase));
        var arrivalAirport = airports.FirstOrDefault(a => 
            a.Code.Equals(arrivalCode, StringComparison.OrdinalIgnoreCase));

        if (departureAirport == null || arrivalAirport == null)
            return Enumerable.Empty<FlightResponse>();

        // Use repository method with airport IDs
        var flights = await _flightRepository.GetFlightsByDateAndRouteAsync(
            departureAirport.Id,
            arrivalAirport.Id,
            flightDate,
            cancellationToken);

        // Filter by bookable statuses
        var bookableFlights = flights.Where(f =>
            f.Status == FlightStatus.Scheduled || f.Status == FlightStatus.Delayed);

        return bookableFlights.Select(f => f.ToResponse());
    }

    public async Task<bool> HasAvailableSeatsAsync(
        int flightId,
        int requiredSeats = 1,
        CancellationToken cancellationToken = default)
    {
        var flight = await _flightRepository.GetByIdAsync(flightId, cancellationToken);
        
        if (flight == null)
            return false;

        return flight.AvailableSeats >= requiredSeats &&
               (flight.Status == FlightStatus.Scheduled || flight.Status == FlightStatus.Delayed);
    }

    public async Task<FlightResponse> CreateFlightAsync(
        CreateFlightRequest request,
        CancellationToken cancellationToken = default)
    {
        // Parse and validate trip type
        if (!Enum.TryParse<TripType>(request.TripType, ignoreCase: true, out var tripType))
            throw new ArgumentException($"Invalid trip type: {request.TripType}");

        // Parse and validate flight status
        if (!Enum.TryParse<FlightStatus>(request.Status, ignoreCase: true, out var status))
            throw new ArgumentException($"Invalid flight status: {request.Status}");

        // Parse dates and times
        if (!DateOnly.TryParse(request.FlightDate, out var flightDate))
            throw new ArgumentException("Invalid flight date format");

        if (!TimeOnly.TryParse(request.DepartureTime, out var departureTime))
            throw new ArgumentException("Invalid departure time format");

        if (!TimeOnly.TryParse(request.ArrivalTime, out var arrivalTime))
            throw new ArgumentException("Invalid arrival time format");

        // Parse legacy dates if provided
        DateOnly operationStartDate = flightDate;
        DateOnly operationEndDate = flightDate;

        if (!string.IsNullOrWhiteSpace(request.OperationStartDate) && 
            DateOnly.TryParse(request.OperationStartDate, out var parsedStart))
            operationStartDate = parsedStart;

        if (!string.IsNullOrWhiteSpace(request.OperationEndDate) && 
            DateOnly.TryParse(request.OperationEndDate, out var parsedEnd))
            operationEndDate = parsedEnd;

        // Create flight entity
        var flight = new Flight
        {
            Airline = request.Airline,
            FlightNumber = request.FlightNumber,
            FlightDate = flightDate,
            RouteFrom = request.RouteFrom,
            RouteTo = request.RouteTo,
            DepartureTime = departureTime,
            ArrivalTime = arrivalTime,
            DurationMinutes = request.DurationMinutes,
            PriceCurrency = request.PriceCurrency,
            PriceEconomy = request.PriceEconomy,
            PricePremiumEconomy = request.PricePremiumEconomy,
            PriceBusiness = request.PriceBusiness,
            PriceFirst = request.PriceFirst,
            TripType = tripType,
            Status = status,
            Stops = request.Stops,
            AvailableSeats = request.AvailableSeats,
            TotalSeats = request.TotalSeats,
            AircraftId = request.AircraftId,
            DepartureAirportId = request.DepartureAirportId,
            ArrivalAirportId = request.ArrivalAirportId,
            OperationStartDate = operationStartDate,
            OperationEndDate = operationEndDate,
            DaysOfWeekJson = request.DaysOfWeekJson ?? "[]",
            CreatedAt = DateTime.UtcNow
        };

        // Handle round-trip return leg
        if (tripType == TripType.RoundTrip)
        {
            if (string.IsNullOrWhiteSpace(request.ReturnFlightDate))
                throw new ArgumentException("Return flight date is required for round-trip flights");

            if (!DateOnly.TryParse(request.ReturnFlightDate, out var returnFlightDate))
                throw new ArgumentException("Invalid return flight date format");

            if (!TimeOnly.TryParse(request.ReturnDepartureTime, out var returnDepartureTime))
                throw new ArgumentException("Invalid return departure time format");

            if (!TimeOnly.TryParse(request.ReturnArrivalTime, out var returnArrivalTime))
                throw new ArgumentException("Invalid return arrival time format");

            flight.ReturnFlightDate = returnFlightDate;
            flight.ReturnDepartureTime = returnDepartureTime;
            flight.ReturnArrivalTime = returnArrivalTime;
            flight.ReturnDurationMinutes = request.ReturnDurationMinutes;
            flight.ReturnDepartureAirportId = request.ReturnDepartureAirportId;
            flight.ReturnArrivalAirportId = request.ReturnArrivalAirportId;
        }

        // Save to database
        await _flightRepository.AddAsync(flight, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Created new flight: {FlightNumber} from {From} to {To} on {Date}",
            flight.FlightNumber, flight.RouteFrom, flight.RouteTo, flight.FlightDate);

        // Reload with navigation properties (including Aircraft and Cabins)
        var created = await _flightRepository.GetByIdAsync(flight.Id, cancellationToken);
        
        // Generate seats for the new flight based on aircraft cabin configuration
        if (created?.Aircraft != null)
        {
            var seatsGenerated = await _seatSeedingService.SeedFlightSeatsAsync(created, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            
            _logger.LogInformation(
                "Generated {SeatCount} seats for flight {FlightNumber}",
                seatsGenerated, flight.FlightNumber);
        }

        return created!.ToResponse();
    }

    public async Task<FlightResponse> UpdateFlightAsync(
        int flightId,
        UpdateFlightRequest request,
        CancellationToken cancellationToken = default)
    {
        // Fetch existing flight
        var flight = await _flightRepository.GetByIdAsync(flightId, cancellationToken);
        if (flight == null)
            throw new KeyNotFoundException($"Flight with ID {flightId} not found");

        // Parse and validate trip type
        if (!Enum.TryParse<TripType>(request.TripType, ignoreCase: true, out var tripType))
            throw new ArgumentException($"Invalid trip type: {request.TripType}");

        // Parse and validate flight status
        if (!Enum.TryParse<FlightStatus>(request.Status, ignoreCase: true, out var status))
            throw new ArgumentException($"Invalid flight status: {request.Status}");

        // Parse dates and times
        if (!DateOnly.TryParse(request.FlightDate, out var flightDate))
            throw new ArgumentException("Invalid flight date format");

        if (!TimeOnly.TryParse(request.DepartureTime, out var departureTime))
            throw new ArgumentException("Invalid departure time format");

        if (!TimeOnly.TryParse(request.ArrivalTime, out var arrivalTime))
            throw new ArgumentException("Invalid arrival time format");

        // Parse legacy dates if provided
        DateOnly operationStartDate = flightDate;
        DateOnly operationEndDate = flightDate;

        if (!string.IsNullOrWhiteSpace(request.OperationStartDate) && 
            DateOnly.TryParse(request.OperationStartDate, out var parsedStart))
            operationStartDate = parsedStart;

        if (!string.IsNullOrWhiteSpace(request.OperationEndDate) && 
            DateOnly.TryParse(request.OperationEndDate, out var parsedEnd))
            operationEndDate = parsedEnd;

        // Update flight entity
        // IMPORTANT: This does NOT modify any existing bookings.
        // Historical bookings retain their original prices and details.
        flight.Airline = request.Airline;
        flight.FlightNumber = request.FlightNumber;
        flight.FlightDate = flightDate;
        flight.RouteFrom = request.RouteFrom;
        flight.RouteTo = request.RouteTo;
        flight.DepartureTime = departureTime;
        flight.ArrivalTime = arrivalTime;
        flight.DurationMinutes = request.DurationMinutes;
        flight.PriceCurrency = request.PriceCurrency;
        flight.PriceEconomy = request.PriceEconomy;
        flight.PricePremiumEconomy = request.PricePremiumEconomy;
        flight.PriceBusiness = request.PriceBusiness;
        flight.PriceFirst = request.PriceFirst;
        flight.TripType = tripType;
        flight.Status = status;
        flight.Stops = request.Stops;
        flight.AvailableSeats = request.AvailableSeats;
        flight.TotalSeats = request.TotalSeats;
        flight.AircraftId = request.AircraftId;
        flight.DepartureAirportId = request.DepartureAirportId;
        flight.ArrivalAirportId = request.ArrivalAirportId;
        flight.OperationStartDate = operationStartDate;
        flight.OperationEndDate = operationEndDate;
        flight.DaysOfWeekJson = request.DaysOfWeekJson ?? "[]";

        // Handle round-trip return leg
        if (tripType == TripType.RoundTrip)
        {
            if (string.IsNullOrWhiteSpace(request.ReturnFlightDate))
                throw new ArgumentException("Return flight date is required for round-trip flights");

            if (!DateOnly.TryParse(request.ReturnFlightDate, out var returnFlightDate))
                throw new ArgumentException("Invalid return flight date format");

            if (!TimeOnly.TryParse(request.ReturnDepartureTime, out var returnDepartureTime))
                throw new ArgumentException("Invalid return departure time format");

            if (!TimeOnly.TryParse(request.ReturnArrivalTime, out var returnArrivalTime))
                throw new ArgumentException("Invalid return arrival time format");

            flight.ReturnFlightDate = returnFlightDate;
            flight.ReturnDepartureTime = returnDepartureTime;
            flight.ReturnArrivalTime = returnArrivalTime;
            flight.ReturnDurationMinutes = request.ReturnDurationMinutes;
            flight.ReturnDepartureAirportId = request.ReturnDepartureAirportId;
            flight.ReturnArrivalAirportId = request.ReturnArrivalAirportId;
        }
        else
        {
            // Clear return leg data if switching from RoundTrip to OneWay
            flight.ReturnFlightDate = null;
            flight.ReturnDepartureTime = null;
            flight.ReturnArrivalTime = null;
            flight.ReturnDurationMinutes = null;
            flight.ReturnDepartureAirportId = null;
            flight.ReturnArrivalAirportId = null;
        }

        // Save changes
        _flightRepository.Update(flight);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Updated flight: {FlightNumber} (ID: {FlightId})",
            flight.FlightNumber, flight.Id);

        // Reload with navigation properties
        var updated = await _flightRepository.GetByIdAsync(flight.Id, cancellationToken);
        
        return updated!.ToResponse();
    }
}
