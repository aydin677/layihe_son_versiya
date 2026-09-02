using Eiphorus.Application.DTOs.Common;
using Eiphorus.Application.DTOs.Extras;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Bagaj, yemek ve yardım seçenekleri.
/// Frontend extras.js bu endpoint'i kullanacak.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ExtrasController : ControllerBase
{
    private readonly IExtraService _extraService;
    private readonly ILogger<ExtrasController> _logger;

    public ExtrasController(
        IExtraService extraService,
        ILogger<ExtrasController> logger)
    {
        _extraService = extraService;
        _logger = logger;
    }

    /// <summary>
    /// Tüm ek hizmet seçeneklerini listeler.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ExtraOptionResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var extras = await _extraService.GetAllExtrasAsync(cancellationToken);
        return Ok(extras);
    }

    /// <summary>
    /// Kategoriye göre filtrelenmiş seçenekleri getirir.
    /// Örn: GET /api/extras/category/Baggage
    ///      GET /api/extras/category/Meal
    ///      GET /api/extras/category/Assistance
    /// </summary>
    [HttpGet("category/{category}")]
    [ProducesResponseType(typeof(IEnumerable<ExtraOptionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetByCategory(
        string category,
        CancellationToken cancellationToken)
    {
        var extras = await _extraService.GetExtrasByCategoryAsync(category, cancellationToken);
        return Ok(extras);
    }

    /// <summary>
    /// Update extra option price (Admin only).
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<ExtraOptionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<ExtraOptionResponse>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePrice(
        int id,
        [FromBody] UpdateExtraRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var extra = await _extraService.UpdateExtraPriceAsync(id, request.Price, cancellationToken);
            
            if (extra == null)
            {
                return NotFound(ApiResponse<ExtraOptionResponse>.ErrorResponse(
                    "Extra option not found"));
            }

            return Ok(ApiResponse<ExtraOptionResponse>.SuccessResponse(
                extra,
                "Extra price updated"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update extra {Id}", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponse<ExtraOptionResponse>.ErrorResponse(
                    "Something went wrong"));
        }
    }
}
