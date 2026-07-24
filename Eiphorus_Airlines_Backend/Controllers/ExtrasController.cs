using Eiphorus.Application.DTOs.Extras;
using Eiphorus.Application.Interfaces;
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

    public ExtrasController(IExtraService extraService)
    {
        _extraService = extraService;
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
}
