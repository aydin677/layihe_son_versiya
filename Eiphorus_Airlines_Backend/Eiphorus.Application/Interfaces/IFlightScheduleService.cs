using Eiphorus.Application.DTOs.Flights;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Service contract for managing flight schedules (templates).
/// Flight schedules are used to automatically generate bookable flights.
/// </summary>
public interface IFlightScheduleService
{
    /// <summary>
    /// Get all active flight schedules.
    /// </summary>
    Task<IEnumerable<FlightScheduleResponse>> GetAllSchedulesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get a specific flight schedule by ID.
    /// </summary>
    Task<FlightScheduleResponse?> GetScheduleByIdAsync(
        int id, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all schedules for a specific route.
    /// </summary>
    Task<IEnumerable<FlightScheduleResponse>> GetSchedulesByRouteAsync(
        string departureCode, 
        string arrivalCode,
        CancellationToken cancellationToken = default);
}
