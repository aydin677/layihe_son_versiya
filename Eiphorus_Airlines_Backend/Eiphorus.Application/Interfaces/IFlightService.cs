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

    /// <summary>
    /// Create a new flight (admin only).
    /// </summary>
    Task<FlightResponse> CreateFlightAsync(
        CreateFlightRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Update an existing flight (admin only).
    /// IMPORTANT: This NEVER modifies existing bookings.
    /// Historical bookings remain immutable with their original prices and details.
    /// Only future customers who haven't booked yet will see the updated information.
    /// </summary>
    Task<FlightResponse> UpdateFlightAsync(
        int flightId,
        UpdateFlightRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete a flight by ID (admin only).
    /// Only Scheduled flights can be deleted.
    /// Completed flights cannot be deleted (historical record).
    /// If the flight has bookings, appropriate refunds will be processed.
    /// </summary>
    Task DeleteFlightAsync(
        int flightId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Permanently delete a cancelled flight and all related data (hard delete).
    /// Only cancelled flights can be permanently deleted.
    /// Deletes: Flight record, Bookings, SeatReservations, PaymentTransactions.
    /// </summary>
    Task HardDeleteFlightAsync(
        int flightId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validate aircraft availability for a given time period (admin only).
    /// Checks if the aircraft is available based on:
    /// - Real UTC time intervals
    /// - Aircraft location continuity
    /// - Minimum 1-hour turnaround
    /// Returns error message if conflict exists, null if available.
    /// </summary>
    Task<string?> ValidateAircraftAvailabilityForRequestAsync(
        int aircraftId,
        DateOnly flightDate,
        TimeOnly departureTime,
        int departureAirportId,
        int arrivalAirportId,
        int durationMinutes,
        bool isRoundTrip,
        DateOnly? returnFlightDate,
        TimeOnly? returnDepartureTime,
        int? returnDepartureAirportId,
        int? returnArrivalAirportId,
        int? returnDurationMinutes,
        int? excludeFlightId = null,
        CancellationToken cancellationToken = default);
}
