using Eiphorus.Application.DTOs.Airports;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Havalimanı listeleme. Frontend uçuş arama dropdown'ları için kullanılır.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AirportsController : ControllerBase
{
    private readonly IAirportService _airportService;

    public AirportsController(IAirportService airportService)
    {
        _airportService = airportService;
    }

    /// <summary>
    /// Tüm havalimanlarını listeler.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<AirportResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var airports = await _airportService.GetAllAirportsAsync(cancellationToken);
        return Ok(airports);
    }

    /// <summary>
    /// IATA koduna göre havalimanı getirir. Örn: GET /api/airports/GYD
    /// </summary>
    [HttpGet("{code}")]
    [ProducesResponseType(typeof(AirportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCode(string code, CancellationToken cancellationToken)
    {
        var airport = await _airportService.GetAirportByCodeAsync(code, cancellationToken);
        return airport is null ? NotFound() : Ok(airport);
    }
}
