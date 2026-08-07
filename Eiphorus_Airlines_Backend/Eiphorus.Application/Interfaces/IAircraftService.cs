using Eiphorus.Application.DTOs.Aircrafts;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Uçak modeli ve kabin konfigürasyonu servis contract'ı.
/// </summary>
public interface IAircraftService
{
    Task<IEnumerable<AircraftResponse>> GetAllAircraftsAsync(CancellationToken cancellationToken = default);

    Task<AircraftResponse?> GetAircraftByModelAsync(string model, CancellationToken cancellationToken = default);

    Task<AircraftResponse?> GetAircraftByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<AircraftResponse> CreateAircraftAsync(CreateAircraftRequest request, CancellationToken cancellationToken = default);

    Task<AircraftResponse> UpdateAircraftAsync(int id, UpdateAircraftRequest request, CancellationToken cancellationToken = default);

    Task<AircraftUsageResponse> CheckAircraftUsageAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> DeleteAircraftAsync(int id, CancellationToken cancellationToken = default);
}
