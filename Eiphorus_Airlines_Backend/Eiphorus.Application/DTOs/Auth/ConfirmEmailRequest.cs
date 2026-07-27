using System.ComponentModel.DataAnnotations;

namespace Eiphorus.Application.DTOs.Auth;

/// <summary>
/// E-posta doğrulama isteği.
/// </summary>
public class ConfirmEmailRequest
{
    /// <summary>Doğrulanacak e-posta adresi</summary>
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    /// <summary>Doğrulama token'ı (URL'den gelir)</summary>
    [Required]
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Select Flight akışından mı geldi?
    /// true ise JWT token dönecek (auto-login).
    /// false ise sadece success dönecek.
    /// </summary>
    public bool FromSelectFlight { get; set; } = false;
}
