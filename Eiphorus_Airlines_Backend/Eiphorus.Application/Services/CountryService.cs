using Eiphorus.Application.DTOs.Countries;
using Eiphorus.Application.Interfaces;
using Eiphorus.Application.Mapping;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;

namespace Eiphorus.Application.Services;

/// <summary>
/// Ülke listesi servis implementasyonu.
/// </summary>
public class CountryService : ICountryService
{
    private readonly IRepository<Country> _countryRepository;

    public CountryService(IRepository<Country> countryRepository)
    {
        _countryRepository = countryRepository;
    }

    public async Task<IEnumerable<CountryResponse>> GetAllCountriesAsync(
        CancellationToken cancellationToken = default)
    {
        var countries = await _countryRepository.GetAllAsync(cancellationToken);
        return countries.OrderBy(c => c.Code).Select(c => c.ToResponse());
    }

    public async Task<CountryResponse?> GetCountryByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        var countries = await _countryRepository.FindAsync(
            c => c.Code == code.ToUpperInvariant(),
            cancellationToken);

        return countries.FirstOrDefault()?.ToResponse();
    }
}
