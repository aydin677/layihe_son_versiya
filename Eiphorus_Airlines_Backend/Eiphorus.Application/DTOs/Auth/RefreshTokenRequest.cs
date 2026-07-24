namespace Eiphorus.Application.DTOs.Auth;

/// <summary>
/// Access token yenileme isteği.
/// </summary>
public class RefreshTokenRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}
