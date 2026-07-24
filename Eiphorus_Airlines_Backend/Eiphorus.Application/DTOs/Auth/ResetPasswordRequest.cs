namespace Eiphorus.Application.DTOs.Auth;

/// <summary>
/// Şifre sıfırlama isteği. E-posta ile gelen token ve yeni şifre içerir.
/// </summary>
public class ResetPasswordRequest
{
    public string Email       { get; set; } = string.Empty;
    public string Token       { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
    public string ConfirmNewPassword { get; set; } = string.Empty;
}
