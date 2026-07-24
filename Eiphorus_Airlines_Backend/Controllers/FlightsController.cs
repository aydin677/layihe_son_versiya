using Eiphorus.Application.DTOs.Flights;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Uçuş arama ve listeleme işlemleri.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class FlightsController : ControllerBase
{
    private readonly IFlightService _flightService;

    public FlightsController(IFlightService flightService)
    {
        _flightService = flightService;
    }

    /// <summary>
    /// Tüm aktif uçuşları listeler.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<FlightResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var flights = await _flightService.GetAllFlightsAsync(cancellationToken);
        return Ok(flights);
    }

    /// <summary>
    /// ID'ye göre uçuş getirir.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(FlightResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var flight = await _flightService.GetFlightByIdAsync(id, cancellationToken);
        return flight is null ? NotFound() : Ok(flight);
    }

    /// <summary>
    /// Uçuş arama. Frontend booking formundan gelen parametrelerle çalışır.
    /// </summary>
    [HttpPost("search")]
    [ProducesResponseType(typeof(IEnumerable<FlightResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search(
        [FromBody] FlightSearchRequest request,
        CancellationToken cancellationToken)
    {
        var results = await _flightService.SearchFlightsAsync(request, cancellationToken);
        return Ok(results);
    }
}
