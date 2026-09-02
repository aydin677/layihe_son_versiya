using System.ComponentModel.DataAnnotations;

namespace Eiphorus.Application.DTOs.Admin;

/// <summary>
/// DTO for reservation cancellation and refund rules.
/// </summary>
public class ReservationRulesDto
{
    /// <summary>
    /// Refund percentage for cancellations more than 7 days before flight (0-100).
    /// </summary>
    [Required(ErrorMessage = "Refund over 7 days is required")]
    [Range(0, 100, ErrorMessage = "Refund percentage must be between 0 and 100")]
    public int RefundOver7Days { get; set; } = 100;

    /// <summary>
    /// Refund percentage for cancellations between 24 hours and 7 days before flight (0-100).
    /// </summary>
    [Required(ErrorMessage = "Refund 24h to 7 days is required")]
    [Range(0, 100, ErrorMessage = "Refund percentage must be between 0 and 100")]
    public int Refund24hTo7d { get; set; } = 80;

    /// <summary>
    /// Refund percentage for cancellations between 3 and 24 hours before flight (0-100).
    /// </summary>
    [Required(ErrorMessage = "Refund 3h to 24h is required")]
    [Range(0, 100, ErrorMessage = "Refund percentage must be between 0 and 100")]
    public int Refund3hTo24h { get; set; } = 50;

    // NOTE: Cancellation settings removed - now using fixed rules
}
