using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Application.Services;

/// <summary>
/// Background service for cleaning up finished trips and historical booking data.
/// 
/// Responsibilities:
/// - Clean up checked-in bookings after trips have completely finished
/// - Delete all related child records (BookingExtras, SeatReservations, SeatHolds)
/// - Release seats for future bookings
/// 
/// This service should be invoked by a scheduled background job (e.g., daily at 2 AM).
/// It is separate from account deletion to maintain proper separation of concerns.
/// </summary>
public class BookingCleanupService : IBookingCleanupService
{
    private readonly IBookingRepository _bookingRepository;
    private readonly ISeatRepository _seatRepository;
    private readonly IRepository<SeatReservation> _seatReservationRepository;
    private readonly IRepository<BookingExtra> _bookingExtraRepository;
    private readonly IRepository<SeatHold> _seatHoldRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<BookingCleanupService> _logger;

    public BookingCleanupService(
        IBookingRepository bookingRepository,
        ISeatRepository seatRepository,
        IRepository<SeatReservation> seatReservationRepository,
        IRepository<BookingExtra> bookingExtraRepository,
        IRepository<SeatHold> seatHoldRepository,
        IUnitOfWork unitOfWork,
        ILogger<BookingCleanupService> logger)
    {
        _bookingRepository = bookingRepository;
        _seatRepository = seatRepository;
        _seatReservationRepository = seatReservationRepository;
        _bookingExtraRepository = bookingExtraRepository;
        _seatHoldRepository = seatHoldRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<int> CleanupFinishedTripsAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("BookingCleanup: Starting cleanup of finished trips");

        // Get all checked-in bookings
        var allBookings = await _bookingRepository.GetAllAsync(cancellationToken);
        var checkedInBookings = allBookings
            .Where(b => b.Status == BookingStatus.CheckedIn)
            .ToList();

        _logger.LogInformation(
            "BookingCleanup: Found {Count} checked-in bookings to evaluate",
            checkedInBookings.Count);

        // Filter to only finished trips
        var finishedTrips = checkedInBookings
            .Where(IsTripCompletelyFinished)
            .ToList();

        if (!finishedTrips.Any())
        {
            _logger.LogInformation("BookingCleanup: No finished trips to clean up");
            return 0;
        }

        _logger.LogInformation(
            "BookingCleanup: Found {Count} finished trips eligible for cleanup",
            finishedTrips.Count);

        // Delete each finished trip with all child records
        foreach (var booking in finishedTrips)
        {
            await DeleteFinishedBookingAsync(booking, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "BookingCleanup: Successfully cleaned up {Count} finished trips",
            finishedTrips.Count);

        return finishedTrips.Count;
    }

    public async Task<int> GetFinishedTripsCountAsync(CancellationToken cancellationToken = default)
    {
        var allBookings = await _bookingRepository.GetAllAsync(cancellationToken);
        var checkedInBookings = allBookings
            .Where(b => b.Status == BookingStatus.CheckedIn)
            .ToList();

        return checkedInBookings.Count(IsTripCompletelyFinished);
    }

    /// <summary>
    /// Helper method to check if a checked-in trip has completely finished.
    /// For one-way: flight must have departed + duration passed
    /// For round-trip: return flight must have departed + duration passed
    /// </summary>
    private bool IsTripCompletelyFinished(Booking booking)
    {
        if (booking.Flight is null)
        {
            _logger.LogWarning(
                "IsTripCompletelyFinished: Flight not loaded for booking {BookingRef}",
                booking.BookingReference);
            return false;
        }

        var now = DateTime.UtcNow;

        // For round-trip bookings
        if (booking.TripType == TripType.RoundTrip)
        {
            // Check if return flight is complete
            if (booking.Flight.ReturnFlightDate.HasValue &&
                booking.Flight.ReturnDepartureTime.HasValue &&
                booking.Flight.ReturnDurationMinutes.HasValue)
            {
                var returnDeparture = booking.Flight.ReturnFlightDate.Value
                    .ToDateTime(booking.Flight.ReturnDepartureTime.Value, DateTimeKind.Utc);
                var returnCompletion = returnDeparture.AddMinutes(booking.Flight.ReturnDurationMinutes.Value);
                
                return now > returnCompletion;
            }
            
            // If return flight data is missing, treat as incomplete
            return false;
        }
        else
        {
            // For one-way bookings
            var outboundDeparture = booking.Flight.FlightDate
                .ToDateTime(booking.Flight.DepartureTime, DateTimeKind.Utc);
            var outboundCompletion = outboundDeparture.AddMinutes(booking.Flight.DurationMinutes);
            
            return now > outboundCompletion;
        }
    }

    /// <summary>
    /// Delete a finished booking with all child records in the correct order.
    /// </summary>
    private async Task DeleteFinishedBookingAsync(
        Booking booking,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "BookingCleanup: Deleting finished booking {BookingRef} (Trip: {TripType}, UserId: {UserId})",
            booking.BookingReference,
            booking.TripType,
            booking.UserId ?? "null");

        // 1. Delete BookingExtras
        if (booking.Extras?.Any() == true)
        {
            _logger.LogInformation(
                "BookingCleanup: Deleting {Count} BookingExtras for booking {BookingRef}",
                booking.Extras.Count, booking.BookingReference);
            
            foreach (var extra in booking.Extras.ToList())
            {
                _bookingExtraRepository.Remove(extra);
            }
        }

        // 2. Delete SeatReservations
        if (booking.SeatReservations?.Any() == true)
        {
            _logger.LogInformation(
                "BookingCleanup: Deleting {Count} SeatReservations for booking {BookingRef}",
                booking.SeatReservations.Count, booking.BookingReference);
            
            foreach (var seatReservation in booking.SeatReservations.ToList())
            {
                _seatReservationRepository.Remove(seatReservation);
            }
        }

        // 3. Delete SeatHolds (by specific seat codes only)
        if (!string.IsNullOrWhiteSpace(booking.SelectedSeat))
        {
            var seatCodes = booking.SelectedSeat.Split(',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            // Skip if flight was deleted
            if (!booking.FlightId.HasValue)
            {
                return;
            }

            foreach (var code in seatCodes)
            {
                var seat = await _seatRepository.GetSeatByCodeAsync(
                    booking.FlightId.Value, code, cancellationToken);
                
                if (seat is not null)
                {
                    var holds = (await _seatHoldRepository.GetAllAsync(cancellationToken))
                        .Where(h => h.FlightId == booking.FlightId.Value && h.SeatId == seat.Id)
                        .ToList();
                    
                    if (holds.Any())
                    {
                        _logger.LogInformation(
                            "BookingCleanup: Deleting {Count} SeatHolds for seat {SeatCode} on booking {BookingRef}",
                            holds.Count, code, booking.BookingReference);
                        
                        foreach (var hold in holds)
                        {
                            _seatHoldRepository.Remove(hold);
                        }
                    }
                }
            }
        }

        // 4. Release Seats (mark as Available)
        // Note: Seats should already be Available from the flight completion,
        // but we ensure it here for consistency
        if (!string.IsNullOrWhiteSpace(booking.SelectedSeat))
        {
            // Skip if flight was deleted
            if (!booking.FlightId.HasValue)
            {
                return;
            }
            
            var seatCodes = booking.SelectedSeat.Split(',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            
            _logger.LogInformation(
                "BookingCleanup: Releasing {Count} seats for booking {BookingRef}: {Seats}",
                seatCodes.Length, booking.BookingReference, string.Join(", ", seatCodes));

            foreach (var code in seatCodes)
            {
                var seat = await _seatRepository.GetSeatByCodeAsync(
                    booking.FlightId.Value, code, cancellationToken);
                if (seat is not null)
                {
                    seat.Status = SeatStatus.Available;
                    _seatRepository.Update(seat);
                }
            }
        }

        // 5. Delete the Booking itself
        _logger.LogInformation(
            "BookingCleanup: Deleting booking {BookingRef}",
            booking.BookingReference);
        _bookingRepository.Remove(booking);
    }
}
