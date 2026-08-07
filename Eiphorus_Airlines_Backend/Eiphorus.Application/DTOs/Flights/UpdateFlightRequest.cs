namespace Eiphorus.Application.DTOs.Flights;

/// <summary>
/// Request DTO for updating an existing flight.
/// Maps to all editable Flight entity fields.
/// Note: Updating a flight NEVER modifies existing bookings.
/// Historical bookings remain immutable with their original prices and details.
/// </summary>
public class UpdateFlightRequest
{
    // ── Basic Info ───────────────────────────────────────────
    public string Airline { get; set; } = string.Empty;
    public string FlightNumber { get; set; } = string.Empty;
    public string FlightDate { get; set; } = string.Empty; // Will be parsed to DateOnly

    // ── Route ────────────────────────────────────────────────
    public string RouteFrom { get; set; } = string.Empty;
    public string RouteTo { get; set; } = string.Empty;

    // ── Schedule ─────────────────────────────────────────────
    public string DepartureTime { get; set; } = string.Empty; // Will be parsed to TimeOnly
    public string ArrivalTime { get; set; } = string.Empty;   // Will be parsed to TimeOnly
    public int DurationMinutes { get; set; }

    // ── Prices ───────────────────────────────────────────────
    public string PriceCurrency { get; set; } = "USD";
    public decimal? PriceEconomy { get; set; }
    public decimal? PricePremiumEconomy { get; set; }
    public decimal? PriceBusiness { get; set; }
    public decimal? PriceFirst { get; set; }

    // ── Trip & Status ────────────────────────────────────────
    public string TripType { get; set; } = "OneWay"; // "OneWay" or "RoundTrip"
    public string Status { get; set; } = "Scheduled"; // FlightStatus enum value
    public int Stops { get; set; }

    // ── Capacity ─────────────────────────────────────────────
    public int AvailableSeats { get; set; }
    public int TotalSeats { get; set; }

    // ── Foreign Keys ─────────────────────────────────────────
    public int AircraftId { get; set; }
    public int DepartureAirportId { get; set; }
    public int ArrivalAirportId { get; set; }

    // ── Return Leg (Round Trip only) ─────────────────────────
    public string? ReturnFlightDate { get; set; }      // Will be parsed to DateOnly?
    public string? ReturnDepartureTime { get; set; }   // Will be parsed to TimeOnly?
    public string? ReturnArrivalTime { get; set; }     // Will be parsed to TimeOnly?
    public int? ReturnDurationMinutes { get; set; }
    public int? ReturnDepartureAirportId { get; set; }
    public int? ReturnArrivalAirportId { get; set; }

    // ── Legacy fields (for compatibility) ────────────────────
    public string? OperationStartDate { get; set; }    // Will be parsed to DateOnly
    public string? OperationEndDate { get; set; }      // Will be parsed to DateOnly
    public string DaysOfWeekJson { get; set; } = "[]";
}
