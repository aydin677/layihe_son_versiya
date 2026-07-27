namespace Eiphorus.Application.DTOs.Auth;

/// <summary>
/// Yeni kullanıcı kayıt isteği DTO'su.
/// Frontend register.html formundaki alanlarla birebir eşleşir.
/// </summary>
public class RegisterRequest
{
    public string FirstName      { get; set; } = string.Empty;
    public string LastName       { get; set; } = string.Empty;

    /// <summary>ISO 8601. Örn: "1990-05-20"</summary>
    public DateOnly BirthDate    { get; set; }

    /// <summary>"male" veya "female"</summary>
    public string Gender         { get; set; } = string.Empty;

    /// <summary>"passport" veya "id_card"</summary>
    public string DocumentType   { get; set; } = string.Empty;
    public string DocumentNumber { get; set; } = string.Empty;

    /// <summary>Belge geçerlilik süresi. ISO 8601.</summary>
    public DateOnly ExpiryDate   { get; set; }

    /// <summary>ISO 3166-1 alpha-2 vatandaşlık kodu. Örn: "AZ"</summary>
    public string Citizenship    { get; set; } = string.Empty;

    /// <summary>ISO 3166-1 alpha-2 telefon ülke kodu. Örn: "AZ"</summary>
    public string CountryCode    { get; set; } = string.Empty;

    /// <summary>Uluslararası çağrı kodu. Örn: "+994"</summary>
    public string CallingCode    { get; set; } = string.Empty;

    /// <summary>Ulusal numara kısmı (ülke kodu dahil değil).</summary>
    public string Phone          { get; set; } = string.Empty;

    public string Email          { get; set; } = string.Empty;
    public string Password       { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;

    /// <summary>Kayıt sırasında seçilen dil kodu. Örn: "az", "en", "ru"</summary>
    public string Language       { get; set; } = "en";
}
