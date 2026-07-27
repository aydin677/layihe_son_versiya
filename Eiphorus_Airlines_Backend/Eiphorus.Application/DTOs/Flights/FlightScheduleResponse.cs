namespace Eiphorus.Application.DTOs.Flights;

/// <summary>
/// DTO for FlightSchedule entity - represents a flight template/rule.
/// Used by admin interfaces for managing flight schedules.
/// </summary>
public class FlightScheduleResponse
{
    public int Id { get; set; }
    public string Airline { get; set; } = string.Empty;
    public string FlightNumberPrefix { get; set; } = string.Empty;

    // Route information
    public string DepartureAirportCode { get; set; } = string.Empty;
    public string DepartureAirportName { get; set; } = string.Empty;
    public string DepartureCity { get; set; } = string.Empty;
    
    public string ArrivalAirportCode { get; set; } = string.Empty;
    public string ArrivalAirportName { get; set; } = string.Empty;
    public string ArrivalCity { get; set; } = string.Empty;

    // Schedule
    public string DepartureTime { get; set; } = string.Empty;
    public string ArrivalTime { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }

    // Operating period
    public string ValidFrom { get; set; } = string.Empty;
    public string ValidTo { get; set; } = string.Empty;
    public List<int> DaysOfWeek { get; set; } = new();

    // Aircraft
    public string AircraftModel { get; set; } = string.Empty;

    // Pricing
    public FlightPriceDto Prices { get; set; } = null!;

    // Configuration
    public string TripType { get; set; } = string.Empty;
    public int Stops { get; set; }
    public bool IsActive { get; set; }
}
