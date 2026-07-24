using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// Flight'a özgü sorgular için genişletilmiş repository interface'i.
/// </summary>
public interface IFlightRepository : IRepository<Flight>
{
    /// <summary>
    /// Kalkış kodu, varış kodu, tarih ve kabin sınıfına göre uygun uçuşları döndürür.
    /// </summary>
    Task<IEnumerable<Flight>> SearchFlightsAsync(
        string fromCode,
        string toCode,
        DateOnly departureDate,
        CabinClass cabinClass,
        CancellationToken cancellationToken = default);

    Task<Flight?> GetByFlightNumberAsync(string flightNumber, CancellationToken cancellationToken = default);
}
