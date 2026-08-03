using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines_Backend.Controllers;

/// <summary>
/// Admin panel controller.
/// Provides endpoints for administrative operations and statistics.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        IAdminService adminService,
        ILogger<AdminController> logger)
    {
        _adminService = adminService;
        _logger = logger;
    }

    /// <summary>
    /// Gets dashboard statistics.
    /// </summary>
    /// <returns>Dashboard stats including user count, flight count, booking count, and total revenue.</returns>
    [HttpGet("dashboard/stats")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetDashboardStats(CancellationToken cancellationToken)
    {
        try
        {
            var stats = await _adminService.GetDashboardStatsAsync(cancellationToken);
            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve dashboard stats");
            return StatusCode(500, new { message = "Failed to retrieve dashboard statistics." });
        }
    }
}
