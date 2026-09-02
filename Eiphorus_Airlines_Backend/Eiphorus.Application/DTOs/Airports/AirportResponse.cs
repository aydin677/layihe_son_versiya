namespace Eiphorus.Application.DTOs.Airports;

/// <summary>
/// Havalimanı bilgisi yanıt DTO'su.
/// Returns localized airport data based on language parameter.
/// </summary>
public class AirportResponse
{
    public int     Id      { get; set; }
    public string  Code    { get; set; } = string.Empty;
    public string  Name    { get; set; } = string.Empty;
    public string  City    { get; set; } = string.Empty;
    public string  Country { get; set; } = string.Empty;

    /// <summary>
    /// IANA time zone identifier for this airport's local timezone.
    /// Examples: "Asia/Baku", "Europe/Istanbul", "America/New_York"
    /// </summary>
    public string  TimeZoneId    { get; set; } = "UTC";

    /// <summary>
    /// UTC offset in fractional hours at the time of the API call.
    /// Computed server-side from TimeZoneId so DST is applied correctly.
    /// Example: UTC+4 = 4.0, UTC-5:30 = -5.5
    /// </summary>
    public decimal UtcOffsetHours { get; set; }
    
    /// <summary>
    /// Number of non-cancelled flights associated with this airport (departure or arrival, any leg).
    /// Excludes Cancelled flights.
    /// </summary>
    public int FlightCount { get; set; }
    
    /// <summary>
    /// Number of planned flights associated with this airport (status = Scheduled only).
    /// Used to determine if airport can be edited.
    /// </summary>
    public int PlannedFlightCount { get; set; }
    
    /// <summary>
    /// Number of in-progress flights associated with this airport (status = Departed only).
    /// Used to determine if airport can be edited.
    /// </summary>
    public int InProgressFlightCount { get; set; }
    
    /// <summary>
    /// Airport status: true if has planned OR in-progress flights (Aktiv), false otherwise (Qeyri-aktiv).
    /// </summary>
    public bool IsActive { get; set; }
}
