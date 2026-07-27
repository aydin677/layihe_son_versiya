using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// Koltuk durumu sorguları için genişletilmiş repository interface'i.
/// </summary>
public interface ISeatRepository : IRepository<Seat>
{
    /// <summary>
    /// Bir uçuşun belirtilen kabin sınıfına ait tüm koltukları döndürür.
    /// </summary>
    Task<IEnumerable<Seat>> GetSeatsByFlightAndCabinAsync(
        int flightId,
        CabinClass cabinClass,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all seats for a specific flight.
    /// </summary>
    Task<IEnumerable<Seat>> GetSeatsByFlightAsync(
        int flightId,
        CancellationToken cancellationToken = default);

    Task<Seat?> GetSeatByCodeAsync(
        int flightId,
        string seatCode,
        CancellationToken cancellationToken = default);
}
