using Eiphorus.Application.DTOs.ExchangeRates;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Interfaces;

namespace Eiphorus.Application.Services;

public class ExchangeRateService : IExchangeRateService
{
    private readonly IExchangeRateRepository _exchangeRateRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ExchangeRateService(
        IExchangeRateRepository exchangeRateRepository,
        IUnitOfWork unitOfWork)
    {
        _exchangeRateRepository = exchangeRateRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ExchangeRatesResponse> GetExchangeRatesAsync(
        CancellationToken cancellationToken = default)
    {
        var rates = await _exchangeRateRepository.GetAllRatesAsync(cancellationToken);

        if (!rates.ContainsKey("AZN") || !rates.ContainsKey("EUR"))
            throw new InvalidOperationException("Exchange rates not properly initialized");

        var latest = await _exchangeRateRepository.GetAllAsync(cancellationToken);
        var updatedAt = latest.Max(r => r.UpdatedAt);

        return new ExchangeRatesResponse
        {
            UsdToAzn = rates["AZN"],
            UsdToEur = rates["EUR"],
            UpdatedAt = updatedAt
        };
    }

    public async Task UpdateExchangeRatesAsync(
        UpdateExchangeRatesRequest request,
        CancellationToken cancellationToken = default)
    {
        var aznRate = await _exchangeRateRepository.GetByCurrencyCodeAsync("AZN", cancellationToken);
        var eurRate = await _exchangeRateRepository.GetByCurrencyCodeAsync("EUR", cancellationToken);

        if (aznRate == null || eurRate == null)
            throw new InvalidOperationException("Exchange rates not properly initialized");

        aznRate.Rate = request.UsdToAzn;
        aznRate.UpdatedAt = DateTime.UtcNow;

        eurRate.Rate = request.UsdToEur;
        eurRate.UpdatedAt = DateTime.UtcNow;

        _exchangeRateRepository.Update(aznRate);
        _exchangeRateRepository.Update(eurRate);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
