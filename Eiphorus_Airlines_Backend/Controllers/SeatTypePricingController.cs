using Eiphorus.Application.DTOs.Common;
using Eiphorus.Application.DTOs.SeatTypePricing;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Manage seat type pricing configuration (Window, Middle, Aisle).
/// GET endpoints are public for customer seat selection.
/// PUT endpoint requires Admin role.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SeatTypePricingController : ControllerBase
{
    private readonly ISeatTypePricingRepository _repository;
    private readonly ILogger<SeatTypePricingController> _logger;

    public SeatTypePricingController(
        ISeatTypePricingRepository repository,
        ILogger<SeatTypePricingController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// Get all seat type pricing configuration.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<SeatTypePricingResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        try
        {
            var pricings = await _repository.GetAllAsync(cancellationToken);
            var response = pricings.Select(p => new SeatTypePricingResponse
            {
                Id = p.Id,
                SeatType = p.SeatType.ToString(),
                Price = p.Price,
                Currency = p.Currency,
                UpdatedAt = p.UpdatedAt
            });

            return Ok(ApiResponse<IEnumerable<SeatTypePricingResponse>>.SuccessResponse(
                response,
                "Seat type pricing retrieved"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve seat type pricing");
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponse<IEnumerable<SeatTypePricingResponse>>.ErrorResponse(
                    "Something went wrong"));
        }
    }

    /// <summary>
    /// Update seat type pricing.
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<SeatTypePricingResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<SeatTypePricingResponse>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<SeatTypePricingResponse>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateSeatTypePricingRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var pricing = await _repository.GetByIdAsync(id, cancellationToken);
            if (pricing == null)
            {
                return NotFound(ApiResponse<SeatTypePricingResponse>.ErrorResponse(
                    "Seat type pricing not found"));
            }

            // Validate price
            if (request.Price < 0)
            {
                return BadRequest(ApiResponse<SeatTypePricingResponse>.ErrorResponse(
                    "Price cannot be negative"));
            }

            // Update
            pricing.Price = request.Price;
            pricing.UpdatedAt = DateTime.UtcNow;

            await _repository.UpdateAsync(pricing, cancellationToken);

            var response = new SeatTypePricingResponse
            {
                Id = pricing.Id,
                SeatType = pricing.SeatType.ToString(),
                Price = pricing.Price,
                Currency = pricing.Currency,
                UpdatedAt = pricing.UpdatedAt
            };

            return Ok(ApiResponse<SeatTypePricingResponse>.SuccessResponse(
                response,
                "Seat type pricing updated"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update seat type pricing {Id}", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponse<SeatTypePricingResponse>.ErrorResponse(
                    "Something went wrong"));
        }
    }
}
