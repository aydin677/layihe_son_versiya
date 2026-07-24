namespace Eiphorus.Application.DTOs.Auth;

/// <summary>
/// Kullanıcı giriş isteği DTO'su.
/// E-posta ile değil, ParticipantNumber ile login yapılır.
/// </summary>
public class LoginRequest
{
    /// <summary>Sistem tarafından atanan katılımcı numarası. Örn: EP-20240001</summary>
    public string ParticipantNumber { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
