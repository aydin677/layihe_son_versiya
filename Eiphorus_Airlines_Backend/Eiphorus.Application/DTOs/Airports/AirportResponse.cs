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
}
