namespace Eiphorus.Domain.Entities;

/// <summary>
/// Ülke bilgisi. ISO 3166-1 alpha-2 kodu ve uluslararası telefon kodu içerir.
/// Kayıt formunda vatandaşlık ve ülke kodu dropdown'ları için kullanılır.
/// </summary>
public class Country
{
    public int Id { get; set; }

    /// <summary>ISO 3166-1 alpha-2 ülke kodu. Örn: AZ, GB, US</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Uluslararası telefon kodu. Örn: +994, +44, +1</summary>
    public string PhoneCode { get; set; } = string.Empty;

    // Navigation properties
    public ICollection<AppUser> Users { get; set; } = new List<AppUser>();
}
