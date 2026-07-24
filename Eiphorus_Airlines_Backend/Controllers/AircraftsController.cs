using Eiphorus.Application.DTOs.Aircrafts;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Uçak modeli ve kabin konfigürasyonu.
/// Frontend seat_selection.js koltuk haritası için kullanılır.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AircraftsController : ControllerBase
{
    private readonly IAircraftService _aircraftService;

    public AircraftsController(IAircraftService aircraftService)
    {
        _aircraftService = aircraftService;
    }

    /// <summary>
    /// Tüm uçak modellerini listeler.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<AircraftResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var aircrafts = await _aircraftService.GetAllAircraftsAsync(cancellationToken);
        return Ok(aircrafts);
    }

    /// <summary>
    /// Model adına göre uçak getirir. Örn: GET /api/aircrafts/model/airbus-a320
    /// </summary>
    [HttpGet("model/{model}")]
    [ProducesResponseType(typeof(AircraftResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByModel(string model, CancellationToken cancellationToken)
    {
        var aircraft = await _aircraftService.GetAircraftByModelAsync(model, cancellationToken);
        return aircraft is null ? NotFound() : Ok(aircraft);
    }

    /// <summary>
    /// ID'ye göre uçak getirir.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AircraftResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var aircraft = await _aircraftService.GetAircraftByIdAsync(id, cancellationToken);
        return aircraft is null ? NotFound() : Ok(aircraft);
    }
}
