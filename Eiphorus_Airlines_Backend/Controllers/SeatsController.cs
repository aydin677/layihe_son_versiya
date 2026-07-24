using Eiphorus.Application.DTOs.Seats;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Koltuk haritası ve durum sorguları.
/// Frontend seat_selection.js bu endpoint'i kullanacak.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SeatsController : ControllerBase
{
    private readonly ISeatService _seatService;

    public SeatsController(ISeatService seatService)
    {
        _seatService = seatService;
    }

    /// <summary>
    /// Belirtilen uçuş ve kabin sınıfına ait tüm koltukları döndürür.
    /// Örn: GET /api/seats/flight/1?cabinClass=Economy
    /// </summary>
    [HttpGet("flight/{flightId:int}")]
    [ProducesResponseType(typeof(IEnumerable<SeatResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetSeatsByFlight(
        int flightId,
        [FromQuery] string cabinClass,
        CancellationToken cancellationToken)
    {
        var seats = await _seatService.GetSeatsByFlightAsync(
            flightId, cabinClass, cancellationToken);
        return Ok(seats);
    }
}
