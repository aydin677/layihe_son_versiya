using Eiphorus.Application.DTOs.Bookings;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Rezervasyon oluşturma ve sorgulama.
/// Checkout aşamasında frontend bu controller'ı kullanacak.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    /// <summary>
    /// Yeni rezervasyon oluşturur. Kullanıcı kimliği token'dan alınır.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create(
        [FromBody] CreateBookingRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var booking = await _bookingService.CreateBookingAsync(userId, request, cancellationToken);
        return CreatedAtAction(nameof(GetByReference), new { reference = booking.BookingReference }, booking);
    }

    /// <summary>
    /// Rezervasyon referans numarasına göre getirir. Örn: GET /api/bookings/BK-20240001
    /// </summary>
    [HttpGet("{reference}")]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByReference(string reference, CancellationToken cancellationToken)
    {
        var booking = await _bookingService.GetBookingByReferenceAsync(reference, cancellationToken);
        return booking is null ? NotFound() : Ok(booking);
    }

    /// <summary>
    /// Giriş yapmış kullanıcının tüm rezervasyonlarını listeler.
    /// </summary>
    [HttpGet("my")]
    [ProducesResponseType(typeof(IEnumerable<BookingResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMyBookings(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var bookings = await _bookingService.GetUserBookingsAsync(userId, cancellationToken);
        return Ok(bookings);
    }

    /// <summary>
    /// Rezervasyonu iptal eder.
    /// DELETE /api/bookings/{reference}
    /// </summary>
    [HttpDelete("{reference}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Cancel(string reference, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        try
        {
            await _bookingService.CancelBookingAsync(reference, userId, cancellationToken);
            return Ok(new { message = $"Booking {reference} has been cancelled." });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = $"Booking {reference} not found." });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            // Already cancelled → treat as success (idempotent)
            if (ex.Message.Contains("already cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return Ok(new { message = $"Booking {reference} is already cancelled." });
            }
            // Other validation errors (e.g., checked in, too late) → 400
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Hides a cancelled or completed-flight booking from the user's My Account view.
    /// The booking remains in database and visible to admins.
    /// Only the owner may hide their booking.
    /// DELETE /api/bookings/{reference}/delete
    /// </summary>
    [HttpDelete("{reference}/delete")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Delete(string reference, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        try
        {
            await _bookingService.HideBookingAsync(reference, userId, cancellationToken);
            return Ok(new { message = $"Booking {reference} has been removed from your view." });
        }
        catch (KeyNotFoundException)
        {
            // Already deleted → treat as success (idempotent)
            return Ok(new { message = $"Booking {reference} has already been deleted." });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            // Not cancelled yet → 400
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Performs online check-in for a confirmed booking.
    /// Sets booking status to CheckedIn and marks all seat reservations as checked in.
    /// Only the booking owner may check in. Only Confirmed bookings may be checked in.
    /// POST /api/bookings/{reference}/checkin
    /// </summary>
    [HttpPost("{reference}/checkin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CheckIn(string reference, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        await _bookingService.CheckInBookingAsync(reference, userId, cancellationToken);
        return Ok(new { message = $"Booking {reference} has been checked in successfully." });
    }

    /// <summary>
    /// Returns cancellation eligibility and refund amount for a booking.
    /// Uses time remaining until departure to determine the applicable refund tier.
    /// GET /api/bookings/{reference}/cancellation-eligibility
    /// </summary>
    [HttpGet("{reference}/cancellation-eligibility")]
    [ProducesResponseType(typeof(CancellationEligibilityResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCancellationEligibility(
        string reference, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var result = await _bookingService.GetCancellationEligibilityAsync(
            reference, userId, cancellationToken);
        return Ok(result);
    }
}
