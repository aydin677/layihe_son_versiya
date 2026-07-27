using Eiphorus.Application.DTOs.Airports;
using Eiphorus.Application.Interfaces;
using Eiphorus.Application.Mapping;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;

namespace Eiphorus.Application.Services;

/// <summary>
/// Havalimanı listeleme servis implementasyonu.
/// Supports multilingual responses (az, en, ru).
/// </summary>
public class AirportService : IAirportService
{
    private readonly IRepository<Airport> _airportRepository;

    public AirportService(IRepository<Airport> airportRepository)
    {
        _airportRepository = airportRepository;
    }

    public async Task<IEnumerable<AirportResponse>> GetAllAirportsAsync(
        string language = "en",
        CancellationToken cancellationToken = default)
    {
        var airports = await _airportRepository.GetAllAsync(cancellationToken);
        return airports.Select(a => a.ToResponse(language));
    }

    public async Task<AirportResponse?> GetAirportByCodeAsync(
        string code,
        string language = "en",
        CancellationToken cancellationToken = default)
    {
        var airports = await _airportRepository.FindAsync(
            a => a.Code == code.ToUpperInvariant(),
            cancellationToken);

        return airports.FirstOrDefault()?.ToResponse(language);
    }
}
