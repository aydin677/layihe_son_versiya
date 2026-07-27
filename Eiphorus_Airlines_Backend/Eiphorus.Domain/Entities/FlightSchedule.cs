using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Entities;

/// <summary>
/// FlightSchedule represents a predefined flight template/rule.
/// It's used to automatically generate actual Flight instances for booking.
/// </summary>
public class FlightSchedule
{
    public int Id { get; set; }

    public string Airline { get; set; } = "Eiphorus Airlines";
    
    /// <summary>Flight number prefix. Actual flights will use this + date suffix. Example: EA201</summary>
    public string FlightNumberPrefix { get; set; } = string.Empty;

    // ── Route ────────────────────────────────────────────────
    public int DepartureAirportId { get; set; }
    public Airport DepartureAirport { get; set; } = null!;

    public int ArrivalAirportId { get; set; }
    public Airport ArrivalAirport { get; set; } = null!;

    // ── Schedule ─────────────────────────────────────────────
    /// <summary>Scheduled departure time (daily schedule)</summary>
    public TimeOnly DepartureTime { get; set; }

    /// <summary>Scheduled arrival time</summary>
    public TimeOnly ArrivalTime { get; set; }

    /// <summary>Flight duration in minutes</summary>
    public int DurationMinutes { get; set; }

    // ── Operating Period ─────────────────────────────────────
    /// <summary>Schedule validity start date</summary>
    public DateOnly ValidFrom { get; set; }

    /// <summary>Schedule validity end date</summary>
    public DateOnly ValidTo { get; set; }

    /// <summary>Days of week this flight operates (1=Monday...7=Sunday). JSON array: "[1,2,3,4,5,6,7]"</summary>
    public string DaysOfWeekJson { get; set; } = string.Empty;

    // ── Aircraft & Configuration ─────────────────────────────
    public int AircraftId { get; set; }
    public Aircraft Aircraft { get; set; } = null!;

    // ── Pricing ──────────────────────────────────────────────
    public string PriceCurrency { get; set; } = "USD";
    public decimal? PriceEconomy { get; set; }
    public decimal? PricePremiumEconomy { get; set; }
    public decimal? PriceBusiness { get; set; }
    public decimal? PriceFirst { get; set; }

    // ── Trip Configuration ───────────────────────────────────
    public TripType TripType { get; set; }
    public int Stops { get; set; } = 0;

    /// <summary>Is this schedule currently active for generating flights?</summary>
    public bool IsActive { get; set; } = true;

    // ── Audit ────────────────────────────────────────────────
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // ── Navigation ───────────────────────────────────────────
    /// <summary>All flights generated from this schedule</summary>
    public ICollection<Flight> GeneratedFlights { get; set; } = new List<Flight>();
}
