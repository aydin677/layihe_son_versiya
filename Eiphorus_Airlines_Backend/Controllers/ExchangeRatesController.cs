using Eiphorus.Application.DTOs.ExchangeRates;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines.Controllers;

[ApiController]
[Route("api/exchange-rates")]
public class ExchangeRatesController : ControllerBase
{
    private readonly IExchangeRateService _exchangeRateService;

    public ExchangeRatesController(IExchangeRateService exchangeRateService)
    {
        _exchangeRateService = exchangeRateService;
    }

    /// <summary>
    /// Get current exchange rates (USD→AZN, USD→EUR).
    /// Public endpoint - no authentication required.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ExchangeRatesResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetExchangeRates(CancellationToken cancellationToken)
    {
        var rates = await _exchangeRateService.GetExchangeRatesAsync(cancellationToken);
        return Ok(rates);
    }

    /// <summary>
    /// Update exchange rates.
    /// Admin-only endpoint.
    /// </summary>
    [HttpPut]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateExchangeRates(
        [FromBody] UpdateExchangeRatesRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        await _exchangeRateService.UpdateExchangeRatesAsync(request, cancellationToken);
        return Ok(new { message = "Exchange rates updated successfully" });
    }
}
