using Eiphorus.Application.DTOs.Common;
using Eiphorus.Application.DTOs.Flights;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Uçuş arama ve listeleme işlemleri.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class FlightsController : ControllerBase
{
    private readonly IFlightService _flightService;
    private readonly ILogger<FlightsController> _logger;

    public FlightsController(
        IFlightService flightService,
        ILogger<FlightsController> logger)
    {
        _flightService = flightService;
        _logger = logger;
    }

    /// <summary>
    /// Tüm aktif uçuşları listeler.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<FlightResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<FlightResponse>>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        try
        {
            var flights = await _flightService.GetAllFlightsAsync(cancellationToken);
            var flightsList = flights.ToList();

            if (flightsList.Any())
            {
                return Ok(ApiResponse<IEnumerable<FlightResponse>>.SuccessResponse(
                    flightsList,
                    $"{flightsList.Count} flights retrieved"));
            }

            return Ok(ApiResponse<IEnumerable<FlightResponse>>.SuccessResponse(
                Enumerable.Empty<FlightResponse>(),
                "No flights available"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve flights");
            
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                ApiResponse<IEnumerable<FlightResponse>>.ErrorResponse(
                    "Something went wrong. Please try again later."));
        }
    }

    /// <summary>
    /// ID'ye göre uçuş getirir.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<FlightResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<FlightResponse>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<FlightResponse>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        try
        {
            var flight = await _flightService.GetFlightByIdAsync(id, cancellationToken);
            
            if (flight is null)
            {
                return NotFound(ApiResponse<FlightResponse>.ErrorResponse(
                    $"Flight with ID {id} not found"));
            }

            return Ok(ApiResponse<FlightResponse>.SuccessResponse(
                flight,
                "Flight retrieved"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve flight {FlightId}", id);
            
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                ApiResponse<FlightResponse>.ErrorResponse(
                    "Something went wrong. Please try again later."));
        }
    }

    /// <summary>
    /// Uçuş arama. Frontend booking formundan gelen parametrelerle çalışır.
    /// Only returns flights with status Scheduled or Delayed.
    /// Filters out completed, cancelled, and past flights.
    /// 
    /// Returns standardized response:
    /// - Success with data: When flights are found
    /// - Success with empty data: When no flights match (not an error)
    /// - Error response: When request is invalid or system error occurs
    /// </summary>
    [HttpPost("search")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<FlightResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<FlightResponse>>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<FlightResponse>>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Search(
        [FromBody] FlightSearchRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            // Validate request
            if (string.IsNullOrWhiteSpace(request.FromCode) || 
                string.IsNullOrWhiteSpace(request.ToCode))
            {
                return BadRequest(ApiResponse<IEnumerable<FlightResponse>>.ErrorResponse(
                    "Departure and arrival airport codes are required"));
            }

            if (request.Passengers < 1 || request.Passengers > 9)
            {
                return BadRequest(ApiResponse<IEnumerable<FlightResponse>>.ErrorResponse(
                    "Number of passengers must be between 1 and 9"));
            }

            if (request.DepartureDate < DateOnly.FromDateTime(DateTime.UtcNow))
            {
                return BadRequest(ApiResponse<IEnumerable<FlightResponse>>.ErrorResponse(
                    "Departure date cannot be in the past"));
            }

            // Search for flights
            var results = await _flightService.SearchFlightsAsync(request, cancellationToken);
            var flightsList = results.ToList();

            // Scenario 1: Flights found
            if (flightsList.Any())
            {
                _logger.LogInformation(
                    "Flight search successful: {Count} flights found for {From} -> {To} on {Date}",
                    flightsList.Count, request.FromCode, request.ToCode, request.DepartureDate);

                return Ok(ApiResponse<IEnumerable<FlightResponse>>.SuccessResponse(
                    flightsList,
                    "Flights found"));
            }

            // Scenario 2: No flights found (this is still a successful search)
            _logger.LogInformation(
                "Flight search completed: No flights found for {From} -> {To} on {Date}, Class: {Class}, Passengers: {Passengers}",
                request.FromCode, request.ToCode, request.DepartureDate, request.TravelClass, request.Passengers);

            return Ok(ApiResponse<IEnumerable<FlightResponse>>.SuccessResponse(
                Enumerable.Empty<FlightResponse>(),
                "No flights found"));
        }
        catch (ArgumentException ex)
        {
            // Business logic validation error (e.g., invalid cabin class)
            _logger.LogWarning(ex, "Flight search validation error: {Message}", ex.Message);
            
            return BadRequest(ApiResponse<IEnumerable<FlightResponse>>.ErrorResponse(
                ex.Message));
        }
        catch (Exception ex)
        {
            // Scenario 3: System/API error
            _logger.LogError(ex, "Flight search failed: Unexpected error occurred");
            
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                ApiResponse<IEnumerable<FlightResponse>>.ErrorResponse(
                    "Something went wrong. Please try again later."));
        }
    }

    /// <summary>
    /// Get flights by date and route.
    /// </summary>
    [HttpGet("route")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<FlightResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<FlightResponse>>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<FlightResponse>>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetByDateAndRoute(
        [FromQuery] string from,
        [FromQuery] string to,
        [FromQuery] string date,
        CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
            {
                return BadRequest(ApiResponse<IEnumerable<FlightResponse>>.ErrorResponse(
                    "From and To airport codes are required"));
            }

            if (!DateOnly.TryParse(date, out var flightDate))
            {
                return BadRequest(ApiResponse<IEnumerable<FlightResponse>>.ErrorResponse(
                    "Invalid date format. Use YYYY-MM-DD"));
            }

            var flights = await _flightService.GetFlightsByDateAndRouteAsync(
                from,
                to,
                flightDate,
                cancellationToken);

            var flightsList = flights.ToList();

            if (flightsList.Any())
            {
                return Ok(ApiResponse<IEnumerable<FlightResponse>>.SuccessResponse(
                    flightsList,
                    $"{flightsList.Count} flights found"));
            }

            return Ok(ApiResponse<IEnumerable<FlightResponse>>.SuccessResponse(
                Enumerable.Empty<FlightResponse>(),
                "No flights found for this route and date"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve flights for route {From} -> {To} on {Date}", from, to, date);
            
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                ApiResponse<IEnumerable<FlightResponse>>.ErrorResponse(
                    "Something went wrong. Please try again later."));
        }
    }

    /// <summary>
    /// Check if a flight has available seats.
    /// </summary>
    [HttpGet("{id:int}/availability")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CheckAvailability(
        int id,
        CancellationToken cancellationToken,
        [FromQuery] int seats = 1)
    {
        try
        {
            if (seats < 1 || seats > 9)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(
                    "Number of seats must be between 1 and 9"));
            }

            var hasSeats = await _flightService.HasAvailableSeatsAsync(id, seats, cancellationToken);
            
            if (!hasSeats)
            {
                var flight = await _flightService.GetFlightByIdAsync(id, cancellationToken);
                
                if (flight == null)
                {
                    return NotFound(ApiResponse<object>.ErrorResponse(
                        $"Flight with ID {id} not found"));
                }
                    
                return Ok(ApiResponse<object>.SuccessResponse(
                    new 
                    { 
                        available = false,
                        message = $"Only {flight.AvailableSeats} seats available",
                        availableSeats = flight.AvailableSeats
                    },
                    "Insufficient seats"));
            }

            return Ok(ApiResponse<object>.SuccessResponse(
                new { available = true },
                "Seats available"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check availability for flight {FlightId}", id);
            
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                ApiResponse<object>.ErrorResponse(
                    "Something went wrong. Please try again later."));
        }
    }

    /// <summary>
    /// Create a new flight (admin only).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<FlightResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<FlightResponse>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<FlightResponse>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<FlightResponse>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(
        [FromBody] CreateFlightRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var flight = await _flightService.CreateFlightAsync(request, cancellationToken);
            
            return CreatedAtAction(
                nameof(GetById),
                new { id = flight.Id },
                ApiResponse<FlightResponse>.SuccessResponse(
                    flight,
                    "Flight created successfully"));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid flight creation request: {Message}", ex.Message);
            
            return BadRequest(ApiResponse<FlightResponse>.ErrorResponse(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create flight");
            
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                ApiResponse<FlightResponse>.ErrorResponse(
                    "Something went wrong. Please try again later."));
        }
    }

    /// <summary>
    /// Update an existing flight (admin only).
    /// IMPORTANT: This NEVER modifies existing bookings.
    /// Historical bookings remain immutable with their original prices and details.
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<FlightResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<FlightResponse>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<FlightResponse>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<FlightResponse>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<FlightResponse>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateFlightRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var flight = await _flightService.UpdateFlightAsync(id, request, cancellationToken);
            
            return Ok(ApiResponse<FlightResponse>.SuccessResponse(
                flight,
                "Flight updated successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Flight not found: {FlightId}", id);
            
            return NotFound(ApiResponse<FlightResponse>.ErrorResponse(ex.Message));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid flight update request: {Message}", ex.Message);
            
            return BadRequest(ApiResponse<FlightResponse>.ErrorResponse(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update flight {FlightId}", id);
            
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                ApiResponse<FlightResponse>.ErrorResponse(
                    "Something went wrong. Please try again later."));
        }
    }
}
