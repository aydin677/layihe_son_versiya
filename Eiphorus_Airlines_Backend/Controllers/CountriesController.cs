using Eiphorus.Application.DTOs.Countries;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Ülke listesi. Register formundaki vatandaşlık ve telefon kodu dropdown'ları için kullanılır.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class CountriesController : ControllerBase
{
    private readonly ICountryService _countryService;

    public CountriesController(ICountryService countryService)
    {
        _countryService = countryService;
    }

    /// <summary>
    /// Tüm ülkeleri (kod + telefon kodu) listeler.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<CountryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var countries = await _countryService.GetAllCountriesAsync(cancellationToken);
        return Ok(countries);
    }

    /// <summary>
    /// ISO koda göre ülke getirir. Örn: GET /api/countries/AZ
    /// </summary>
    [HttpGet("{code}")]
    [ProducesResponseType(typeof(CountryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCode(string code, CancellationToken cancellationToken)
    {
        var country = await _countryService.GetCountryByCodeAsync(code, cancellationToken);
        return country is null ? NotFound() : Ok(country);
    }
}
