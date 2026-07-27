using Eiphorus.Application.DTOs.Flights;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Uçuş arama ve listeleme servis contract'ı.
/// </summary>
public interface IFlightService
{
    /// <summary>
    /// Search for available flights matching the search criteria.
    /// Only returns flights with status Scheduled or Delayed.
    /// Excludes completed, cancelled, or past flights.
    /// </summary>
    Task<IEnumerable<FlightResponse>> SearchFlightsAsync(
        FlightSearchRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get a specific flight by ID with all details.
    /// </summary>
    Task<FlightResponse?> GetFlightByIdAsync(
        int id, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all active flights (admin only).
    /// </summary>
    Task<IEnumerable<FlightResponse>> GetAllFlightsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get available flights for a specific date and route.
    /// </summary>
    Task<IEnumerable<FlightResponse>> GetFlightsByDateAndRouteAsync(
        string departureCode,
        string arrivalCode,
        DateOnly flightDate,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if a flight has available seats.
    /// </summary>
    Task<bool> HasAvailableSeatsAsync(
        int flightId,
        int requiredSeats = 1,
        CancellationToken cancellationToken = default);
}
