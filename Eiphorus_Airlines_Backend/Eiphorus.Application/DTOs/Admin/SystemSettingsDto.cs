using System.ComponentModel.DataAnnotations;

namespace Eiphorus.Application.DTOs.Admin;

/// <summary>
/// DTO for system default settings (language, currency, timezone).
/// </summary>
public class SystemSettingsDto
{
    /// <summary>
    /// Default system language (e.g., "en", "az", "ru").
    /// </summary>
    [Required(ErrorMessage = "Default language is required")]
    [StringLength(10, ErrorMessage = "Language code cannot exceed 10 characters")]
    public string DefaultLanguage { get; set; } = "en";

    /// <summary>
    /// Default system currency (e.g., "USD", "EUR", "AZN").
    /// </summary>
    [Required(ErrorMessage = "Default currency is required")]
    [StringLength(10, ErrorMessage = "Currency code cannot exceed 10 characters")]
    public string DefaultCurrency { get; set; } = "USD";

    /// <summary>
    /// Default system timezone (e.g., "UTC", "Asia/Baku").
    /// </summary>
    [Required(ErrorMessage = "Default timezone is required")]
    [StringLength(50, ErrorMessage = "Timezone cannot exceed 50 characters")]
    public string DefaultTimezone { get; set; } = "UTC";
}
