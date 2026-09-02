using Eiphorus.Application.DTOs.Flights;
using Eiphorus.Application.Interfaces;
using Eiphorus.Application.Mapping;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Helpers;
using Eiphorus.Domain.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace Eiphorus.Application.Services;

/// <summary>
/// Uçuş arama ve listeleme servis implementasyonu.
/// </summary>
public class FlightService : IFlightService
{
    private readonly IFlightRepository _flightRepository;
    private readonly IRepository<Airport> _airportRepository;
    private readonly ISeatSeedingService _seatSeedingService;
    private readonly IBookingRepository _bookingRepository;
    private readonly IRepository<SeatReservation> _seatReservationRepository;
    private readonly IRepository<SeatHold> _seatHoldRepository;
    private readonly IRepository<CabinPassengerReservation> _cabinPassengerReservationRepository;
    private readonly IRepository<PaymentTransaction> _paymentTransactionRepository;
    private readonly ISystemSettingsRepository _systemSettingsRepository;
    private readonly ISeatRepository _seatRepositoryExt;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<FlightService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public FlightService(
        IFlightRepository flightRepository,
        IRepository<Airport> airportRepository,
        ISeatSeedingService seatSeedingService,
        IBookingRepository bookingRepository,
        IRepository<SeatReservation> seatReservationRepository,
        IRepository<SeatHold> seatHoldRepository,
        IRepository<CabinPassengerReservation> cabinPassengerReservationRepository,
        IRepository<PaymentTransaction> paymentTransactionRepository,
        ISystemSettingsRepository systemSettingsRepository,
        ISeatRepository seatRepositoryExt,
        IUnitOfWork unitOfWork,
        ILogger<FlightService> logger,
        IHttpContextAccessor httpContextAccessor)
    {
        _flightRepository = flightRepository;
        _airportRepository = airportRepository;
        _seatSeedingService = seatSeedingService;
        _bookingRepository = bookingRepository;
        _seatReservationRepository = seatReservationRepository;
        _seatHoldRepository = seatHoldRepository;
        _cabinPassengerReservationRepository = cabinPassengerReservationRepository;
        _paymentTransactionRepository = paymentTransactionRepository;
        _systemSettingsRepository = systemSettingsRepository;
        _seatRepositoryExt = seatRepositoryExt;
        _unitOfWork = unitOfWork;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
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
        
        // Update flight statuses based on current time
        await UpdateFlightStatusesAsync(flightList, cancellationToken);

        // New bookings may only see flights with at least four hours remaining.
        // This applies equally to one-way and round-trip flights.
        var now = DateTime.UtcNow;
        flightList = flightList
            .Where(f => f.Status == FlightStatus.Scheduled)
            .Where(f => f.FlightDate.ToDateTime(f.DepartureTime, DateTimeKind.Utc) - now >= TimeSpan.FromHours(4))
            .ToList();

        _logger.LogInformation(
            "SEARCH RESULT: {Count} flight(s) found for {From} -> {To} on {Date}",
            flightList.Count, request.FromCode, request.ToCode, request.DepartureDate);

        // Get current authenticated user ID (if any)
        var userIdClaim = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier);
        string? currentUserId = userIdClaim?.Value;

        _logger.LogInformation("[ACTIVE BOOKING CHECK] User claim: {UserClaim}", currentUserId);

        // Check for active bookings if user is authenticated
        Dictionary<int, bool> activeBookingsByFlight = new();
        if (!string.IsNullOrEmpty(currentUserId))
        {
            var flightIds = flightList.Select(f => f.Id).ToList();
            
            _logger.LogInformation("[ACTIVE BOOKING CHECK] Checking {FlightCount} flights for user {UserId}: {FlightIds}", 
                flightIds.Count, currentUserId, string.Join(", ", flightIds));
            
            // Get all bookings for this user first
            var userBookings = await _bookingRepository.GetByUserIdAsync(currentUserId, cancellationToken);
            
            // Filter for active bookings (not cancelled) for requested flights
            var activeBookings = userBookings
                .Where(b => b.FlightId.HasValue 
                         && flightIds.Contains(b.FlightId.Value)
                         && (b.Status == BookingStatus.Pending
                          || b.Status == BookingStatus.Confirmed
                          || b.Status == BookingStatus.CheckedIn))
                .ToList();

            _logger.LogInformation("[ACTIVE BOOKING CHECK] Found {BookingCount} active bookings for user {UserId}", 
                activeBookings.Count, currentUserId);

            foreach (var booking in activeBookings)
            {
                _logger.LogInformation("[ACTIVE BOOKING] BookingRef={BookingRef}, FlightId={FlightId}, Status={Status}, UserId={UserId}", 
                    booking.BookingReference, booking.FlightId, booking.Status, booking.UserId);
            }

            activeBookingsByFlight = activeBookings
                .Where(b => b.FlightId.HasValue)
                .GroupBy(b => b.FlightId.Value)
                .ToDictionary(g => g.Key, g => true);
                
            _logger.LogInformation("[ACTIVE BOOKING CHECK] Active bookings by flight: {FlightIds}", 
                string.Join(", ", activeBookingsByFlight.Keys));
        }
        else
        {
            _logger.LogInformation("[ACTIVE BOOKING CHECK] User not authenticated");
        }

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
            var response = f.ToResponse(price);
            
            // Set HasActiveBooking flag
            response.HasActiveBooking = !string.IsNullOrEmpty(currentUserId)
                ? activeBookingsByFlight.ContainsKey(f.Id)
                : null;
            
            _logger.LogInformation("[FLIGHT RESPONSE] Flight {FlightId} ({FlightNumber}): HasActiveBooking={HasActiveBooking}", 
                f.Id, f.FlightNumber, response.HasActiveBooking);
            
            return response;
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
        var flights = (await _flightRepository.GetAllAsync(cancellationToken)).ToList();
        
        // Update flight statuses based on current time
        await UpdateFlightStatusesAsync(flights, cancellationToken);
        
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

        // Validate aircraft availability before saving
        await ValidateAircraftAvailabilityAsync(
            request.AircraftId,
            flightDate,
            departureTime,
            request.DurationMinutes,
            request.DepartureAirportId,
            request.ArrivalAirportId,
            tripType,
            flight.ReturnFlightDate,
            flight.ReturnDepartureTime,
            flight.ReturnDurationMinutes,
            flight.ReturnDepartureAirportId,
            flight.ReturnArrivalAirportId,
            null, // No flight ID to exclude when creating
            cancellationToken);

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

        // Check if status is being changed to Cancelled
        var previousStatus = flight.Status;
        var wasNotCancelled = previousStatus != FlightStatus.Cancelled;
        var nowCancelled = status == FlightStatus.Cancelled;

        if (nowCancelled)
        {
            var effectiveStatus = FlightStatusHelper.ComputeFlightStatus(flight);
            if (effectiveStatus is FlightStatus.Departed or FlightStatus.Completed)
                throw new InvalidOperationException(
                    "In-progress and completed flights are historical records and cannot be cancelled.");
        }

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

        // Validate aircraft availability before saving
        await ValidateAircraftAvailabilityAsync(
            request.AircraftId,
            flightDate,
            departureTime,
            request.DurationMinutes,
            request.DepartureAirportId,
            request.ArrivalAirportId,
            tripType,
            flight.ReturnFlightDate,
            flight.ReturnDepartureTime,
            flight.ReturnDurationMinutes,
            flight.ReturnDepartureAirportId,
            flight.ReturnArrivalAirportId,
            flightId, // Exclude current flight when editing
            cancellationToken);

        // If flight is being manually cancelled by admin, handle all reservations
        if (wasNotCancelled && nowCancelled)
        {
            await HandleFlightCancellationReservationsAsync(flight, cancellationToken);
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

    /// <summary>
    /// Handles reservation cancellations when a flight is cancelled by admin.
    /// For Scheduled flights: 100% refund regardless of timing or check-in status
    /// For other statuses: Uses existing policy-based refund calculation
    /// </summary>
    private async Task HandleFlightCancellationReservationsAsync(
        Flight flight,
        CancellationToken cancellationToken)
    {
        // Get all bookings for this flight
        var bookings = await _bookingRepository.GetByFlightIdAsync(flight.Id, cancellationToken);
        var bookingsList = bookings.ToList();

        _logger.LogInformation(
            "[FLIGHT CANCEL DEBUG] Processing {Count} bookings for cancelled flight {FlightNumber} (ID: {FlightId}, Status: {Status})",
            bookingsList.Count, flight.FlightNumber, flight.Id, flight.Status);

        // Determine refund percentage based on flight status
        // If admin cancels a Scheduled flight, always give 100% refund
        var flightStatus = FlightStatusHelper.ComputeFlightStatus(flight);
        var isScheduledFlightCancellation = flightStatus == FlightStatus.Scheduled;
        
        _logger.LogInformation(
            "[FLIGHT CANCEL DEBUG] Flight status: {Status}, IsScheduled: {IsScheduled}",
            flightStatus, isScheduledFlightCancellation);

        foreach (var booking in bookingsList)
        {
            _logger.LogInformation(
                "[FLIGHT CANCEL DEBUG] Processing booking {BookingReference} - Status: {Status}, FlightId: {FlightId}",
                booking.BookingReference, booking.Status, booking.FlightId);
            
            // Skip if already cancelled
            if (booking.Status == BookingStatus.Cancelled)
            {
                _logger.LogInformation(
                    "Skipping booking {BookingReference} - already cancelled",
                    booking.BookingReference);
                continue;
            }

            // Calculate refund percentage
            int refundPercent;
            if (isScheduledFlightCancellation)
            {
                // Admin cancels Scheduled flight → 100% refund for all reservations
                refundPercent = 100;
                _logger.LogInformation(
                    "[FLIGHT CANCEL DEBUG] Scheduled flight cancellation - applying 100% refund for {BookingReference}",
                    booking.BookingReference);
            }
            else
            {
                // For non-Scheduled flights, use policy-based calculation
                refundPercent = CalculateRefundPercentFromSnapshot(booking);
                _logger.LogInformation(
                    "[FLIGHT CANCEL DEBUG] Non-scheduled flight cancellation - applying {Refund}% refund for {BookingReference}",
                    refundPercent, booking.BookingReference);
            }

            _logger.LogInformation(
                "[FLIGHT CANCEL DEBUG] Cancelling booking {BookingReference} with {Refund}% refund",
                booking.BookingReference, refundPercent);

            // Cancel the booking with calculated refund
            await CancelBookingWithRefundAsync(booking, refundPercent, cancellationToken);
            
            _logger.LogInformation("[FLIGHT CANCEL DEBUG] Booking {BookingReference} cancellation completed", booking.BookingReference);
        }
    }

    private int CalculateRefundPercent(Booking booking, SystemSettings settings)
    {
        DateTime departureUtc;
        if (booking.Flight is not null)
        {
            departureUtc = booking.Flight.FlightDate
                .ToDateTime(booking.Flight.DepartureTime, DateTimeKind.Utc);
        }
        else
        {
            departureUtc = booking.DepartureDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        }

        var hoursLeft = (departureUtc - DateTime.UtcNow).TotalHours;

        if (hoursLeft < 0)
            return 0;
        else if (hoursLeft < 3)
            return settings.AllowCancellationUnder3h ? 0 : 0;
        else if (hoursLeft < 24)
            return settings.Refund3hTo24h;
        else if (hoursLeft < 168)
            return settings.Refund24hTo7d;
        else
            return settings.RefundOver7Days;
    }

    private int CalculateRefundPercentFromSnapshot(Booking booking)
    {
        if (!booking.PolicyRefundOver7Days.HasValue)
            return 0;

        DateTime departureUtc;
        if (booking.Flight is not null)
        {
            departureUtc = booking.Flight.FlightDate
                .ToDateTime(booking.Flight.DepartureTime, DateTimeKind.Utc);
        }
        else
        {
            departureUtc = booking.DepartureDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        }

        var hoursLeft = (departureUtc - DateTime.UtcNow).TotalHours;

        if (hoursLeft < 0)
            return 0;
        else if (hoursLeft < 3)
            return (booking.PolicyAllowCancellationUnder3h ?? false) ? 0 : 0;
        else if (hoursLeft < 24)
            return booking.PolicyRefund3hTo24h ?? 0;
        else if (hoursLeft < 168)
            return booking.PolicyRefund24hTo7d ?? 0;
        else
            return booking.PolicyRefundOver7Days ?? 0;
    }

    private async Task CancelBookingWithRefundAsync(
        Booking booking,
        int refundPercent,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "[FLIGHT DELETE DEBUG] CancelBookingWithRefundAsync START - Booking: {BookingRef}, Refund: {Refund}%",
            booking.BookingReference, refundPercent);
        
        booking.Status = BookingStatus.Cancelled;
        booking.UpdatedAt = DateTime.UtcNow;

        _logger.LogInformation("[FLIGHT DELETE DEBUG] [6] Releasing seat resources for {BookingRef}", booking.BookingReference);
        
        // Release seats and reservations
        await ReleaseBookingResourcesAsync(booking, cancellationToken);
        
        _logger.LogInformation("[FLIGHT DELETE DEBUG] Seat resources released for {BookingRef}", booking.BookingReference);
        
        // NOTE: We do NOT set booking.FlightId = null because:
        // 1. Flight is soft-deleted (Status = Cancelled), not physically deleted
        // 2. Booking → Flight FK must be preserved for history
        // 3. Admin and user can view cancelled flight details via this FK
        // 4. Reporting and audit trails depend on this relationship

        // Create refund transaction if refundPercent > 0
        if (refundPercent > 0)
        {
            _logger.LogInformation(
                "[FLIGHT DELETE DEBUG] Creating refund transaction for {BookingRef} - Amount: {Amount}",
                booking.BookingReference, booking.GrandTotal * (refundPercent / 100.0m));
            
            var refundAmountDecimal = booking.GrandTotal * (refundPercent / 100.0m);
            var refundAmountCents = (long)(refundAmountDecimal * 100); // Convert to cents

            var refundTransaction = new PaymentTransaction
            {
                BookingId = booking.Id,
                TransactionType = PaymentTransactionType.Refund,
                PaymentIntentId = $"refund_{booking.BookingReference}_{DateTime.UtcNow.Ticks}",
                TransactionId = $"txn_refund_{booking.BookingReference}_{DateTime.UtcNow.Ticks}",
                AmountCents = refundAmountCents,
                Currency = "usd",
                Status = PaymentTransactionStatus.Succeeded,
                CreatedAt = DateTime.UtcNow
            };

            await _paymentTransactionRepository.AddAsync(refundTransaction, cancellationToken);
            
            _logger.LogInformation("[FLIGHT DELETE DEBUG] Refund transaction created for {BookingRef}", booking.BookingReference);
        }
        else
        {
            _logger.LogInformation("[FLIGHT DELETE DEBUG] No refund (0%) for {BookingRef}", booking.BookingReference);
        }

        _logger.LogInformation("[FLIGHT DELETE DEBUG] Updating booking {BookingRef} in repository", booking.BookingReference);
        
        _bookingRepository.Update(booking);
        
        _logger.LogInformation("[FLIGHT DELETE DEBUG] CancelBookingWithRefundAsync COMPLETED - Booking: {BookingRef}", booking.BookingReference);
    }

    private async Task ReleaseBookingResourcesAsync(
        Booking booking,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(booking.SelectedSeat) && booking.FlightId.HasValue)
        {
            foreach (var code in booking.SelectedSeat.Split(',',
                         StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var seat = await _seatRepositoryExt.GetSeatByCodeAsync(
                    booking.FlightId.Value, code, cancellationToken);
                if (seat is not null)
                {
                    seat.Status = SeatStatus.Available;
                    _seatRepositoryExt.Update(seat);
                }
            }
        }

        if (booking.SeatReservations?.Any() == true)
        {
            foreach (var seatReservation in booking.SeatReservations.ToList())
            {
                _seatReservationRepository.Remove(seatReservation);
            }
        }
    }

    /// <summary>
    /// Validates that the aircraft is available for the specified time periods.
    /// Also validates location continuity and minimum 1-hour turnaround time.
    /// Throws ArgumentException with localized error key if conflict exists.
    /// </summary>
    private async Task ValidateAircraftAvailabilityAsync(
        int aircraftId,
        DateOnly flightDate,
        TimeOnly departureTime,
        int durationMinutes,
        int departureAirportId,
        int arrivalAirportId,
        TripType tripType,
        DateOnly? returnFlightDate,
        TimeOnly? returnDepartureTime,
        int? returnDurationMinutes,
        int? returnDepartureAirportId,
        int? returnArrivalAirportId,
        int? excludeFlightId,
        CancellationToken cancellationToken)
    {
        // Get departure and arrival airports with IANA timezones
        var departureAirport = await _airportRepository.GetByIdAsync(departureAirportId, cancellationToken);
        var arrivalAirport = await _airportRepository.GetByIdAsync(arrivalAirportId, cancellationToken);

        if (departureAirport == null || arrivalAirport == null)
            throw new ArgumentException("Invalid airport IDs");

        // Calculate outbound UTC interval
        var outboundDepartureUtc = ConvertLocalToUtc(
            flightDate, departureTime, departureAirport.TimeZoneId);
        var outboundArrivalUtc = outboundDepartureUtc.AddMinutes(durationMinutes);

        // Calculate return UTC interval if round-trip
        DateTime? returnDepartureUtc = null;
        DateTime? returnArrivalUtc = null;
        int? finalArrivalAirportId = arrivalAirportId; // Where aircraft ends up

        if (tripType == TripType.RoundTrip &&
            returnFlightDate.HasValue &&
            returnDepartureTime.HasValue &&
            returnDurationMinutes.HasValue &&
            returnDepartureAirportId.HasValue &&
            returnArrivalAirportId.HasValue)
        {
            var returnDepAirport = await _airportRepository.GetByIdAsync(
                returnDepartureAirportId.Value, cancellationToken);
            var returnArrAirport = await _airportRepository.GetByIdAsync(
                returnArrivalAirportId.Value, cancellationToken);

            if (returnDepAirport != null && returnArrAirport != null)
            {
                returnDepartureUtc = ConvertLocalToUtc(
                    returnFlightDate.Value, returnDepartureTime.Value, returnDepAirport.TimeZoneId);
                returnArrivalUtc = returnDepartureUtc.Value.AddMinutes(returnDurationMinutes.Value);
                
                // For round-trip, aircraft ends at return arrival airport
                finalArrivalAirportId = returnArrivalAirportId.Value;
            }
        }

        // Query all flights using this aircraft
        var allFlights = await _flightRepository.GetAllAsync(cancellationToken);
        var aircraftFlights = allFlights.Where(f =>
            f.AircraftId == aircraftId &&
            f.Id != excludeFlightId && // Exclude current flight when editing
            f.Status != FlightStatus.Cancelled &&
            f.Status != FlightStatus.Completed
        ).ToList();

        // ═══════════════════════════════════════════════════════════════════════
        // NEW VALIDATION LOGIC: Location continuity + 1-hour turnaround
        // ═══════════════════════════════════════════════════════════════════════
        
        // Build a complete timeline of aircraft usage
        var flights = new List<(DateTime departureUtc, DateTime arrivalUtc, int arrivalAirportId, int departureAirportId)>();
        
        foreach (var existingFlight in aircraftFlights)
        {
            var existingDepAirport = await _airportRepository.GetByIdAsync(
                existingFlight.DepartureAirportId, cancellationToken);
            var existingArrAirport = await _airportRepository.GetByIdAsync(
                existingFlight.ArrivalAirportId, cancellationToken);

            if (existingDepAirport == null || existingArrAirport == null)
                continue;

            var existingOutboundDepartureUtc = ConvertLocalToUtc(
                existingFlight.FlightDate,
                existingFlight.DepartureTime,
                existingDepAirport.TimeZoneId);
            var existingOutboundArrivalUtc = existingOutboundDepartureUtc.AddMinutes(
                existingFlight.DurationMinutes);

            // Add outbound leg
            flights.Add((existingOutboundDepartureUtc, existingOutboundArrivalUtc, 
                        existingFlight.ArrivalAirportId, existingFlight.DepartureAirportId));

            // Add return leg if round-trip
            if (existingFlight.TripType == TripType.RoundTrip &&
                existingFlight.ReturnFlightDate.HasValue &&
                existingFlight.ReturnDepartureTime.HasValue &&
                existingFlight.ReturnDurationMinutes.HasValue &&
                existingFlight.ReturnDepartureAirportId.HasValue &&
                existingFlight.ReturnArrivalAirportId.HasValue)
            {
                var existingReturnDepAirport = await _airportRepository.GetByIdAsync(
                    existingFlight.ReturnDepartureAirportId.Value, cancellationToken);
                
                if (existingReturnDepAirport != null)
                {
                    var existingReturnDepartureUtc = ConvertLocalToUtc(
                        existingFlight.ReturnFlightDate.Value,
                        existingFlight.ReturnDepartureTime.Value,
                        existingReturnDepAirport.TimeZoneId);
                    var existingReturnArrivalUtc = existingReturnDepartureUtc.AddMinutes(
                        existingFlight.ReturnDurationMinutes.Value);
                    
                    flights.Add((existingReturnDepartureUtc, existingReturnArrivalUtc, 
                                existingFlight.ReturnArrivalAirportId.Value, 
                                existingFlight.ReturnDepartureAirportId.Value));
                }
            }
        }

        // Sort by arrival time to build chronological timeline
        flights = flights.OrderBy(f => f.arrivalUtc).ToList();

        // Check 1: Time overlap - new outbound must not overlap with any existing flight segment
        foreach (var existingSegment in flights)
        {
            // Check if new outbound overlaps with existing segment
            if (outboundDepartureUtc < existingSegment.arrivalUtc && 
                outboundArrivalUtc > existingSegment.departureUtc)
            {
                throw new ArgumentException("flights_validation_aircraft_conflict");
            }

            // Check if new return overlaps with existing segment (if new is round-trip)
            if (returnDepartureUtc.HasValue && returnArrivalUtc.HasValue)
            {
                if (returnDepartureUtc.Value < existingSegment.arrivalUtc && 
                    returnArrivalUtc.Value > existingSegment.departureUtc)
                {
                    throw new ArgumentException("flights_validation_aircraft_conflict");
                }
            }
        }

        // Check 2: Location continuity + Turnaround time
        // Find the most recent flight that completes before new outbound starts
        var lastFlightBeforeNew = flights
            .Where(f => f.arrivalUtc <= outboundDepartureUtc)
            .OrderByDescending(f => f.arrivalUtc)
            .FirstOrDefault();

        if (lastFlightBeforeNew != default)
        {
            var timeSinceLastArrival = outboundDepartureUtc - lastFlightBeforeNew.arrivalUtc;
            
            // Must have at least 1 hour turnaround
            if (timeSinceLastArrival.TotalHours < 1.0)
            {
                throw new ArgumentException("flights_validation_aircraft_conflict");
            }

            // Aircraft must be at correct location
            if (lastFlightBeforeNew.arrivalAirportId != departureAirportId)
            {
                throw new ArgumentException("flights_validation_aircraft_conflict");
            }
        }

        // Check 3: For round-trip, also validate return leg continuity
        if (returnDepartureUtc.HasValue && returnArrivalUtc.HasValue)
        {
            // Aircraft must be at correct location for return departure
            // Return departure airport should match outbound arrival airport
            if (returnDepartureAirportId.HasValue && 
                returnDepartureAirportId.Value != arrivalAirportId)
            {
                throw new ArgumentException("flights_validation_aircraft_conflict");
            }

            // Check if any flight exists between outbound arrival and return departure
            var betweenLegs = flights
                .Any(f => f.departureUtc >= outboundArrivalUtc && 
                         f.departureUtc < returnDepartureUtc.Value);

            if (betweenLegs)
            {
                throw new ArgumentException("flights_validation_aircraft_conflict");
            }
        }
    }

    /// <summary>
    /// Convert local date/time to UTC using IANA timezone.
    /// Handles DST automatically.
    /// </summary>
    private DateTime ConvertLocalToUtc(DateOnly date, TimeOnly time, string ianaTimezone)
    {
        try
        {
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(ianaTimezone);
            var localDateTime = date.ToDateTime(time, DateTimeKind.Unspecified);
            return TimeZoneInfo.ConvertTimeToUtc(localDateTime, timeZone);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to convert time for timezone {TimeZone}", ianaTimezone);
            // Fallback: treat as UTC
            return date.ToDateTime(time, DateTimeKind.Utc);
        }
    }

    /// <summary>
    /// Check if two time intervals overlap.
    /// Overlap exists if: start1 &lt; end2 AND end1 &gt; start2
    /// </summary>
    private bool IntervalsOverlap(
        DateTime start1, DateTime end1,
        DateTime start2, DateTime end2)
    {
        return start1 < end2 && end1 > start2;
    }

    public async Task DeleteFlightAsync(
        int flightId,
        CancellationToken cancellationToken = default)
    {
        Console.WriteLine($"[FLIGHT DELETE DEBUG] ========================================");
        Console.WriteLine($"[FLIGHT DELETE DEBUG] SERVICE ENTERED - FlightId: {flightId}");
        Console.WriteLine($"[FLIGHT DELETE DEBUG] [1] DeleteFlightAsync START");
        Console.WriteLine($"[FLIGHT DELETE DEBUG] ========================================");
        
        _logger.LogInformation("[FLIGHT DELETE DEBUG] [1] DeleteFlightAsync START - FlightId: {FlightId}", flightId);
        
        // Fetch flight
        var flight = await _flightRepository.GetByIdAsync(flightId, cancellationToken);
        if (flight == null)
            throw new KeyNotFoundException($"Flight with ID {flightId} not found");

        _logger.LogInformation("[FLIGHT DELETE DEBUG] [2] Flight loaded - FlightNumber: {FlightNumber}, Status: {Status}", 
            flight.FlightNumber, flight.Status);

        var effectiveStatus = FlightStatusHelper.ComputeFlightStatus(flight);

        // In-progress and completed flights are historical records. Calculate the
        // state now instead of trusting a potentially stale persisted status.
        if (effectiveStatus == FlightStatus.Completed)
        {
            throw new InvalidOperationException("Completed flights cannot be deleted. They are historical records.");
        }
        
        if (effectiveStatus == FlightStatus.Departed)
        {
            throw new InvalidOperationException("In-progress flights cannot be deleted.");
        }

        _logger.LogInformation(
            "Cancelling flight (soft delete): {FlightNumber} (ID: {FlightId}, Status: {Status})",
            flight.FlightNumber, flight.Id, flight.Status);

        // Use explicit transaction to ensure atomicity
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        
        _logger.LogInformation("[FLIGHT DELETE DEBUG] Transaction started");
        
        try
        {
            _logger.LogInformation("[FLIGHT DELETE DEBUG] [3] Getting bookings for flight...");
            
            // Handle all reservations for this flight (cancellation + refunds)
            await HandleFlightCancellationReservationsAsync(flight, cancellationToken);

            _logger.LogInformation("[FLIGHT DELETE DEBUG] [4] Booking cancellation completed");

            // SOFT DELETE: Set flight status to Cancelled instead of physically deleting
            // This preserves:
            // - Booking → Flight FK relationship (no constraint violation)
            // - Reservation history (users can see cancelled flight details)
            // - Payment/refund history (linked to flight)
            // - Admin reporting (cancelled flights visible in history)
            // - Audit trail (flight record preserved)
            _logger.LogInformation(
                "[FLIGHT DELETE DEBUG] Setting flight status to Cancelled (soft delete) - FlightId: {FlightId}",
                flight.Id);
            
            flight.Status = FlightStatus.Cancelled;
            flight.UpdatedAt = DateTime.UtcNow;
            _flightRepository.Update(flight);
            
            _logger.LogInformation("[FLIGHT DELETE DEBUG] Flight status set to Cancelled");

            // Save all changes (booking cancellations + flight status update)
            _logger.LogInformation("[FLIGHT DELETE DEBUG] [8] SaveChangesAsync START");
            
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            
            _logger.LogInformation("[FLIGHT DELETE DEBUG] [9] SaveChangesAsync SUCCESS");
            
            // Commit transaction
            _logger.LogInformation("[FLIGHT DELETE DEBUG] [13] CommitAsync START");
            
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation("[FLIGHT DELETE DEBUG] [13] CommitAsync SUCCESS");
            _logger.LogInformation(
                "Successfully cancelled (soft deleted) flight: {FlightNumber} (ID: {FlightId})",
                flight.FlightNumber, flight.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "[FLIGHT DELETE DEBUG] ❌ EXCEPTION OCCURRED - Flight: {FlightNumber} (ID: {FlightId})\n" +
                "Exception Type: {ExceptionType}\n" +
                "Exception Message: {ExceptionMessage}\n" +
                "Full Exception: {FullException}",
                flight.FlightNumber, flight.Id, ex.GetType().FullName, ex.Message, ex.ToString());
            
            if (ex.InnerException != null)
            {
                _logger.LogError(
                    "[FLIGHT DELETE DEBUG] ❌ INNER EXCEPTION:\n" +
                    "Type: {InnerType}\n" +
                    "Message: {InnerMessage}\n" +
                    "Full: {InnerFull}",
                    ex.InnerException.GetType().FullName, ex.InnerException.Message, ex.InnerException.ToString());
            }
            
            await transaction.RollbackAsync(cancellationToken);
            
            _logger.LogInformation("[FLIGHT DELETE DEBUG] Transaction rolled back");
            
            throw;
        }
    }

    public async Task HardDeleteFlightAsync(
        int flightId,
        CancellationToken cancellationToken = default)
    {
        Console.WriteLine($"[FLIGHT HARD DELETE DEBUG] ========================================");
        Console.WriteLine($"[FLIGHT HARD DELETE DEBUG] SERVICE ENTERED - FlightId: {flightId}");
        Console.WriteLine($"[FLIGHT HARD DELETE DEBUG] [1] HardDeleteFlightAsync START");
        Console.WriteLine($"[FLIGHT HARD DELETE DEBUG] ========================================");
        
        _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [1] HardDeleteFlightAsync START - FlightId: {FlightId}", flightId);
        
        // Fetch flight
        var flight = await _flightRepository.GetByIdAsync(flightId, cancellationToken);
        if (flight == null)
            throw new KeyNotFoundException($"Flight with ID {flightId} not found");

        _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [2] Flight loaded - FlightNumber: {FlightNumber}, Status: {Status}", 
            flight.FlightNumber, flight.Status);

        // Only allow hard deletion of cancelled or completed flights
        if (flight.Status != FlightStatus.Cancelled && flight.Status != FlightStatus.Completed)
        {
            throw new InvalidOperationException($"Only cancelled or completed flights can be permanently deleted. Current status: {flight.Status}");
        }

        _logger.LogInformation(
            "Hard deleting flight (permanent deletion): {FlightNumber} (ID: {FlightId}, Status: {Status})",
            flight.FlightNumber, flight.Id, flight.Status);

        // Use explicit transaction to ensure atomicity
        await using var hardDeleteTransaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        
        _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] Transaction started");
        
        try
        {
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [3] Getting bookings for flight...");
            
            // Get all bookings for this flight using existing method
            var bookings = await _bookingRepository.GetByFlightIdAsync(flightId, cancellationToken);
            
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [4] Found {BookingCount} bookings", bookings.Count());

            // [1] Delete CabinPassengerReservations first (FK_CabinPassengerReservations_Flights_FlightId)
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [4a] Deleting CabinPassengerReservations for flight...");
            var cabinPassengerReservations = await _cabinPassengerReservationRepository.FindAsync(
                cpr => cpr.FlightId == flightId,
                cancellationToken);
            foreach (var cpr in cabinPassengerReservations)
            {
                _cabinPassengerReservationRepository.Remove(cpr);
            }
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [4a] CabinPassengerReservations deleted: {Count}", cabinPassengerReservations.Count());

            // [2] Delete SeatHolds (FK_SeatHolds_Flights_FlightId, FK_SeatHolds_Seats_SeatId)
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [4b] Deleting SeatHolds for flight...");
            var seatHolds = await _seatHoldRepository.FindAsync(
                sh => sh.FlightId == flightId,
                cancellationToken);
            foreach (var seatHold in seatHolds)
            {
                _seatHoldRepository.Remove(seatHold);
            }
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [4b] SeatHolds deleted: {Count}", seatHolds.Count());

            // [3] Delete SeatReservations (FK_SeatReservations_Flights_FlightId)
            // Note: SeatReservations also has FK to Booking, but we preserve Booking history
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [4c] Deleting SeatReservations for flight...");
            var allSeatReservations = await _seatReservationRepository.FindAsync(
                sr => sr.FlightId == flightId,
                cancellationToken);
            foreach (var seatReservation in allSeatReservations)
            {
                _seatReservationRepository.Remove(seatReservation);
            }
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [4c] SeatReservations deleted: {Count}", allSeatReservations.Count());

            // [4] Preserve Bookings but null out FlightId to maintain user history
            // PaymentTransactions remain intact (no FlightId FK)
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [5] Nullifying Booking.FlightId to preserve history...");
            foreach (var booking in bookings)
            {
                booking.FlightId = null;
                _bookingRepository.Update(booking);
            }
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [5] Bookings preserved with FlightId=null: {Count}", bookings.Count());
            
            // [5] Finally, delete the flight itself
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [6] Deleting flight record");
            _flightRepository.Remove(flight);
            
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] Flight record deleted");

            // Save all changes
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [7] SaveChangesAsync START");
            
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [8] SaveChangesAsync SUCCESS");
            
            // Commit transaction
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [9] CommitAsync START");
            
            await hardDeleteTransaction.CommitAsync(cancellationToken);

            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] [9] CommitAsync SUCCESS");
            _logger.LogInformation(
                "Successfully hard deleted flight: {FlightNumber} (ID: {FlightId})",
                flight.FlightNumber, flight.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "[FLIGHT HARD DELETE DEBUG] ❌ EXCEPTION OCCURRED - Flight: {FlightNumber} (ID: {FlightId})\n" +
                "Exception Type: {ExceptionType}\n" +
                "Exception Message: {ExceptionMessage}\n" +
                "Full Exception: {FullException}",
                flight.FlightNumber, flight.Id, ex.GetType().FullName, ex.Message, ex.ToString());
            
            if (ex.InnerException != null)
            {
                _logger.LogError(
                    "[FLIGHT HARD DELETE DEBUG] ❌ INNER EXCEPTION:\n" +
                    "Type: {InnerType}\n" +
                    "Message: {InnerMessage}\n" +
                    "Full: {InnerFull}",
                    ex.InnerException.GetType().FullName, ex.InnerException.Message, ex.InnerException.ToString());
            }
            
            await hardDeleteTransaction.RollbackAsync(cancellationToken);
            
            _logger.LogInformation("[FLIGHT HARD DELETE DEBUG] Transaction rolled back");
            
            throw;
        }
    }

    // ── Flight Status Management ─────────────────────────────────────

    /// <summary>
    /// Automatically updates flight statuses based on current UTC time.
    /// Uses FlightStatusHelper to compute status based on complete journey.
    /// One-way: Scheduled → Departed (after departure) → Completed (after arrival)
    /// Round-trip: Scheduled → Departed (after outbound departure) → Completed (after return arrival)
    /// Cancelled flights are never changed.
    /// </summary>
    private async Task UpdateFlightStatusesAsync(
        List<Flight> flights,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        bool hasChanges = false;

        foreach (var flight in flights)
        {
            // Compute the correct status using FlightStatusHelper
            var computedStatus = FlightStatusHelper.ComputeFlightStatus(flight, now);

            // Update status if it changed
            if (computedStatus != flight.Status)
            {
                var oldStatus = flight.Status;
                flight.Status = computedStatus;
                _flightRepository.Update(flight);
                hasChanges = true;
                
                _logger.LogInformation(
                    "Updated flight {FlightNumber} (ID: {FlightId}) status from {OldStatus} to {NewStatus}",
                    flight.FlightNumber, flight.Id, oldStatus, computedStatus);
            }
        }

        if (hasChanges)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Public wrapper for aircraft availability validation (for API endpoint).
    /// Returns null if available, error message key if conflict exists.
    /// </summary>
    public async Task<string?> ValidateAircraftAvailabilityForRequestAsync(
        int aircraftId,
        DateOnly flightDate,
        TimeOnly departureTime,
        int departureAirportId,
        int arrivalAirportId,
        int durationMinutes,
        bool isRoundTrip,
        DateOnly? returnFlightDate,
        TimeOnly? returnDepartureTime,
        int? returnDepartureAirportId,
        int? returnArrivalAirportId,
        int? returnDurationMinutes,
        int? excludeFlightId = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await ValidateAircraftAvailabilityAsync(
                aircraftId,
                flightDate,
                departureTime,
                durationMinutes,
                departureAirportId,
                arrivalAirportId,
                isRoundTrip ? TripType.RoundTrip : TripType.OneWay,
                returnFlightDate,
                returnDepartureTime,
                returnDurationMinutes,
                returnDepartureAirportId,
                returnArrivalAirportId,
                excludeFlightId,
                cancellationToken);
            
            // No exception = available
            return null;
        }
        catch (ArgumentException ex)
        {
            // Conflict exists, return error message
            return ex.Message;
        }
    }
}
