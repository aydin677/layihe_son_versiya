namespace Eiphorus.Domain.Entities;

/// <summary>
/// A short-lived, per-user seat lock created when a user clicks a seat
/// during the booking session.  Automatically expires after HoldMinutes.
///
/// Rules:
///  - Only one active hold per seat per flight can exist at a time.
///  - When the hold expires it is treated as Released (Available).
///  - A hold is promoted to a permanent SeatReservation when the booking
///    is confirmed after payment.
///  - ConnectionId ties the hold to the SignalR session so it can be
///    released automatically on disconnect.
/// </summary>
public class SeatHold
{
    public int Id { get; set; }

    // ── Seat & flight ─────────────────────────────────────────────────
    public int FlightId { get; set; }
    public Flight Flight { get; set; } = null!;

    public int SeatId { get; set; }
    public Seat Seat { get; set; } = null!;

    /// <summary>Seat code captured at hold time (e.g. "28D").</summary>
    public string SeatCode { get; set; } = string.Empty;

    /// <summary>
    /// Cabin class the seat belongs to (e.g. "Economy", "Business").
    /// Stored so hold queries can be scoped to a specific cabin without
    /// joining back to the Seat entity.
    /// </summary>
    public string CabinClass { get; set; } = string.Empty;

    // ── User ──────────────────────────────────────────────────────────
    /// <summary>ASP.NET Identity user ID of the holder.</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// SignalR connection ID of the holder.
    /// Used to release the hold automatically on disconnect.
    /// </summary>
    public string ConnectionId { get; set; } = string.Empty;

    // ── Lifecycle ─────────────────────────────────────────────────────
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>When this hold expires and the seat becomes Available again.</summary>
    public DateTime ExpiresAtUtc { get; set; }

    /// <summary>True once the hold has been promoted to a confirmed reservation.</summary>
    public bool IsConfirmed { get; set; } = false;
}
