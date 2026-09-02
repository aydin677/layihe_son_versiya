using Eiphorus.Application.DTOs.Aircrafts;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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

    /// <summary>
    /// Yeni bir uçak modeli oluşturur (Admin only).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(AircraftResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] CreateAircraftRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Model))
            return BadRequest(new { error = "Aircraft model is required." });

        if (request.Cabins == null || !request.Cabins.Any())
            return BadRequest(new { error = "At least one cabin configuration is required." });

        try
        {
            var aircraft = await _aircraftService.CreateAircraftAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = aircraft.Id }, aircraft);
        }
        catch (DbUpdateException dbEx)
        {
            // Extract detailed error information
            var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
            return BadRequest(new 
            { 
                error = "Database error while creating aircraft.",
                details = innerMessage,
                hint = "Check if aircraft model already exists or if there are constraint violations."
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new 
            { 
                error = "An error occurred while creating aircraft.",
                details = ex.Message,
                innerError = ex.InnerException?.Message
            });
        }
    }

    /// <summary>
    /// Mevcut uçak modelini günceller (Admin only).
    /// Seat layout yalnızca rezervasyon varsa değiştirilemez.
    /// Uçuşa atanmış ama rezervasyonu olmayan uçaklar güncellenebilir.
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(AircraftResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateAircraftRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Model))
            return BadRequest(new { error = "Aircraft model is required." });

        if (request.Cabins == null || !request.Cabins.Any())
            return BadRequest(new { error = "At least one cabin configuration is required." });

        try
        {
            var aircraft = await _aircraftService.UpdateAircraftAsync(id, request, cancellationToken);
            return Ok(aircraft);
        }
        catch (InvalidOperationException ex)
        {
            // Check if this is a planned/in-progress flight restriction
            if (ex.Message.Contains("planned or in-progress flight cannot be edited or deleted"))
            {
                return Conflict(new { error = ex.Message });
            }
            // Check if this is an active flight block
            if (ex.Message.Contains("active flight"))
            {
                return Conflict(new { error = ex.Message });
            }
            return BadRequest(new { error = ex.Message });
        }
        catch (DbUpdateException dbEx)
        {
            var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
            return BadRequest(new 
            { 
                error = "Database error while updating aircraft.",
                details = innerMessage
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new 
            { 
                error = "An error occurred while updating aircraft.",
                details = ex.Message,
                innerError = ex.InnerException?.Message
            });
        }
    }

    /// <summary>
    /// Uçağın kullanım durumunu kontrol eder (Admin only).
    /// Rezervasyon sayısını ve seat layout'un değiştirilip değiştirilemeyeceğini döner.
    /// Sadece rezervasyon varsa seat layout değiştirilemez, sadece uçuşa atanmış olması yetmez.
    /// </summary>
    [HttpGet("{id:int}/usage")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(AircraftUsageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CheckUsage(int id, CancellationToken cancellationToken)
    {
        try
        {
            var usage = await _aircraftService.CheckAircraftUsageAsync(id, cancellationToken);
            return Ok(usage);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Uçak modelini siler (Admin only).
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await _aircraftService.DeleteAircraftAsync(id, cancellationToken);
            return deleted ? NoContent() : NotFound();
        }
        catch (InvalidOperationException ex)
        {
            // Check if this is a planned/in-progress flight restriction
            if (ex.Message.Contains("planned or in-progress flight cannot be edited or deleted"))
            {
                return Conflict(new { error = ex.Message });
            }
            return BadRequest(new { error = ex.Message });
        }
    }
}
