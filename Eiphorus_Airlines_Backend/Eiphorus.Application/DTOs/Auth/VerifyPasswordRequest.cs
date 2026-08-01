using System.ComponentModel.DataAnnotations;

namespace Eiphorus.Application.DTOs.Auth;

/// <summary>
/// Request to verify if a password matches the user's current password.
/// Used for real-time validation.
/// </summary>
public class VerifyPasswordRequest
{
    [Required]
    public string Password { get; set; } = string.Empty;
}
