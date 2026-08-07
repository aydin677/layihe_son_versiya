using Eiphorus.Application.DTOs.ExchangeRates;

namespace Eiphorus.Application.Interfaces;

public interface IExchangeRateService
{
    Task<ExchangeRatesResponse> GetExchangeRatesAsync(CancellationToken cancellationToken = default);
    Task UpdateExchangeRatesAsync(UpdateExchangeRatesRequest request, CancellationToken cancellationToken = default);
}
