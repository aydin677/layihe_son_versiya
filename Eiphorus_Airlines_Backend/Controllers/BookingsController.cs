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

        await _bookingService.CancelBookingAsync(reference, userId, cancellationToken);
        return Ok(new { message = $"Booking {reference} has been cancelled." });
    }
}
