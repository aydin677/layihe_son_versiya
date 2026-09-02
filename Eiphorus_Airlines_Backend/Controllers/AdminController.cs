using Eiphorus.Application.DTOs.Admin;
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
    /// Gets detailed information about a specific booking for the admin panel details modal.
    /// </summary>
    /// <param name="bookingReference">The booking reference (e.g. BK-202623840).</param>
    /// <returns>Detailed booking information including payment, timeline, and system data.</returns>
    [HttpGet("bookings/{bookingReference}")]
    [ProducesResponseType(typeof(AdminBookingDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBookingDetail(string bookingReference, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(bookingReference))
            {
                return BadRequest(new { message = "Booking reference is required." });
            }

            var bookingDetail = await _adminService.GetBookingDetailAsync(bookingReference, cancellationToken);
            
            if (bookingDetail == null)
            {
                return NotFound(new { message = "Booking not found." });
            }

            return Ok(bookingDetail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve booking detail for reference: {BookingReference}", bookingReference);
            return StatusCode(500, new { message = "Failed to retrieve booking details." });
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
    /// Cancels a booking as admin (changes status to Cancelled but keeps record).
    /// Handles all booking statuses:
    /// - Already Cancelled: rejects with error
    /// - Pending/Confirmed: cancelled with refund using current policy
    /// - CheckedIn: cancelled with refund using booking's policy snapshot
    /// DELETE /api/admin/bookings/{bookingReference}
    /// </summary>
    /// <param name="bookingReference">The booking reference (e.g. BK-202623840).</param>
    [HttpDelete("bookings/{bookingReference}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteBooking(
        string bookingReference,
        CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(bookingReference))
            {
                return BadRequest(new { message = "Booking reference is required." });
            }

            await _adminService.DeleteBookingAsync(bookingReference, cancellationToken);
            return Ok(new { message = $"Booking {bookingReference} has been cancelled successfully." });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Booking {BookingReference} not found", bookingReference);
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            // Handle already cancelled or other business logic violations
            _logger.LogWarning(ex, "Cannot cancel booking {BookingReference}: {Message}", bookingReference, ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cancel booking {BookingReference}", bookingReference);
            return StatusCode(500, new { message = "Failed to cancel booking." });
        }
    }

    /// <summary>
    /// Physically deletes a cancelled booking or any completed-flight reservation.
    /// This is irreversible.
    /// DELETE /api/admin/bookings/{bookingReference}/permanent
    /// </summary>
    [HttpDelete("bookings/{bookingReference}/permanent")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> PermanentlyDeleteBooking(
        string bookingReference,
        CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(bookingReference))
            {
                return BadRequest(new { message = "Booking reference is required." });
            }

            await _adminService.PermanentlyDeleteBookingAsync(bookingReference, cancellationToken);
            return Ok(new { message = $"Booking {bookingReference} has been permanently deleted." });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Booking {BookingReference} not found", bookingReference);
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            // Handle not-cancelled bookings
            _logger.LogWarning(ex, "Cannot delete booking {BookingReference}: {Message}", bookingReference, ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to permanently delete booking {BookingReference}", bookingReference);
            return StatusCode(500, new { message = "Failed to permanently delete booking." });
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
    /// <param name="language">Language code (az, en, ru) for localized city names. Defaults to 'en'.</param>
    /// <returns>List of all flights with details.</returns>
    [HttpGet("flights")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAllFlights([FromQuery] string language = "en", CancellationToken cancellationToken = default)
    {
        try
        {
            var flights = await _adminService.GetAllFlightsAsync(language, cancellationToken);
            return Ok(flights);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve flights");
            return StatusCode(500, new { message = "Failed to retrieve flights." });
        }
    }

    /// <summary>
    /// Permanently deletes a flight as admin.
    /// Handles all associated reservations first according to their status.
    /// DELETE /api/admin/flights/{flightId}
    /// </summary>
    /// <param name="flightId">The flight ID to delete.</param>
    [HttpDelete("flights/{flightId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteFlight(int flightId, CancellationToken cancellationToken)
    {
        try
        {
            await _adminService.DeleteFlightAsync(flightId, cancellationToken);
            return Ok(new { message = $"Flight with ID {flightId} has been permanently deleted." });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Flight {FlightId} not found", flightId);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete flight {FlightId}", flightId);
            return StatusCode(500, new { message = "Failed to delete flight." });
        }
    }

    /// <summary>
    /// Gets all aircrafts for the admin panel aircrafts table.
    /// </summary>
    /// <returns>List of all aircrafts with details.</returns>
    [HttpGet("aircrafts")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAllAircrafts(CancellationToken cancellationToken)
    {
        try
        {
            var aircrafts = await _adminService.GetAllAircraftsAsync(cancellationToken);
            return Ok(aircrafts);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve aircrafts");
            return StatusCode(500, new { message = "Failed to retrieve aircrafts." });
        }
    }

    /// <summary>
    /// Gets all airports for the admin panel airports table.
    /// </summary>
    /// <param name="language">Language code (az, en, ru) for localized fields. Defaults to 'en'.</param>
    /// <returns>List of all airports with localized fields.</returns>
    [HttpGet("airports")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAllAirports([FromQuery] string language = "en", CancellationToken cancellationToken = default)
    {
        try
        {
            var airports = await _adminService.GetAllAirportsAsync(language, cancellationToken);
            return Ok(airports);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve airports");
            return StatusCode(500, new { message = "Failed to retrieve airports." });
        }
    }

    /// <summary>
    /// Gets a single airport with all language fields for editing.
    /// </summary>
    /// <param name="id">Airport ID.</param>
    /// <returns>Airport detail with all language fields.</returns>
    [HttpGet("airports/{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAirportById(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var airport = await _adminService.GetAirportByIdAsync(id, cancellationToken);
            if (airport == null)
                return NotFound(new { message = $"Airport with ID {id} not found." });

            return Ok(airport);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve airport {AirportId}", id);
            return StatusCode(500, new { message = "Failed to retrieve airport." });
        }
    }

    /// <summary>
    /// Creates a new airport.
    /// </summary>
    /// <param name="request">Airport creation data with multilingual fields.</param>
    /// <returns>Created airport ID.</returns>
    [HttpPost("airports")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateAirport([FromBody] CreateAirportRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var airportId = await _adminService.CreateAirportAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetAllAirports), new { id = airportId }, new { id = airportId, message = "Airport created successfully." });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to create airport: {Message}", ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create airport");
            return StatusCode(500, new { message = "Failed to create airport." });
        }
    }

    /// <summary>
    /// Updates an existing airport.
    /// </summary>
    /// <param name="id">Airport ID.</param>
    /// <param name="request">Airport update data with multilingual fields.</param>
    /// <returns>Success message.</returns>
    [HttpPut("airports/{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateAirport(int id, [FromBody] UpdateAirportRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            await _adminService.UpdateAirportAsync(id, request, cancellationToken);
            return Ok(new { message = "Airport updated successfully." });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Airport not found: {AirportId}", id);
            return NotFound(new { message = "Airport not found." });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to update airport: {Message}", ex.Message);
            
            // Check if it's a planned flight conflict
            if (ex.Message.Contains("planned flight"))
            {
                return Conflict(new { message = ex.Message });
            }
            
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update airport: {AirportId}", id);
            return StatusCode(500, new { message = "Failed to update airport." });
        }
    }

    /// <summary>
    /// Deletes an airport.
    /// </summary>
    /// <param name="id">Airport ID.</param>
    /// <returns>Success or error message.</returns>
    [HttpDelete("airports/{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAirport(int id, CancellationToken cancellationToken)
    {
        try
        {
            await _adminService.DeleteAirportAsync(id, cancellationToken);
            return Ok(new { message = "Airport deleted successfully." });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Airport not found: {AirportId}", id);
            return NotFound(new { message = "Airport not found." });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Cannot delete airport: {Message}", ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete airport: {AirportId}", id);
            return StatusCode(500, new { message = "Failed to delete airport." });
        }
    }

    /// <summary>
    /// Generates comprehensive admin reports with optional date filtering.
    /// GET /api/admin/reports?dateFrom=2024-01-01&dateTo=2024-12-31
    /// </summary>
    /// <param name="dateFrom">Optional start date filter (UTC).</param>
    /// <param name="dateTo">Optional end date filter (UTC).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Comprehensive reports including booking, revenue, flight, passenger, airport, and aircraft statistics.</returns>
    [HttpGet("reports")]
    [ProducesResponseType(typeof(AdminReportsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetReports(
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo,
        CancellationToken cancellationToken)
    {
        try
        {
            var filter = new ReportFilterRequest
            {
                DateFrom = dateFrom,
                DateTo = dateTo
            };

            var reports = await _adminService.GenerateReportsAsync(filter, cancellationToken);
            return Ok(reports);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating admin reports");
            return StatusCode(500, new { message = "An error occurred while generating reports." });
        }
    }

    /// <summary>
    /// Gets all admin settings (profile, system settings, reservation rules).
    /// </summary>
    /// <returns>Admin settings including profile, system defaults, and reservation rules.</returns>
    [HttpGet("settings")]
    [ProducesResponseType(typeof(AdminSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken)
    {
        try
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            var settings = await _adminService.GetSettingsAsync(userId, cancellationToken);
            return Ok(settings);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Admin user not found");
            return NotFound(new { message = "Admin user not found." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve admin settings");
            return StatusCode(500, new { message = "Failed to retrieve admin settings." });
        }
    }

    /// <summary>
    /// Updates admin profile information.
    /// </summary>
    /// <param name="request">Profile update data (first name, last name, email, phone).</param>
    /// <returns>Success message.</returns>
    [HttpPut("settings/profile")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateProfile([FromBody] AdminProfileRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            await _adminService.UpdateProfileAsync(userId, request, cancellationToken);
            return Ok(new { message = "Profile updated successfully." });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Admin user not found");
            return NotFound(new { message = "Admin user not found." });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to update profile: {Message}", ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update admin profile");
            return StatusCode(500, new { message = "Failed to update profile." });
        }
    }

    /// <summary>
    /// Checks if an email address is available for use.
    /// </summary>
    /// <param name="email">Email address to check.</param>
    /// <returns>Object indicating if email is available.</returns>
    [HttpGet("settings/check-email")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CheckEmailAvailability([FromQuery] string email)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return Ok(new { isAvailable = false });
            }

            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            var isAvailable = await _adminService.IsEmailAvailableAsync(email, userId);
            return Ok(new { isAvailable });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check email availability");
            return StatusCode(500, new { message = "Failed to check email availability." });
        }
    }

    /// <summary>
    /// Checks if a phone number is available for use.
    /// </summary>
    /// <param name="phone">Phone number to check.</param>
    /// <returns>Object indicating if phone is available.</returns>
    [HttpGet("settings/check-phone")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CheckPhoneAvailability([FromQuery] string phone)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(phone))
            {
                return Ok(new { isAvailable = false });
            }

            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            var isAvailable = await _adminService.IsPhoneAvailableAsync(phone, userId);
            return Ok(new { isAvailable });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check phone availability");
            return StatusCode(500, new { message = "Failed to check phone availability." });
        }
    }

    /// <summary>
    /// Changes admin password.
    /// </summary>
    /// <param name="request">Password change data (current password, new password, confirm password).</param>
    /// <returns>Success message.</returns>
    [HttpPut("settings/password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            await _adminService.ChangePasswordAsync(userId, request, cancellationToken);
            return Ok(new { message = "Password changed successfully." });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Admin user not found");
            return NotFound(new { message = "Admin user not found." });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to change password: {Message}", ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to change admin password");
            return StatusCode(500, new { message = "Failed to change password." });
        }
    }

    /// <summary>
    /// Updates system default settings (language, currency, timezone).
    /// </summary>
    /// <param name="request">System settings data.</param>
    /// <returns>Success message.</returns>
    [HttpPut("settings/system")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateSystemSettings([FromBody] SystemSettingsDto request, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            await _adminService.UpdateSystemSettingsAsync(request, cancellationToken);
            return Ok(new { message = "System settings updated successfully." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update system settings");
            return StatusCode(500, new { message = "Failed to update system settings." });
        }
    }

    /// <summary>
    /// Updates reservation cancellation and refund rules.
    /// </summary>
    /// <param name="request">Reservation rules data (refund percentages, cancellation policies).</param>
    /// <returns>Success message.</returns>
    [HttpPut("settings/reservation-rules")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateReservationRules([FromBody] ReservationRulesDto request, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            await _adminService.UpdateReservationRulesAsync(request, cancellationToken);
            return Ok(new { message = "Reservation rules updated successfully." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update reservation rules");
            return StatusCode(500, new { message = "Failed to update reservation rules." });
        }
    }
}
