using System.Text.Json;
using Eiphorus.Application.DTOs.Aircrafts;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Application.Services;

/// <summary>
/// Uçak modeli ve kabin konfigürasyonu servis implementasyonu.
/// AircraftCabin JSON sütunlarını parse ederek DTO'ya dönüştürür.
/// </summary>
public class AircraftService : IAircraftService
{
    private readonly IRepository<Aircraft> _aircraftRepository;
    private readonly IRepository<Flight> _flightRepository;
    private readonly IRepository<Seat> _seatRepository;
    private readonly IBookingRepository _bookingRepository;
    private readonly IRepository<SeatReservation> _seatReservationRepository;
    private readonly IRepository<PaymentTransaction> _paymentTransactionRepository;
    private readonly ISystemSettingsRepository _systemSettingsRepository;
    private readonly ISeatRepository _seatRepositoryExt;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AircraftService> _logger;

    // Seat pricing constants (matching SeatSeedingService)
    private const decimal WindowPrice = 15m;
    private const decimal AislePrice = 10m;
    private const decimal MiddlePrice = 0m;

    public AircraftService(
        IRepository<Aircraft> aircraftRepository,
        IRepository<Flight> flightRepository,
        IRepository<Seat> seatRepository,
        IBookingRepository bookingRepository,
        IRepository<SeatReservation> seatReservationRepository,
        IRepository<PaymentTransaction> paymentTransactionRepository,
        ISystemSettingsRepository systemSettingsRepository,
        ISeatRepository seatRepositoryExt,
        IUnitOfWork unitOfWork,
        ILogger<AircraftService> logger)
    {
        _aircraftRepository = aircraftRepository;
        _flightRepository = flightRepository;
        _seatRepository = seatRepository;
        _bookingRepository = bookingRepository;
        _seatReservationRepository = seatReservationRepository;
        _paymentTransactionRepository = paymentTransactionRepository;
        _systemSettingsRepository = systemSettingsRepository;
        _seatRepositoryExt = seatRepositoryExt;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<IEnumerable<AircraftResponse>> GetAllAircraftsAsync(
        CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("=== GetAllAircraftsAsync: Starting aircraft retrieval ===");
        
        var aircrafts = await _aircraftRepository.GetAllAsync(cancellationToken);
        var aircraftList = aircrafts.ToList();
        
        _logger.LogWarning("Retrieved {Count} aircraft(s) from repository", aircraftList.Count);
        
        var responses = new List<AircraftResponse>();
        
        foreach (var aircraft in aircraftList)
        {
            _logger.LogWarning("--- Aircraft: {Model} (ID: {Id}) ---", aircraft.Model, aircraft.Id);
            
            // Log Flights collection state
            var flightsIsNull = aircraft.Flights == null;
            var flightsCount = aircraft.Flights?.Count ?? 0;
            
            _logger.LogWarning("  Flights collection: IsNull={IsNull}, Count={Count}", 
                flightsIsNull, flightsCount);
            
            // Log each flight
            if (aircraft.Flights != null && aircraft.Flights.Any())
            {
                foreach (var flight in aircraft.Flights)
                {
                    _logger.LogWarning(
                        "  Flight: {FlightNumber} (ID: {FlightId}, AircraftId: {AircraftId}, Status: {Status})",
                        flight.FlightNumber, flight.Id, flight.AircraftId, flight.Status);
                    _logger.LogWarning(
                        "    Departure: {DepDate} {DepTime}, Arrival: {ArrDate} {ArrTime}",
                        flight.FlightDate, flight.DepartureTime, 
                        flight.FlightDate, flight.ArrivalTime);
                    
                    if (flight.TripType == TripType.RoundTrip)
                    {
                        _logger.LogWarning(
                            "    Return: {RetDate} {RetTime}",
                            flight.ReturnFlightDate, flight.ReturnArrivalTime);
                    }
                }
            }
            else
            {
                _logger.LogWarning("  No flights found in Flights collection");
            }
            
            // Log FlightSchedules collection state
            var schedulesCount = aircraft.FlightSchedules?.Count ?? 0;
            _logger.LogWarning("  FlightSchedules collection: Count={Count}", schedulesCount);
            
            var response = ToResponse(aircraft);
            
            _logger.LogWarning("  Response FlightCount: {FlightCount}", response.FlightCount);
            
            responses.Add(response);
        }
        
        _logger.LogWarning("=== GetAllAircraftsAsync: Completed ===");
        
        return responses;
    }

    public async Task<AircraftResponse?> GetAircraftByModelAsync(
        string model,
        CancellationToken cancellationToken = default)
    {
        var all = await _aircraftRepository.FindAsync(
            a => a.Model.ToLower().Replace(" ", "-") == model.ToLower(),
            cancellationToken);

        var aircraft = all.FirstOrDefault();
        return aircraft is null ? null : ToResponse(aircraft);
    }

    public async Task<AircraftResponse?> GetAircraftByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var aircraft = await _aircraftRepository.GetByIdAsync(id, cancellationToken);
        return aircraft is null ? null : ToResponse(aircraft);
    }

    public async Task<AircraftResponse> CreateAircraftAsync(
        CreateAircraftRequest request,
        CancellationToken cancellationToken = default)
    {
        var aircraft = new Aircraft
        {
            Model = request.Model,
            Cabins = new List<AircraftCabin>()
        };

        // Add cabins with proper relationship
        foreach (var cabinDto in request.Cabins)
        {
            var cabin = new AircraftCabin
            {
                Aircraft = aircraft, // Set navigation property
                CabinClass = Enum.Parse<CabinClass>(cabinDto.CabinClass, ignoreCase: true),
                Layout = cabinDto.Layout,
                Rows = cabinDto.Rows,
                SeatLettersJson = JsonSerializer.Serialize(cabinDto.SeatLetters),
                WindowSeatsJson = JsonSerializer.Serialize(cabinDto.WindowSeats),
                AisleSeatsJson = JsonSerializer.Serialize(cabinDto.AisleSeats),
                MiddleSeatsJson = JsonSerializer.Serialize(cabinDto.MiddleSeats)
            };
            aircraft.Cabins.Add(cabin);
        }

        await _aircraftRepository.AddAsync(aircraft, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        
        // Reload with cabins included
        var created = await _aircraftRepository.GetByIdAsync(aircraft.Id, cancellationToken);
        return ToResponse(created!);
    }

    public async Task<AircraftResponse> UpdateAircraftAsync(
        int id,
        UpdateAircraftRequest request,
        CancellationToken cancellationToken = default)
    {
        var aircraft = await _aircraftRepository.GetByIdAsync(id, cancellationToken);
        if (aircraft is null)
            throw new InvalidOperationException($"Aircraft with ID {id} not found.");

        // Check for planned or in-progress flights - block editing if any exist
        var plannedFlightCount = aircraft.Flights?.Count(f => f.Status == FlightStatus.Scheduled) ?? 0;
        var inProgressFlightCount = aircraft.Flights?.Count(f => f.Status == FlightStatus.Departed) ?? 0;
        
        if (plannedFlightCount > 0 || inProgressFlightCount > 0)
        {
            throw new InvalidOperationException(
                "An aircraft with a planned or in-progress flight cannot be edited or deleted.");
        }

        // Check aircraft usage (bookings and active flights)
        var usage = await CheckAircraftUsageAsync(id, cancellationToken);
        
        // Block ALL editing if aircraft has active flights
        if (usage.HasActiveFlights)
        {
            throw new InvalidOperationException(
                $"Cannot edit this aircraft. It has {usage.ActiveFlightCount} active flight(s). " +
                "Aircraft can only be edited when all flights are completed or cancelled.");
        }
        
        // Begin transaction for atomic update
        using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        
        try
        {
            // Update model (only allowed if no active flights)
            aircraft.Model = request.Model;

            // Check if seat configuration is being changed
            bool seatConfigChanged = HasSeatConfigurationChanged(aircraft, request);

            // Only block seat changes if bookings exist
            // Allow seat changes if aircraft is assigned to flights but has zero bookings
            if (seatConfigChanged && usage.BookingCount > 0)
            {
                throw new InvalidOperationException(
                    $"Cannot modify seat layout or cabin configuration. This aircraft has {usage.BookingCount} existing booking(s). " +
                    "Changing seat configuration would compromise historical reservation data integrity.");
            }

            if (seatConfigChanged)
            {
                // Remove existing cabins
                foreach (var cabin in aircraft.Cabins.ToList())
                {
                    aircraft.Cabins.Remove(cabin);
                }

                // Add new cabins
                foreach (var cabinDto in request.Cabins)
                {
                    var cabin = new AircraftCabin
                    {
                        Aircraft = aircraft,
                        CabinClass = Enum.Parse<CabinClass>(cabinDto.CabinClass, ignoreCase: true),
                        Layout = cabinDto.Layout,
                        Rows = cabinDto.Rows,
                        SeatLettersJson = JsonSerializer.Serialize(cabinDto.SeatLetters),
                        WindowSeatsJson = JsonSerializer.Serialize(cabinDto.WindowSeats),
                        AisleSeatsJson = JsonSerializer.Serialize(cabinDto.AisleSeats),
                        MiddleSeatsJson = JsonSerializer.Serialize(cabinDto.MiddleSeats)
                    };
                    aircraft.Cabins.Add(cabin);
                }

                // Synchronize all reservation-free flights using this aircraft
                await SynchronizeAircraftFlightsAsync(aircraft, cancellationToken);
            }

            _aircraftRepository.Update(aircraft);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            // Reload with cabins included
            var updated = await _aircraftRepository.GetByIdAsync(aircraft.Id, cancellationToken);
            return ToResponse(updated!);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<AircraftUsageResponse> CheckAircraftUsageAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var aircraft = await _aircraftRepository.GetByIdAsync(id, cancellationToken);
        if (aircraft is null)
            throw new InvalidOperationException($"Aircraft with ID {id} not found.");

        var now = DateTime.UtcNow;
        
        // Check if aircraft has any ACTIVE flights (not completed, not cancelled)
        // A flight is active if its operational interval (including return leg for round trips) hasn't ended yet
        var activeFlights = aircraft.Flights.Where(f => 
        {
            // Cancelled and Completed flights don't block editing
            if (f.Status == FlightStatus.Cancelled || f.Status == FlightStatus.Completed)
                return false;
            
            // For round-trip flights, check if return arrival has passed
            if (f.TripType == TripType.RoundTrip && f.ReturnFlightDate.HasValue && f.ReturnArrivalTime.HasValue)
            {
                // Combine date and time, specify as UTC for proper comparison
                var returnArrivalDateTime = DateTime.SpecifyKind(
                    f.ReturnFlightDate.Value.ToDateTime(f.ReturnArrivalTime.Value),
                    DateTimeKind.Utc);
                
                // If return arrival is in the past, flight is no longer active
                if (returnArrivalDateTime < now)
                    return false;
            }
            // For one-way flights (or if return data is missing), check if arrival has passed
            else
            {
                // Combine date and time, specify as UTC for proper comparison
                var arrivalDateTime = DateTime.SpecifyKind(
                    f.FlightDate.ToDateTime(f.ArrivalTime),
                    DateTimeKind.Utc);
                
                // If arrival is in the past, flight is no longer active
                if (arrivalDateTime < now)
                    return false;
            }
            
            // Flight is still active
            return true;
        }).ToList();
        
        var bookingCount = aircraft.Flights.SelectMany(f => f.Bookings).Count();
        var totalFlightCount = aircraft.Flights.Count + aircraft.FlightSchedules.Count;
        var activeFlightCount = activeFlights.Count;

        return new AircraftUsageResponse
        {
            IsUsed = totalFlightCount > 0,
            CanEditSeats = bookingCount == 0, // Can edit seats ONLY if no bookings exist
            FlightCount = totalFlightCount,
            BookingCount = bookingCount,
            HasActiveFlights = activeFlightCount > 0, // New field to indicate active flights
            ActiveFlightCount = activeFlightCount
        };
    }

    public async Task<bool> DeleteAircraftAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var aircraft = await _aircraftRepository.GetByIdAsync(id, cancellationToken);
        if (aircraft is null)
            return false;

        // Check for planned or in-progress flights - block deletion if any exist
        var plannedFlightCount = aircraft.Flights?.Count(f => f.Status == FlightStatus.Scheduled) ?? 0;
        var inProgressFlightCount = aircraft.Flights?.Count(f => f.Status == FlightStatus.Departed) ?? 0;
        
        if (plannedFlightCount > 0 || inProgressFlightCount > 0)
        {
            throw new InvalidOperationException(
                "An aircraft with a planned or in-progress flight cannot be edited or deleted.");
        }

        // Get all flights using this aircraft
        var affectedFlights = await _flightRepository
            .FindAsync(f => f.AircraftId == id, cancellationToken);
        var flightsList = affectedFlights.ToList();

        // Cancel all affected flights and handle their reservations
        foreach (var flight in flightsList)
        {
            await CancelFlightAndHandleReservationsAsync(flight.Id, cancellationToken);
        }

        // Delete the aircraft
        _aircraftRepository.Remove(aircraft);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>
    /// Cancels a flight and handles all associated reservations with proper refund logic.
    /// </summary>
    private async Task CancelFlightAndHandleReservationsAsync(
        int flightId,
        CancellationToken cancellationToken)
    {
        // Get the flight
        var flight = await _flightRepository.GetByIdAsync(flightId, cancellationToken);
        if (flight == null) return;

        // Set flight to cancelled
        flight.Status = FlightStatus.Cancelled;
        _flightRepository.Update(flight);

        // Get all bookings for this flight
        var bookings = await _bookingRepository.GetByFlightIdAsync(flightId, cancellationToken);
        var bookingsList = bookings.ToList();

        foreach (var booking in bookingsList)
        {
            // Skip if already cancelled
            if (booking.Status == BookingStatus.Cancelled)
                continue;

            // Assign flight reference for refund calculation
            booking.Flight = flight;

            // Airline cancellation refunds use the policy snapshot accepted when
            // this reservation was created.
            var refundPercent = CalculateRefundPercentFromSnapshot(booking);

            // Cancel the booking with calculated refund
            await CancelBookingWithRefundAsync(booking, refundPercent, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Calculates refund percentage based on current system settings.
    /// </summary>
    private int CalculateRefundPercent(Booking booking, SystemSettings settings)
    {
        // Compute departure UTC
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
            return 0; // Flight already departed
        else if (hoursLeft < 3)
            return settings.AllowCancellationUnder3h ? 0 : 0;
        else if (hoursLeft < 24)
            return settings.Refund3hTo24h;
        else if (hoursLeft < 168) // 7 days
            return settings.Refund24hTo7d;
        else
            return settings.RefundOver7Days;
    }

    /// <summary>
    /// Calculates refund percentage from booking's policy snapshot.
    /// </summary>
    private int CalculateRefundPercentFromSnapshot(Booking booking)
    {
        // If no policy snapshot exists, no refund
        if (!booking.PolicyRefundOver7Days.HasValue)
            return 0;

        // Compute departure UTC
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
            return 0; // Flight already departed
        else if (hoursLeft < 3)
            return (booking.PolicyAllowCancellationUnder3h ?? false) ? 0 : 0;
        else if (hoursLeft < 24)
            return booking.PolicyRefund3hTo24h ?? 0;
        else if (hoursLeft < 168) // 7 days
            return booking.PolicyRefund24hTo7d ?? 0;
        else
            return booking.PolicyRefundOver7Days ?? 0;
    }

    /// <summary>
    /// Cancels a booking and processes refund based on specified percentage.
    /// </summary>
    private async Task CancelBookingWithRefundAsync(
        Booking booking,
        int refundPercent,
        CancellationToken cancellationToken)
    {
        // Mark as cancelled
        booking.Status = BookingStatus.Cancelled;
        booking.UpdatedAt = DateTime.UtcNow;

        // Release seats and resources
        await ReleaseBookingResourcesAsync(booking, cancellationToken);

        // Create refund transaction if refundPercent > 0
        if (refundPercent > 0)
        {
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
        }

        _bookingRepository.Update(booking);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Releases all resources associated with a booking (seats, reservations).
    /// </summary>
    private async Task ReleaseBookingResourcesAsync(
        Booking booking,
        CancellationToken cancellationToken)
    {
        // Release seats
        if (!string.IsNullOrWhiteSpace(booking.SelectedSeat))
        {
            // Skip if flight was deleted
            if (!booking.FlightId.HasValue)
            {
                return;
            }
            
            foreach (var code in booking.SelectedSeat.Split(',',
                         StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var seat = await _seatRepositoryExt.GetSeatByCodeAsync(
                    booking.FlightId.Value, code, cancellationToken);
                if (seat is not null)
                {
                    seat.Status = SeatStatus.Available;
                    _seatRepository.Update(seat);
                }
            }
        }

        // Delete seat reservations
        if (booking.SeatReservations?.Any() == true)
        {
            foreach (var seatReservation in booking.SeatReservations.ToList())
            {
                _seatReservationRepository.Remove(seatReservation);
            }
        }
    }

    // ──────────────────────────────────────────
    // Private mapper
    // ──────────────────────────────────────────
    private static AircraftResponse ToResponse(Aircraft aircraft)
    {
        // Total flights = all non-cancelled flights
        var totalFlightCount = aircraft.Flights?
            .Count(f => f.Status != FlightStatus.Cancelled) ?? 0;
        
        // Planned flights = only flights with Scheduled status
        var plannedFlightCount = aircraft.Flights?
            .Count(f => f.Status == FlightStatus.Scheduled) ?? 0;
        
        // In-progress flights = only flights with Departed status
        var inProgressFlightCount = aircraft.Flights?
            .Count(f => f.Status == FlightStatus.Departed) ?? 0;
        
        return new AircraftResponse
        {
            Id = aircraft.Id,
            Model = aircraft.Model,
            Cabins = aircraft.Cabins.Select(c => new AircraftCabinDto
            {
                CabinClass = c.CabinClass.ToString(),
                Layout = c.Layout,
                Rows = c.Rows,
                SeatLetters = ParseJson(c.SeatLettersJson),
                WindowSeats = ParseJson(c.WindowSeatsJson),
                AisleSeats = ParseJson(c.AisleSeatsJson),
                MiddleSeats = ParseJson(c.MiddleSeatsJson)
            }).ToList(),
            FlightCount = totalFlightCount,
            PlannedFlightCount = plannedFlightCount,
            InProgressFlightCount = inProgressFlightCount
        };
    }

    private static List<string> ParseJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        try { return JsonSerializer.Deserialize<List<string>>(json) ?? new(); }
        catch { return new(); }
    }

    private static bool HasSeatConfigurationChanged(Aircraft aircraft, UpdateAircraftRequest request)
    {
        // Check if number of cabins changed
        if (aircraft.Cabins.Count != request.Cabins.Count)
            return true;

        // Check each cabin for changes
        for (int i = 0; i < aircraft.Cabins.Count; i++)
        {
            var existingCabin = aircraft.Cabins.ElementAt(i);
            var newCabin = request.Cabins[i];

            // Check cabin class
            if (existingCabin.CabinClass.ToString() != newCabin.CabinClass)
                return true;

            // Check layout
            if (existingCabin.Layout != newCabin.Layout)
                return true;

            // Check rows
            if (existingCabin.Rows != newCabin.Rows)
                return true;

            // Check seat letters
            var existingSeatLetters = ParseJson(existingCabin.SeatLettersJson);
            if (!existingSeatLetters.SequenceEqual(newCabin.SeatLetters))
                return true;

            // Check window seats
            var existingWindowSeats = ParseJson(existingCabin.WindowSeatsJson);
            if (!existingWindowSeats.SequenceEqual(newCabin.WindowSeats))
                return true;

            // Check aisle seats
            var existingAisleSeats = ParseJson(existingCabin.AisleSeatsJson);
            if (!existingAisleSeats.SequenceEqual(newCabin.AisleSeats))
                return true;

            // Check middle seats
            var existingMiddleSeats = ParseJson(existingCabin.MiddleSeatsJson);
            if (!existingMiddleSeats.SequenceEqual(newCabin.MiddleSeats))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Synchronizes seat maps for all reservation-free flights using this aircraft.
    /// Regenerates seats for flights with zero bookings.
    /// Preserves seats for flights with existing reservations.
    /// </summary>
    private async Task SynchronizeAircraftFlightsAsync(Aircraft aircraft, CancellationToken cancellationToken)
    {
        // Get all flights using this aircraft
        var flights = await _flightRepository.FindAsync(
            f => f.AircraftId == aircraft.Id,
            cancellationToken);

        foreach (var flight in flights)
        {
            // Reload flight with bookings and seat reservations to check if it has any
            var fullFlight = await _flightRepository.GetByIdAsync(flight.Id, cancellationToken);
            if (fullFlight == null) continue;

            // Check if flight has any bookings or seat reservations
            var hasBookings = fullFlight.Bookings.Any();
            var hasReservations = fullFlight.SeatReservations.Any();

            if (hasBookings || hasReservations)
            {
                // Skip flights with reservations - preserve their original seat map
                continue;
            }

            // Flight has no reservations - regenerate seat map with new aircraft configuration
            await RegenerateFlightSeatsAsync(fullFlight, aircraft, cancellationToken);
        }
    }

    /// <summary>
    /// Regenerates all seats for a specific flight based on updated aircraft configuration.
    /// Deletes all existing seats and creates new ones from aircraft cabin configuration.
    /// </summary>
    private async Task RegenerateFlightSeatsAsync(
        Flight flight,
        Aircraft aircraft,
        CancellationToken cancellationToken)
    {
        // Delete all existing seats for this flight
        var existingSeats = await _seatRepository.FindAsync(
            s => s.FlightId == flight.Id,
            cancellationToken);

        foreach (var seat in existingSeats)
        {
            _seatRepository.Remove(seat);
        }

        // Generate new seats from updated aircraft configuration
        int totalSeats = 0;
        
        foreach (var cabin in aircraft.Cabins)
        {
            if (!HasPrice(flight, cabin.CabinClass))
                continue;

            var letters = ParseJson(cabin.SeatLettersJson);
            var window = ParseJson(cabin.WindowSeatsJson);
            var aisle = ParseJson(cabin.AisleSeatsJson);
            var middle = ParseJson(cabin.MiddleSeatsJson);

            if (letters.Count == 0)
                continue;

            for (int row = 1; row <= cabin.Rows; row++)
            {
                foreach (var letter in letters)
                {
                    var seatType = DetermineSeatType(letter, letters, window, aisle, middle);
                    var price = seatType switch
                    {
                        SeatType.Window => WindowPrice,
                        SeatType.Aisle => AislePrice,
                        _ => MiddlePrice
                    };

                    await _seatRepository.AddAsync(new Seat
                    {
                        FlightId = flight.Id,
                        Row = row,
                        Letter = letter,
                        CabinClass = cabin.CabinClass,
                        SeatType = seatType,
                        Status = SeatStatus.Available,
                        ExtraPrice = price
                    }, cancellationToken);

                    totalSeats++;
                }
            }
        }

        // Update flight total and available seats
        flight.TotalSeats = totalSeats;
        flight.AvailableSeats = totalSeats;
        _flightRepository.Update(flight);
    }

    /// <summary>
    /// Checks if a cabin class has a price set on the flight.
    /// </summary>
    private static bool HasPrice(Flight f, CabinClass cc) => cc switch
    {
        CabinClass.Economy => f.PriceEconomy.HasValue,
        CabinClass.PremiumEconomy => f.PricePremiumEconomy.HasValue,
        CabinClass.Business => f.PriceBusiness.HasValue,
        CabinClass.First => f.PriceFirst.HasValue,
        _ => false
    };

    /// <summary>
    /// Determines seat type based on position and explicit categorization.
    /// </summary>
    private static SeatType DetermineSeatType(
        string letter,
        List<string> all,
        List<string> window,
        List<string> aisle,
        List<string> middle)
    {
        if (window.Contains(letter)) return SeatType.Window;
        if (aisle.Contains(letter)) return SeatType.Aisle;
        if (middle.Contains(letter)) return SeatType.Middle;
        
        // If not explicitly listed, derive from position in the row
        int idx = all.IndexOf(letter);
        if (idx == 0 || idx == all.Count - 1) return SeatType.Window;
        return SeatType.Middle;
    }
}
