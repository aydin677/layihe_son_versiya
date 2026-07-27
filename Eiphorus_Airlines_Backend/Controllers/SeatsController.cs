using Eiphorus.Application.DTOs.Seats;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Seat map and real-time seat reservation endpoints.
/// Frontend seat_selection.js consumes these endpoints.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SeatsController : ControllerBase
{
    private readonly ISeatService         _seatService;
    private readonly ISeatRealtimeService _realtimeService;

    public SeatsController(
        ISeatService         seatService,
        ISeatRealtimeService realtimeService)
    {
        _seatService      = seatService;
        _realtimeService  = realtimeService;
    }

    // ── Seat map (live statuses) ──────────────────────────────────────

    /// <summary>
    /// Returns the live seat map for a flight and cabin class.
    /// Status reflects holds (pending), reservations (reserved/occupied), and available seats.
    /// GET /api/seats/flight/{flightId}/map?cabinClass=Economy
    /// </summary>
    [HttpGet("flight/{flightId:int}/map")]
    [ProducesResponseType(typeof(IEnumerable<SeatStatusDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSeatMap(
        int flightId,
        [FromQuery] string cabinClass,
        CancellationToken ct)
    {
        var map = await _realtimeService.GetSeatMapAsync(flightId, cabinClass, ct);
        return Ok(map);
    }

    // ── Legacy endpoints kept for backwards compatibility ─────────────

    /// <summary>
    /// GET /api/seats/flight/{flightId}?cabinClass=Economy
    /// </summary>
    [HttpGet("flight/{flightId:int}")]
    [ProducesResponseType(typeof(IEnumerable<SeatResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSeatsByFlight(
        int flightId,
        [FromQuery] string cabinClass,
        CancellationToken ct)
    {
        var seats = await _seatService.GetSeatsByFlightAsync(flightId, cabinClass, ct);
        return Ok(seats);
    }

    /// <summary>
    /// GET /api/seats/flight/{flightId}/availability
    /// </summary>
    [HttpGet("flight/{flightId:int}/availability")]
    [ProducesResponseType(typeof(IEnumerable<SeatAvailabilityResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSeatAvailability(
        int flightId,
        [FromQuery] string? cabinClass = null,
        CancellationToken ct = default)
    {
        var availability = await _seatService
            .GetSeatAvailabilityAsync(flightId, cabinClass, ct);
        return Ok(availability);
    }

    /// <summary>
    /// GET /api/seats/{seatId}/available?flightId=1
    /// </summary>
    [HttpGet("{seatId:int}/available")]
    public async Task<IActionResult> CheckSeatAvailable(
        int seatId,
        [FromQuery] int flightId,
        CancellationToken ct)
    {
        var ok = await _seatService.IsSeatAvailableAsync(seatId, flightId, ct);
        return Ok(new { seatId, flightId, available = ok });
    }

    // ── Real-time hold / release ──────────────────────────────────────

    /// <summary>
    /// Temporarily lock a seat for the authenticated user.
    /// POST /api/seats/flight/{flightId}/hold
    /// Body: { "seatCode": "28D" }
    /// </summary>
    [HttpPost("flight/{flightId:int}/hold")]
    [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> HoldSeat(
        int flightId,
        [FromBody] HoldSeatRequest request,
        CancellationToken ct)
    {
        var userId       = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var connectionId = request.ConnectionId ?? "";

        var result = await _realtimeService.HoldSeatAsync(
            flightId, request.SeatCode, userId, connectionId, ct);

        if (!result.Success)
            return Conflict(new { error = result.Message });

        return Ok(new { seatCode = result.SeatCode, held = true });
    }

    /// <summary>
    /// Release a temporary hold.
    /// DELETE /api/seats/flight/{flightId}/hold/{seatCode}
    /// </summary>
    [HttpDelete("flight/{flightId:int}/hold/{seatCode}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReleaseHold(
        int flightId,
        string seatCode,
        CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        await _realtimeService.ReleaseHoldAsync(flightId, seatCode, userId, ct);
        return NoContent();
    }

    // ── Reserve (post-payment) ────────────────────────────────────────

    /// <summary>
    /// POST /api/seats/reserve  — legacy endpoint kept for compatibility.
    /// </summary>
    [HttpPost("reserve")]
    [ProducesResponseType(typeof(SeatReservationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ReserveSeat(
        [FromBody] ReserveSeatRequest request,
        CancellationToken ct)
    {
        try
        {
            var reservation = await _seatService.ReserveSeatAsync(
                request.FlightId,
                request.BookingId,
                request.SeatId,
                request.PassengerName,
                ct);
            return Ok(reservation);
        }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        catch (KeyNotFoundException ex)      { return NotFound(new { error = ex.Message }); }
    }
}

// ── Request DTOs ──────────────────────────────────────────────────────────────

public class HoldSeatRequest
{
    public string  SeatCode     { get; set; } = string.Empty;
    /// <summary>Optional SignalR connection ID for automatic hold release on disconnect.</summary>
    public string? ConnectionId { get; set; }
}

public class ReserveSeatRequest
{
    public int     FlightId      { get; set; }
    public int     BookingId     { get; set; }
    public int     SeatId        { get; set; }
    public string? PassengerName { get; set; }
}
