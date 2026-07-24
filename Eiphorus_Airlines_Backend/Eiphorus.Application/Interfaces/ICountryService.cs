using Eiphorus.Application.DTOs.Countries;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Ülke listesi servis contract'ı.
/// Register formundaki vatandaşlık ve ülke kodu dropdown'ları için kullanılır.
/// </summary>
public interface ICountryService
{
    Task<IEnumerable<CountryResponse>> GetAllCountriesAsync(CancellationToken cancellationToken = default);

    Task<CountryResponse?> GetCountryByCodeAsync(string code, CancellationToken cancellationToken = default);
}
