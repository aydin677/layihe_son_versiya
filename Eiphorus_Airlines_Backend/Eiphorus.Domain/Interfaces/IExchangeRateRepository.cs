using Eiphorus.Domain.Entities;

namespace Eiphorus.Domain.Interfaces;

public interface IExchangeRateRepository : IRepository<ExchangeRate>
{
    Task<ExchangeRate?> GetByCurrencyCodeAsync(string currencyCode, CancellationToken cancellationToken = default);
    Task<Dictionary<string, decimal>> GetAllRatesAsync(CancellationToken cancellationToken = default);
}
