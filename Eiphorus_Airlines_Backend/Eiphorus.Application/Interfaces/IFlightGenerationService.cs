namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Service contract for automatic flight generation from schedules.
/// This service generates bookable flight instances based on FlightSchedule templates.
/// </summary>
public interface IFlightGenerationService
{
    /// <summary>
    /// Generate flights from all active schedules for a specified date range.
    /// </summary>
    /// <param name="startDate">Start date for flight generation</param>
    /// <param name="endDate">End date for flight generation</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of flights generated</returns>
    Task<int> GenerateFlightsFromSchedulesAsync(
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generate flights from a specific schedule for a date range.
    /// </summary>
    /// <param name="scheduleId">Flight schedule ID</param>
    /// <param name="startDate">Start date for flight generation</param>
    /// <param name="endDate">End date for flight generation</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of flights generated</returns>
    Task<int> GenerateFlightsFromScheduleAsync(
        int scheduleId,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Archive completed flights (status = Completed and flight date passed).
    /// Completed flights are not deleted but hidden from search results.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of flights archived</returns>
    Task<int> ArchiveCompletedFlightsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Update flight statuses based on current date/time.
    /// Automatically marks flights as Departed or Completed based on schedule.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of flights updated</returns>
    Task<int> UpdateFlightStatusesAsync(
        CancellationToken cancellationToken = default);
}
