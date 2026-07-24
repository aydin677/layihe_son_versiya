namespace Eiphorus.Application.DTOs.Auth;

/// <summary>
/// Şifremi unuttum isteği. E-posta adresine sıfırlama bağlantısı gönderilir.
/// </summary>
public class ForgotPasswordRequest
{
    public string Email { get; set; } = string.Empty;
}
