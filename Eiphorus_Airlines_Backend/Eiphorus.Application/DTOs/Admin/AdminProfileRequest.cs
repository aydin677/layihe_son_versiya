using System.ComponentModel.DataAnnotations;

namespace Eiphorus.Application.DTOs.Admin;

/// <summary>
/// Request DTO for updating admin profile information.
/// </summary>
public class AdminProfileRequest
{
    /// <summary>
    /// Admin's first name.
    /// </summary>
    [Required(ErrorMessage = "First name is required")]
    [StringLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// Admin's last name.
    /// </summary>
    [Required(ErrorMessage = "Last name is required")]
    [StringLength(50, ErrorMessage = "Last name cannot exceed 50 characters")]
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// Admin's email address.
    /// </summary>
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Admin's phone number (optional).
    /// </summary>
    [Phone(ErrorMessage = "Invalid phone number format")]
    public string? Phone { get; set; }
}
