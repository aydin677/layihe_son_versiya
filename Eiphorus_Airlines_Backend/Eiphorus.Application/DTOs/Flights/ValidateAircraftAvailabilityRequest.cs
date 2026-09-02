namespace Eiphorus.Application.DTOs.Flights;

/// <summary>
/// Request to validate aircraft availability for a flight.
/// Used by admin panel to check availability before submission.
/// </summary>
public class ValidateAircraftAvailabilityRequest
{
    /// <summary>
    /// Aircraft ID to check availability for.
    /// </summary>
    public int AircraftId { get; set; }

    /// <summary>
    /// Outbound flight date (YYYY-MM-DD).
    /// </summary>
    public DateOnly FlightDate { get; set; }

    /// <summary>
    /// Outbound departure time (HH:mm).
    /// </summary>
    public TimeOnly DepartureTime { get; set; }

    /// <summary>
    /// Outbound departure airport ID.
    /// </summary>
    public int DepartureAirportId { get; set; }

    /// <summary>
    /// Outbound arrival airport ID.
    /// </summary>
    public int ArrivalAirportId { get; set; }

    /// <summary>
    /// Outbound flight duration in minutes.
    /// </summary>
    public int DurationMinutes { get; set; }

    /// <summary>
    /// Is this a round trip flight?
    /// </summary>
    public bool IsRoundTrip { get; set; }

    /// <summary>
    /// Return flight date (required if IsRoundTrip = true).
    /// </summary>
    public DateOnly? ReturnFlightDate { get; set; }

    /// <summary>
    /// Return departure time (required if IsRoundTrip = true).
    /// </summary>
    public TimeOnly? ReturnDepartureTime { get; set; }

    /// <summary>
    /// Return departure airport ID (required if IsRoundTrip = true).
    /// </summary>
    public int? ReturnDepartureAirportId { get; set; }

    /// <summary>
    /// Return arrival airport ID (required if IsRoundTrip = true).
    /// </summary>
    public int? ReturnArrivalAirportId { get; set; }

    /// <summary>
    /// Return flight duration in minutes (required if IsRoundTrip = true).
    /// </summary>
    public int? ReturnDurationMinutes { get; set; }

    /// <summary>
    /// Flight ID to exclude from validation (for edit mode).
    /// </summary>
    public int? ExcludeFlightId { get; set; }
}
