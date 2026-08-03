namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Service for cleaning up finished trips and historical booking data
/// according to the privacy policy and data retention requirements.
/// 
/// This is a separate concern from account deletion and should be run
/// as a scheduled background job (e.g., daily cleanup task).
/// </summary>
public interface IBookingCleanupService
{
    /// <summary>
    /// Cleans up all finished checked-in bookings (trips that have completely ended).
    /// 
    /// For one-way trips: Departure + duration has passed
    /// For round-trip trips: Return departure + duration has passed
    /// 
    /// Deletion order:
    /// 1. Delete BookingExtras
    /// 2. Delete SeatReservations
    /// 3. Delete SeatHolds (by seat codes)
    /// 4. Release Seats (Status = Available)
    /// 5. Delete Booking
    /// 
    /// Returns the number of bookings cleaned up.
    /// </summary>
    Task<int> CleanupFinishedTripsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the count of finished checked-in bookings that are eligible for cleanup.
    /// Useful for monitoring and reporting.
    /// </summary>
    Task<int> GetFinishedTripsCountAsync(CancellationToken cancellationToken = default);
}
