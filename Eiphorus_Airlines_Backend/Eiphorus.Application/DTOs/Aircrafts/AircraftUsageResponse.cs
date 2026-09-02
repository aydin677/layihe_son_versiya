namespace Eiphorus.Application.DTOs.Aircrafts;

/// <summary>
/// Response DTO indicating whether an aircraft has bookings and what fields can be edited.
/// </summary>
public class AircraftUsageResponse
{
    /// <summary>
    /// Whether the aircraft is currently assigned to any flights or schedules.
    /// This does NOT block editing - only bookings block editing.
    /// </summary>
    public bool IsUsed { get; set; }
    
    /// <summary>
    /// Whether seat layout and cabin configuration can be edited.
    /// False ONLY if aircraft has flights with actual bookings/reservations.
    /// True if aircraft is assigned to flights but has zero bookings.
    /// </summary>
    public bool CanEditSeats { get; set; }
    
    /// <summary>
    /// Number of flights using this aircraft.
    /// </summary>
    public int FlightCount { get; set; }
    
    /// <summary>
    /// Number of bookings associated with this aircraft's flights.
    /// If this is > 0, seat configuration cannot be changed.
    /// If this is 0, seat configuration can be changed even if FlightCount > 0.
    /// </summary>
    public int BookingCount { get; set; }
    
    /// <summary>
    /// Whether the aircraft has active flights (not completed, not cancelled, operational interval not ended).
    /// If true, the aircraft model cannot be edited.
    /// </summary>
    public bool HasActiveFlights { get; set; }
    
    /// <summary>
    /// Number of active flights using this aircraft.
    /// </summary>
    public int ActiveFlightCount { get; set; }
}
