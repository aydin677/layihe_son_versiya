using Eiphorus.Application.DTOs.Currency;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Provides USD-based exchange rates to the frontend.
///
/// Frontend flow:
///   1. Frontend calls GET /api/currency/rates on page load.
///   2. CurrencyService (singleton) returns cached rates or fetches live rates.
///   3. Frontend converts display prices: USD base × rate = display amount.
///   4. Database always stores prices in USD — never converted values.
///
/// API key / provider secrets live in appsettings.json (ExchangeRates section)
/// and are never exposed to the browser.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class CurrencyController : ControllerBase
{
    private readonly ICurrencyService _currencyService;
    private readonly ILogger<CurrencyController> _logger;

    public CurrencyController(
        ICurrencyService currencyService,
        ILogger<CurrencyController> logger)
    {
        _currencyService = currencyService;
        _logger          = logger;
    }

    /// <summary>
    /// Returns current USD-based exchange rates.
    /// Rates are cached server-side (see ExchangeRates:CacheMinutes in appsettings).
    /// Response includes IsLive flag to indicate whether rates are from a live provider.
    /// </summary>
    [HttpGet("rates")]
    [ProducesResponseType(typeof(CurrencyRatesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetRates(CancellationToken cancellationToken)
    {
        try
        {
            var rates = await _currencyService.GetRatesAsync(cancellationToken);
            return Ok(rates);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve currency rates");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "Currency rates temporarily unavailable." });
        }
    }
}
