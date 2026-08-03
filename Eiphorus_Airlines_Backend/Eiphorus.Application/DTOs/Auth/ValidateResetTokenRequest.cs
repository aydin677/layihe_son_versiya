namespace Eiphorus.Application.DTOs.Auth;

/// <summary>
/// Request to validate a password reset token.
/// Used for single-use token tracking.
/// </summary>
public class ValidateResetTokenRequest
{
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
}
