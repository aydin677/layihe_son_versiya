using Eiphorus.Domain.Entities;

namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// Minimal read/write access to SeatHold rows needed by the reservation flow.
/// Full realtime hold management (create, release, expire) lives in
/// ISeatRealtimeService/SeatRealtimeService.
/// </summary>
public interface ISeatHoldRepository
{
    /// <summary>
    /// Returns the active (non-confirmed, non-expired) hold for a specific seat,
    /// or null if none exists.
    /// </summary>
    Task<SeatHold?> GetActiveHoldForSeatAsync(
        int seatId,
        int flightId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a hold as confirmed so the cleanup service no longer treats it
    /// as an active lock and will not revert the seat to Available.
    /// </summary>
    Task ConfirmHoldAsync(
        SeatHold hold,
        CancellationToken cancellationToken = default);
}
