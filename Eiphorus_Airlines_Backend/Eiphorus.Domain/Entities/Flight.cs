using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Entities;

/// <summary>
/// Represents an actual bookable flight instance generated from a FlightSchedule.
/// Each Flight has a specific date and can be booked by passengers.
/// </summary>
public class Flight
{
    public int Id { get; set; }

    public string Airline { get; set; } = string.Empty;
    public string FlightNumber { get; set; } = string.Empty;

    // ── Link to Schedule ─────────────────────────────────────
    /// <summary>The schedule template this flight was generated from (nullable for legacy flights)</summary>
    public int? FlightScheduleId { get; set; }
    public FlightSchedule? FlightSchedule { get; set; }

    // ── Actual Flight Date ───────────────────────────────────
    /// <summary>The actual date this flight operates</summary>
    public DateOnly FlightDate { get; set; }

    // ── Route ────────────────────────────────────────────────
    public string RouteFrom { get; set; } = string.Empty;
    public string RouteTo { get; set; } = string.Empty;

    // ── Schedule ─────────────────────────────────────────────
    public TimeOnly DepartureTime { get; set; }
    public TimeOnly ArrivalTime { get; set; }
    public int DurationMinutes { get; set; }

    // ── Prices ───────────────────────────────────────────────
    public string PriceCurrency { get; set; } = "USD";
    public decimal? PriceEconomy { get; set; }
    public decimal? PricePremiumEconomy { get; set; }
    public decimal? PriceBusiness { get; set; }
    public decimal? PriceFirst { get; set; }

    // ── Trip & operation ─────────────────────────────────────
    public TripType TripType { get; set; }

    /// <summary>Legacy field - kept for backward compatibility (can be removed after migration)</summary>
    public DateOnly OperationStartDate { get; set; }
    
    /// <summary>Legacy field - kept for backward compatibility (can be removed after migration)</summary>
    public DateOnly OperationEndDate { get; set; }

    /// <summary>Legacy field - kept for backward compatibility (can be removed after migration)</summary>
    public string DaysOfWeekJson { get; set; } = string.Empty;

    public int Stops { get; set; }
    public FlightStatus Status { get; set; } = FlightStatus.Scheduled;

    // ── Capacity Management ──────────────────────────────────
    /// <summary>Number of available seats remaining</summary>
    public int AvailableSeats { get; set; }

    /// <summary>Total capacity of the aircraft</summary>
    public int TotalSeats { get; set; }

    // ── Foreign keys ─────────────────────────────────────────
    public int AircraftId { get; set; }
    public Aircraft Aircraft { get; set; } = null!;

    public int DepartureAirportId { get; set; }
    public Airport DepartureAirport { get; set; } = null!;

    public int ArrivalAirportId { get; set; }
    public Airport ArrivalAirport { get; set; } = null!;

    // ── Return leg (Round Trip only — null for One Way) ──────────────
    // Stores the return flight data on the same row so EA102 and EA201
    // are single products, not split into separate EA102R / EA201R rows.
    // All fields nullable: when null the flight is treated as One Way.

    public DateOnly? ReturnFlightDate      { get; set; }
    public TimeOnly? ReturnDepartureTime   { get; set; }
    public TimeOnly? ReturnArrivalTime     { get; set; }
    public int?      ReturnDurationMinutes { get; set; }

    public int?     ReturnDepartureAirportId { get; set; }
    public Airport? ReturnDepartureAirport   { get; set; }

    public int?     ReturnArrivalAirportId { get; set; }
    public Airport? ReturnArrivalAirport   { get; set; }

    // ── Audit ────────────────────────────────────────────────
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // ── Navigation ───────────────────────────────────────────
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Seat> Seats { get; set; } = new List<Seat>();
    public ICollection<SeatReservation> SeatReservations { get; set; } = new List<SeatReservation>();
}

