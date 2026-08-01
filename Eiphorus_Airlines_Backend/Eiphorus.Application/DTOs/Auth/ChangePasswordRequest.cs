using System.ComponentModel.DataAnnotations;

namespace Eiphorus.Application.DTOs.Auth;

/// <summary>
/// Request to change the authenticated user's password.
/// </summary>
public class ChangePasswordRequest
{
    [Required(ErrorMessage = "Current password is required.")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "New password is required.")]
    [MinLength(6, ErrorMessage = "New password must be at least 6 characters.")]
    public string NewPassword { get; set; } = string.Empty;
}
