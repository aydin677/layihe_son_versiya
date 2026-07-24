namespace Eiphorus.Application.DTOs.Countries;

/// <summary>
/// Ülke bilgisi yanıt DTO'su.
/// Frontend register.html'deki citizenship ve countryCode dropdown'ları için kullanılır.
/// countries.json (code + phone_code) yapısıyla uyumludur.
/// </summary>
public class CountryResponse
{
    public int    Id        { get; set; }
    public string Code      { get; set; } = string.Empty;
    public string PhoneCode { get; set; } = string.Empty;
}
