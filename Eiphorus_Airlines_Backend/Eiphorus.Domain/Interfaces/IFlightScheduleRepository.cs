using Eiphorus.Domain.Entities;

namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// FlightSchedule repository interface for managing flight schedule templates.
/// </summary>
public interface IFlightScheduleRepository : IRepository<FlightSchedule>
{
    /// <summary>
    /// Get all active flight schedules.
    /// </summary>
    Task<IEnumerable<FlightSchedule>> GetActiveSchedulesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get schedules for a specific route.
    /// </summary>
    Task<IEnumerable<FlightSchedule>> GetSchedulesByRouteAsync(
        int departureAirportId,
        int arrivalAirportId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get schedules that should generate flights for a specific date.
    /// </summary>
    Task<IEnumerable<FlightSchedule>> GetSchedulesForDateAsync(
        DateOnly date,
        CancellationToken cancellationToken = default);
}
