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

    /// <summary>
    /// Look up a seat by flight + code only (no cabin filter).
    /// Warning: returns the first match — ambiguous when the same code exists
    /// in multiple cabin classes. Prefer the overload that accepts CabinClass.
    /// </summary>
    Task<Seat?> GetSeatByCodeAsync(
        int flightId,
        string seatCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Look up a seat by flight + cabin class + code.
    /// Use this wherever cabin is known to avoid returning the wrong row.
    /// </summary>
    Task<Seat?> GetSeatByCodeAsync(
        int flightId,
        CabinClass cabinClass,
        string seatCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get multiple seats by their codes for price calculation.
    /// </summary>
    Task<IEnumerable<Seat>> GetSeatsByCodesAsync(
        int flightId,
        CabinClass cabinClass,
        IEnumerable<string> seatCodes,
        CancellationToken cancellationToken = default);
}
