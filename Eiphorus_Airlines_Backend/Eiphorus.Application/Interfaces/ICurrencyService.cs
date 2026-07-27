using Eiphorus.Application.DTOs.Currency;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Provides USD-based exchange rates to the rest of the application.
///
/// Architecture rules:
///  - Base currency is always USD.
///  - Rates are refreshed from an external provider and cached.
///  - When the provider is unavailable, fallback rates from config are used.
///  - Frontend never contacts the provider directly.
/// </summary>
public interface ICurrencyService
{
    /// <summary>
    /// Returns the current exchange rates (cached or freshly fetched).
    /// Never throws — falls back to config rates on any error.
    /// </summary>
    Task<CurrencyRatesResponse> GetRatesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Forces a cache refresh from the external provider.
    /// Call periodically from a background service (future).
    /// </summary>
    Task RefreshAsync(CancellationToken cancellationToken = default);
}
