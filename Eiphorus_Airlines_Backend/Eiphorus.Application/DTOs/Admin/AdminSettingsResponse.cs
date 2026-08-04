namespace Eiphorus.Application.DTOs.Admin;

/// <summary>
/// Combined settings response for the Admin Settings page.
/// Contains admin profile, system settings, and reservation rules.
/// </summary>
public class AdminSettingsResponse
{
    /// <summary>
    /// Admin profile information.
    /// </summary>
    public AdminProfileDto Profile { get; set; } = new();

    /// <summary>
    /// System default settings.
    /// </summary>
    public SystemSettingsDto System { get; set; } = new();

    /// <summary>
    /// Reservation cancellation and refund rules.
    /// </summary>
    public ReservationRulesDto ReservationRules { get; set; } = new();
}

/// <summary>
/// Admin profile DTO (for response).
/// </summary>
public class AdminProfileDto
{
    /// <summary>
    /// Admin's first name.
    /// </summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// Admin's last name.
    /// </summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// Admin's email address.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Admin's phone number (optional).
    /// </summary>
    public string? Phone { get; set; }
}
