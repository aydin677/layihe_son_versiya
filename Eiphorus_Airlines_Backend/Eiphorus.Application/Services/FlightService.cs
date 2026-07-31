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
    private readonly ILogger<FlightService> _logger;

    public FlightService(
        IFlightRepository flightRepository,
        IRepository<Airport> airportRepository,
        ILogger<FlightService> logger)
    {
        _flightRepository = flightRepository;
        _airportRepository = airportRepository;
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
}
