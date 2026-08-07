using Eiphorus.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Public system settings endpoints (no authentication required).
/// Provides read-only access to system configuration like reservation policies.
/// </summary>
[ApiController]
[Route("api/system-settings")]
public class SystemSettingsController : ControllerBase
{
    private readonly ISystemSettingsRepository _systemSettingsRepository;

    public SystemSettingsController(ISystemSettingsRepository systemSettingsRepository)
    {
        _systemSettingsRepository = systemSettingsRepository;
    }

    /// <summary>
    /// Gets the current active reservation/cancellation policy.
    /// Used by checkout page to display dynamic policy to customers.
    /// No authentication required - public information.
    /// </summary>
    /// <returns>Current reservation policy configuration</returns>
    [HttpGet("reservation-policy")]
    [ProducesResponseType(typeof(ReservationPolicyResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReservationPolicy(CancellationToken cancellationToken)
    {
        var settings = await _systemSettingsRepository.GetSettingsAsync(cancellationToken);

        var policy = new ReservationPolicyResponse
        {
            RefundOver7Days = settings.RefundOver7Days,
            Refund24hTo7d = settings.Refund24hTo7d,
            Refund3hTo24h = settings.Refund3hTo24h,
            AllowCancellationUnder3h = settings.AllowCancellationUnder3h,
            AllowCancellationAfterCheckin = settings.AllowCancellationAfterCheckin,
            EffectiveFrom = settings.UpdatedAt
        };

        return Ok(policy);
    }
}

/// <summary>
/// DTO for reservation policy response.
/// </summary>
public class ReservationPolicyResponse
{
    /// <summary>Refund percentage for cancellations more than 7 days before flight (0-100)</summary>
    public int RefundOver7Days { get; set; }

    /// <summary>Refund percentage for cancellations 24 hours to 7 days before flight (0-100)</summary>
    public int Refund24hTo7d { get; set; }

    /// <summary>Refund percentage for cancellations 3 to 24 hours before flight (0-100)</summary>
    public int Refund3hTo24h { get; set; }

    /// <summary>Allow cancellations less than 3 hours before departure</summary>
    public bool AllowCancellationUnder3h { get; set; }

    /// <summary>Allow cancellations after online check-in</summary>
    public bool AllowCancellationAfterCheckin { get; set; }

    /// <summary>When this policy became effective</summary>
    public DateTime EffectiveFrom { get; set; }
}
