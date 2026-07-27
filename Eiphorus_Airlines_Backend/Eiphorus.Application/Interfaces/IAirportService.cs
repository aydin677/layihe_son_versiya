using Eiphorus.Application.DTOs.Airports;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Havalimanı listeleme servis contract'ı.
/// Supports multilingual responses (az, en, ru).
/// </summary>
public interface IAirportService
{
    Task<IEnumerable<AirportResponse>> GetAllAirportsAsync(string language = "en", CancellationToken cancellationToken = default);

    Task<AirportResponse?> GetAirportByCodeAsync(string code, string language = "en", CancellationToken cancellationToken = default);
}
