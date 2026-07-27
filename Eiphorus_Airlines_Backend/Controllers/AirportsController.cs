using Eiphorus.Application.DTOs.Airports;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Havalimanı listeleme. Frontend uçuş arama dropdown'ları için kullanılır.
/// Supports multilingual responses via ?lang=az|en|ru query parameter.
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
    /// Supports language selection: ?lang=az|en|ru (default: en)
    /// </summary>
    /// <param name="lang">Language code: az (Azerbaijani), en (English), ru (Russian)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<AirportResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string lang = "en",
        CancellationToken cancellationToken = default)
    {
        var airports = await _airportService.GetAllAirportsAsync(lang, cancellationToken);
        return Ok(airports);
    }

    /// <summary>
    /// IATA koduna göre havalimanı getirir. Örn: GET /api/airports/GYD?lang=az
    /// </summary>
    /// <param name="code">IATA airport code (e.g., GYD, IST)</param>
    /// <param name="lang">Language code: az (Azerbaijani), en (English), ru (Russian)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    [HttpGet("{code}")]
    [ProducesResponseType(typeof(AirportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCode(
        string code,
        [FromQuery] string lang = "en",
        CancellationToken cancellationToken = default)
    {
        var airport = await _airportService.GetAirportByCodeAsync(code, lang, cancellationToken);
        return airport is null ? NotFound() : Ok(airport);
    }
}
