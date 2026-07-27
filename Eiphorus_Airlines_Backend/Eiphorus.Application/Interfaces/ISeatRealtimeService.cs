namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Handles the real-time lifecycle of seat holds:
///   Available → Pending (hold)  → Available (release / expiry)
///                               → Reserved  (booking confirmed)
///
/// Every state transition is broadcast to all SignalR clients
/// watching the same flight so their seat maps update instantly.
/// </summary>
public interface ISeatRealtimeService
{
    /// <summary>
    /// Place a temporary hold on a seat for a user/connection.
    /// Fails if the seat is already Pending, Reserved, or Occupied.
    /// </summary>
    Task<HoldResult> HoldSeatAsync(
        int    flightId,
        string seatCode,
        string userId,
        string connectionId,
        CancellationToken ct = default);

    /// <summary>
    /// Release a temporary hold (user deselected or navigated away).
    /// Only the hold owner may release; no-op if no hold exists.
    /// </summary>
    Task ReleaseHoldAsync(
        int    flightId,
        string seatCode,
        string userId,
        CancellationToken ct = default);

    /// <summary>
    /// Release ALL holds owned by a SignalR connection ID.
    /// No-op in the current implementation (holds expire via ExpiresAtUtc).
    /// Kept on the interface for future use.
    /// </summary>
    Task ReleaseAllHoldsForConnectionAsync(
        string connectionId,
        CancellationToken ct = default);

    /// <summary>
    /// Promote holds to permanent reservations after payment is confirmed.
    /// </summary>
    Task ConfirmHoldsAsync(
        int                 flightId,
        int                 bookingId,
        IEnumerable<string> seatCodes,
        string              userId,
        CancellationToken   ct = default);

    /// <summary>
    /// Forces a global expiry sweep across ALL flights.
    /// Finds every unconfirmed hold with ExpiresAtUtc &lt;= UtcNow,
    /// resets the seat to Available, and broadcasts SeatStatusChanged.
    /// Called periodically by SeatHoldCleanupService.
    /// </summary>
    Task ExpireAllHoldsAsync(CancellationToken ct = default);

    /// <summary>
    /// Returns the live seat map for a flight + cabin class.
    /// Status reflects holds (Pending), reservations (Reserved/Occupied),
    /// and available seats.
    /// </summary>
    Task<IEnumerable<SeatStatusDto>> GetSeatMapAsync(
        int    flightId,
        string cabinClass,
        CancellationToken ct = default);
}

public record HoldResult(bool Success, string Message, string? SeatCode = null);

public record SeatStatusDto(
    string  SeatCode,
    int     Row,
    string  Letter,
    string  CabinClass,
    string  SeatType,
    string  Status,
    decimal ExtraPrice,
    bool    IsOwnedByCurrentUser = false);
