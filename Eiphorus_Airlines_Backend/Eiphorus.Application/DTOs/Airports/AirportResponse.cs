namespace Eiphorus.Application.DTOs.Airports;

/// <summary>
/// Havalimanı bilgisi yanıt DTO'su.
/// Returns localized airport data based on language parameter.
/// </summary>
public class AirportResponse
{
    public int    Id      { get; set; }
    public string Code    { get; set; } = string.Empty;
    public string Name    { get; set; } = string.Empty;
    public string City    { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
}
