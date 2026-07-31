using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// Flight'a özgü sorgular için genişletilmiş repository interface'i.
/// </summary>
public interface IFlightRepository : IRepository<Flight>
{
    /// <summary>
    /// Kalkış kodu, varış kodu, tarih, kabin sınıfı ve sefer türüne göre uygun uçuşları döndürür.
    /// Only returns flights with status Scheduled or Delayed.
    /// TripType filter ensures one-way searches never return round-trip products and vice versa.
    /// </summary>
    Task<IEnumerable<Flight>> SearchFlightsAsync(
        string fromCode,
        string toCode,
        DateOnly departureDate,
        CabinClass cabinClass,
        TripType tripType,
        CancellationToken cancellationToken = default);

    Task<Flight?> GetByFlightNumberAsync(
        string flightNumber, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get flights for a specific date and route.
    /// </summary>
    Task<IEnumerable<Flight>> GetFlightsByDateAndRouteAsync(
        int departureAirportId,
        int arrivalAirportId,
        DateOnly flightDate,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if a flight already exists for a schedule on a specific date.
    /// </summary>
    Task<bool> FlightExistsForScheduleAndDateAsync(
        int scheduleId,
        DateOnly flightDate,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get flights that should be marked as completed (past departure time).
    /// </summary>
    Task<IEnumerable<Flight>> GetFlightsToCompleteAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get flights by status.
    /// </summary>
    Task<IEnumerable<Flight>> GetFlightsByStatusAsync(
        FlightStatus status,
        CancellationToken cancellationToken = default);
}
