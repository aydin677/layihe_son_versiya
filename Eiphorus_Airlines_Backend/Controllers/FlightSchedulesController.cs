using Eiphorus.Application.DTOs.Flights;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Flight schedule management (admin functionality).
/// Schedules are templates used to generate actual bookable flights.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class FlightSchedulesController : ControllerBase
{
    private readonly IFlightScheduleService _scheduleService;
    private readonly IFlightGenerationService _generationService;

    public FlightSchedulesController(
        IFlightScheduleService scheduleService,
        IFlightGenerationService generationService)
    {
        _scheduleService = scheduleService;
        _generationService = generationService;
    }

    /// <summary>
    /// Get all flight schedules.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<FlightScheduleResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var schedules = await _scheduleService.GetAllSchedulesAsync(cancellationToken);
        return Ok(schedules);
    }

    /// <summary>
    /// Get a specific flight schedule by ID.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(FlightScheduleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var schedule = await _scheduleService.GetScheduleByIdAsync(id, cancellationToken);
        return schedule is null ? NotFound() : Ok(schedule);
    }

    /// <summary>
    /// Get schedules for a specific route.
    /// </summary>
    [HttpGet("route")]
    [ProducesResponseType(typeof(IEnumerable<FlightScheduleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetByRoute(
        [FromQuery] string from,
        [FromQuery] string to,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
            return BadRequest(new { error = "From and To airport codes are required" });

        var schedules = await _scheduleService.GetSchedulesByRouteAsync(from, to, cancellationToken);
        return Ok(schedules);
    }

    /// <summary>
    /// Generate flights from all active schedules for a date range.
    /// This is an admin operation typically run daily/weekly.
    /// </summary>
    [HttpPost("generate")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GenerateFlights(
        [FromBody] GenerateFlightsRequest request,
        CancellationToken cancellationToken)
    {
        if (request.StartDate > request.EndDate)
            return BadRequest(new { error = "Start date must be before end date" });

        int generated = await _generationService.GenerateFlightsFromSchedulesAsync(
            request.StartDate,
            request.EndDate,
            cancellationToken);

        return Ok(new 
        { 
            message = $"Generated {generated} flights",
            flightsGenerated = generated,
            startDate = request.StartDate.ToString("yyyy-MM-dd"),
            endDate = request.EndDate.ToString("yyyy-MM-dd")
        });
    }

    /// <summary>
    /// Generate flights from a specific schedule.
    /// </summary>
    [HttpPost("{id:int}/generate")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GenerateFlightsFromSchedule(
        int id,
        [FromBody] GenerateFlightsRequest request,
        CancellationToken cancellationToken)
    {
        if (request.StartDate > request.EndDate)
            return BadRequest(new { error = "Start date must be before end date" });

        var schedule = await _scheduleService.GetScheduleByIdAsync(id, cancellationToken);
        if (schedule == null)
            return NotFound(new { error = "Schedule not found" });

        int generated = await _generationService.GenerateFlightsFromScheduleAsync(
            id,
            request.StartDate,
            request.EndDate,
            cancellationToken);

        return Ok(new 
        { 
            message = $"Generated {generated} flights from schedule {id}",
            flightsGenerated = generated,
            scheduleId = id,
            startDate = request.StartDate.ToString("yyyy-MM-dd"),
            endDate = request.EndDate.ToString("yyyy-MM-dd")
        });
    }

    /// <summary>
    /// Archive completed flights (flights in the past).
    /// </summary>
    [HttpPost("archive-completed")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> ArchiveCompleted(CancellationToken cancellationToken)
    {
        int archived = await _generationService.ArchiveCompletedFlightsAsync(cancellationToken);
        
        return Ok(new 
        { 
            message = $"Archived {archived} completed flights",
            flightsArchived = archived
        });
    }

    /// <summary>
    /// Update flight statuses based on current time (Boarding, Departed, Completed).
    /// </summary>
    [HttpPost("update-statuses")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateStatuses(CancellationToken cancellationToken)
    {
        int updated = await _generationService.UpdateFlightStatusesAsync(cancellationToken);
        
        return Ok(new 
        { 
            message = $"Updated {updated} flight statuses",
            flightsUpdated = updated
        });
    }
}

/// <summary>
/// Request DTO for generating flights.
/// </summary>
public class GenerateFlightsRequest
{
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
}
