using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Entities;

/// <summary>
/// Represents a seat reservation for a specific flight and booking.
/// Links a passenger's booking to a specific seat on a specific flight.
/// </summary>
public class SeatReservation
{
    public int Id { get; set; }

    // ── Foreign Keys ─────────────────────────────────────────
    public int FlightId { get; set; }
    public Flight Flight { get; set; } = null!;

    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;

    public int SeatId { get; set; }
    public Seat Seat { get; set; } = null!;

    // ── Seat Information ─────────────────────────────────────
    /// <summary>Seat code at time of reservation. Example: 3C</summary>
    public string SeatCode { get; set; } = string.Empty;

    public CabinClass CabinClass { get; set; }
    public SeatType SeatType { get; set; }

    /// <summary>Extra charge for this seat (USD)</summary>
    public decimal SeatPrice { get; set; } = 0;

    // ── Passenger Information ────────────────────────────────
    /// <summary>Passenger name for this seat</summary>
    public string? PassengerName { get; set; }

    /// <summary>Passenger document number</summary>
    public string? PassengerDocument { get; set; }

    // ── Status ───────────────────────────────────────────────
    /// <summary>Is this reservation confirmed?</summary>
    public bool IsConfirmed { get; set; } = false;

    /// <summary>Has the passenger checked in?</summary>
    public bool IsCheckedIn { get; set; } = false;

    // ── Audit ────────────────────────────────────────────────
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
