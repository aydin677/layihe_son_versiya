using Eiphorus.Application.DTOs.Airports;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Havalimanı listeleme servis contract'ı.
/// </summary>
public interface IAirportService
{
    Task<IEnumerable<AirportResponse>> GetAllAirportsAsync(CancellationToken cancellationToken = default);

    Task<AirportResponse?> GetAirportByCodeAsync(string code, CancellationToken cancellationToken = default);
}
