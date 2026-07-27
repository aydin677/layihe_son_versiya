using System.ComponentModel.DataAnnotations;

namespace Eiphorus.Application.DTOs.Auth;

/// <summary>
/// Doğrulama e-postasını yeniden gönderme isteği.
/// </summary>
public class ResendVerificationRequest
{
    /// <summary>E-posta adresi</summary>
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}
