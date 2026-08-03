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

    /// <summary>
    /// Gets all bookings for the admin panel bookings table.
    /// </summary>
    /// <returns>List of all bookings sorted by creation date (newest first).</returns>
    [HttpGet("bookings")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAllBookings(CancellationToken cancellationToken)
    {
        try
        {
            var bookings = await _adminService.GetAllBookingsAsync(cancellationToken);
            return Ok(bookings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve bookings");
            return StatusCode(500, new { message = "Failed to retrieve bookings." });
        }
    }

    /// <summary>
    /// Gets all users for the admin panel users table.
    /// </summary>
    /// <returns>List of all users (excluding admin) sorted by registration date.</returns>
    [HttpGet("users")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAllUsers(CancellationToken cancellationToken)
    {
        try
        {
            var users = await _adminService.GetAllUsersAsync(cancellationToken);
            return Ok(users);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve users");
            return StatusCode(500, new { message = "Failed to retrieve users." });
        }
    }

    /// <summary>
    /// Deletes a user account (admin only).
    /// </summary>
    /// <param name="userId">The ID of the user to delete.</param>
    /// <returns>Success or error message.</returns>
    [HttpDelete("users/{userId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUser(string userId, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return BadRequest(new { message = "User ID is required." });
            }

            await _adminService.DeleteUserAccountAsync(userId, cancellationToken);
            return Ok(new { message = "User account deleted successfully." });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "User not found: {UserId}", userId);
            return NotFound(new { message = "User not found." });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Cannot delete user: {UserId}", userId);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete user: {UserId}", userId);
            return StatusCode(500, new { message = "Failed to delete user account." });
        }
    }

    /// <summary>
    /// Gets all flights for the admin panel flights table.
    /// </summary>
    /// <returns>List of all flights with details.</returns>
    [HttpGet("flights")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAllFlights(CancellationToken cancellationToken)
    {
        try
        {
            var flights = await _adminService.GetAllFlightsAsync(cancellationToken);
            return Ok(flights);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve flights");
            return StatusCode(500, new { message = "Failed to retrieve flights." });
        }
    }
}
