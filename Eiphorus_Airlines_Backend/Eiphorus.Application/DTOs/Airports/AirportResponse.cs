namespace Eiphorus.Application.DTOs.Airports;

/// <summary>
/// Havalimanı bilgisi yanıt DTO'su.
/// Frontend airports_en.json yapısıyla uyumludur:
/// { code, airport, city, country }
/// </summary>
public class AirportResponse
{
    public int    Id      { get; set; }
    public string Code    { get; set; } = string.Empty;
    public string Airport { get; set; } = string.Empty;
    public string City    { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
}
