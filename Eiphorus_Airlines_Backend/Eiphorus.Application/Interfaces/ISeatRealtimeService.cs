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
    /// cabinClass isolates holds so Economy 1A and Business 1A are independent.
    /// Fails if the seat is already Pending, Reserved, or Occupied.
    /// </summary>
    Task<HoldResult> HoldSeatAsync(
        int    flightId,
        string cabinClass,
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
        string cabinClass,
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
    /// When <paramref name="currentUserId"/> is provided, seats held by that
    /// user have <see cref="SeatStatusDto.IsOwnedByCurrentUser"/> = true so
    /// the frontend can distinguish blue (own) from yellow (other) without
    /// storing ownership in the browser.
    /// </summary>
    Task<IEnumerable<SeatStatusDto>> GetSeatMapAsync(
        int    flightId,
        string cabinClass,
        string? currentUserId = null,
        CancellationToken ct = default);

    /// <summary>
    /// Counts seats whose current Status is Available for a flight + cabin class.
    /// Subtracts both confirmed reservations (Reserved) and active holds (Pending)
    /// so the result reflects real-time demand, not the stale Flight.AvailableSeats column.
    /// </summary>
    Task<int> CountAvailableSeatsAsync(
        int    flightId,
        string cabinClass,
        CancellationToken ct = default);

    // ── Passenger-count reservation (cabin capacity gate) ─────────────────────

    /// <summary>
    /// Reserve a passenger count for a user entering Seat Selection.
    /// Called the moment the user successfully enters the cabin — before any seat is clicked.
    /// Replaces any existing active reservation for the same user/flight/cabin.
    /// Returns false when the cabin cannot accommodate the requested count.
    /// </summary>
    Task<(bool Success, int Remaining)> ReservePassengersAsync(
        int    flightId,
        string cabinClass,
        string userId,
        int    passengerCount,
        CancellationToken ct = default);

    /// <summary>
    /// Release the passenger-count reservation for a user.
    /// Called when the user starts a new seat-selection session (Select Flight)
    /// or abandons the booking flow completely.
    /// No-op if no active reservation exists.
    /// </summary>
    Task ReleasePassengerReservationAsync(
        int    flightId,
        string cabinClass,
        string userId,
        CancellationToken ct = default);

    /// <summary>
    /// Returns how many passengers can still enter this cabin right now.
    ///   remaining = CabinCapacity
    ///             − sum(active CabinPassengerReservation.PassengerCount)
    ///             − count(seats in Reserved/Occupied status)
    /// This is the authoritative pre-entry capacity check.
    /// </summary>
    Task<int> GetRemainingCabinCapacityAsync(
        int    flightId,
        string cabinClass,
        CancellationToken ct = default);
}

public record HoldResult(bool Success, string Message, string? SeatCode = null);

public record SeatStatusDto(
    int     Id,
    string  SeatCode,
    int     Row,
    string  Letter,
    string  CabinClass,
    string  SeatType,
    string  Status,
    decimal ExtraPrice,
    bool    IsOwnedByCurrentUser = false);
