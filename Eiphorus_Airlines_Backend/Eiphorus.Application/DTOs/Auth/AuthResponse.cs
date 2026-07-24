namespace Eiphorus.Application.DTOs.Auth;

/// <summary>
/// Başarılı login ve register işlemlerinin ortak yanıt DTO'su.
/// </summary>
public class AuthResponse
{
    public string ParticipantNumber { get; set; } = string.Empty;
    public string FullName          { get; set; } = string.Empty;
    public string Email             { get; set; } = string.Empty;
    public string Token             { get; set; } = string.Empty;
    public string RefreshToken      { get; set; } = string.Empty;
    public DateTime ExpiresAt       { get; set; }
}
