namespace Eiphorus.Domain.Entities;

/// <summary>
/// Reserves a passenger count inside a cabin the moment a user successfully
/// enters Seat Selection.  Created BEFORE any individual seat is clicked.
///
/// Purpose: cabin capacity gating.
///
/// When User A enters Seat Selection with 9 passengers in Business:
///   → CabinPassengerReservation { FlightId, CabinClass="Business", UserId=A, PassengerCount=9 }
///
/// Before User B (3 passengers) is allowed to enter:
///   remainingCapacity = CabinCapacity
///                     - sum(confirmed booked passengers)
///                     - sum(active CabinPassengerReservation.PassengerCount)
///   If remainingCapacity &lt; 3 → REJECT entry.
///
/// Release triggers:
///   • User clicks "Select Flight" (starts a new session).
///   • User abandons the booking flow completely.
///   • Reservation expires (ExpiresAtUtc).
///
/// NOT released by:
///   • F5 / refresh
///   • Browser Back / Forward
///   • "Continue to Seat Selection" (Forward button)
/// </summary>
public class CabinPassengerReservation
{
    public int Id { get; set; }

    // ── Identity ──────────────────────────────────────────────────────
    public int    FlightId   { get; set; }
    public Flight Flight     { get; set; } = null!;

    /// <summary>e.g. "Economy", "Business"</summary>
    public string CabinClass { get; set; } = string.Empty;

    /// <summary>ASP.NET Identity user ID who entered Seat Selection.</summary>
    public string UserId     { get; set; } = string.Empty;

    // ── Capacity ──────────────────────────────────────────────────────
    /// <summary>
    /// Number of passengers this user is booking.
    /// Reserved against cabin capacity from the moment the user enters
    /// Seat Selection, regardless of how many seats have been selected.
    /// </summary>
    public int PassengerCount { get; set; }

    // ── Lifecycle ─────────────────────────────────────────────────────
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Reservation expires after the same duration as SeatHold:HoldMinutes.
    /// The SeatHoldCleanupService sweeps this table with the same interval.
    /// </summary>
    public DateTime ExpiresAtUtc { get; set; }

    /// <summary>True once the booking has been confirmed (payment complete).</summary>
    public bool IsConfirmed { get; set; } = false;
}
