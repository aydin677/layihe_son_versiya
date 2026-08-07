using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;
using Eiphorus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Infrastructure.Repositories;

public class ExchangeRateRepository : Repository<ExchangeRate>, IExchangeRateRepository
{
    public ExchangeRateRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<ExchangeRate?> GetByCurrencyCodeAsync(
        string currencyCode,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .FirstOrDefaultAsync(e => e.CurrencyCode == currencyCode, cancellationToken);

    public async Task<Dictionary<string, decimal>> GetAllRatesAsync(
        CancellationToken cancellationToken = default)
    {
        var rates = await _dbSet.ToListAsync(cancellationToken);
        return rates.ToDictionary(r => r.CurrencyCode, r => r.Rate);
    }
}
