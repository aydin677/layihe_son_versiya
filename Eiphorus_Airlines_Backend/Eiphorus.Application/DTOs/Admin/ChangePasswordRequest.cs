using System.ComponentModel.DataAnnotations;

namespace Eiphorus.Application.DTOs.Admin;

/// <summary>
/// Request DTO for changing admin password.
/// </summary>
public class ChangePasswordRequest
{
    /// <summary>
    /// Current password for verification.
    /// </summary>
    [Required(ErrorMessage = "Current password is required")]
    public string CurrentPassword { get; set; } = string.Empty;

    /// <summary>
    /// New password.
    /// </summary>
    [Required(ErrorMessage = "New password is required")]
    [MinLength(6, ErrorMessage = "Password must be at least 6 characters")]
    public string NewPassword { get; set; } = string.Empty;

    /// <summary>
    /// Confirm new password.
    /// </summary>
    [Required(ErrorMessage = "Confirm password is required")]
    [Compare("NewPassword", ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
