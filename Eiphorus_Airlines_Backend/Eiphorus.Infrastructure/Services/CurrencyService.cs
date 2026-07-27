using System.Text.Json;
using Eiphorus.Application.DTOs.Currency;
using Eiphorus.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Infrastructure.Services;

/// <summary>
/// Provides USD-based exchange rates with in-memory caching.
/// Lives in Infrastructure so it can use IHttpClientFactory,
/// which requires Microsoft.Extensions.Http (available here via ASP.NET).
///
/// Rate priority:
///   1. In-memory cache (if not expired — see ExchangeRates:CacheMinutes)
///   2. Live external provider (if ExchangeRates:ProviderUrl is configured)
///   3. FallbackRates from appsettings.json
///
/// To connect a live provider:
///   Set ExchangeRates:ProviderUrl  e.g. https://api.exchangerate.host/latest?base=USD
///   Set ExchangeRates:ApiKey       (use Secret Manager or environment variable)
///   Response must include { "rates": { "AZN": 1.70, ... } }
/// </summary>
public sealed class CurrencyService : ICurrencyService
{
    // ── Dependencies ──────────────────────────────────────────────────────
    private readonly IConfiguration          _config;
    private readonly IHttpClientFactory      _httpFactory;
    private readonly ILogger<CurrencyService> _logger;

    // ── In-memory cache ───────────────────────────────────────────────────
    private CurrencyRatesResponse? _cached;
    private DateTime               _cachedAt = DateTime.MinValue;
    private static readonly SemaphoreSlim _lock = new(1, 1);

    public CurrencyService(
        IConfiguration          config,
        IHttpClientFactory      httpFactory,
        ILogger<CurrencyService> logger)
    {
        _config      = config;
        _httpFactory = httpFactory;
        _logger      = logger;
    }

    // ── Public API ────────────────────────────────────────────────────────

    public async Task<CurrencyRatesResponse> GetRatesAsync(
        CancellationToken cancellationToken = default)
    {
        var cacheMinutes = _config.GetValue<int>("ExchangeRates:CacheMinutes", 60);

        if (_cached is not null &&
            DateTime.UtcNow - _cachedAt < TimeSpan.FromMinutes(cacheMinutes))
        {
            return _cached;
        }

        await RefreshAsync(cancellationToken);
        return _cached!;
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var cacheMinutes = _config.GetValue<int>("ExchangeRates:CacheMinutes", 60);
            if (_cached is not null &&
                DateTime.UtcNow - _cachedAt < TimeSpan.FromMinutes(cacheMinutes))
                return;

            var providerUrl = _config["ExchangeRates:ProviderUrl"];
            var apiKey      = _config["ExchangeRates:ApiKey"];

            if (!string.IsNullOrWhiteSpace(providerUrl))
            {
                var liveRates = await FetchFromProviderAsync(
                    providerUrl, apiKey, cancellationToken);

                if (liveRates is not null)
                {
                    _cached   = liveRates;
                    _cachedAt = DateTime.UtcNow;
                    return;
                }
            }

            _cached   = BuildFallbackResponse();
            _cachedAt = DateTime.UtcNow;
        }
        finally
        {
            _lock.Release();
        }
    }

    // ── Private helpers ───────────────────────────────────────────────────

    private async Task<CurrencyRatesResponse?> FetchFromProviderAsync(
        string providerUrl,
        string? apiKey,
        CancellationToken cancellationToken)
    {
        try
        {
            var client = _httpFactory.CreateClient("ExchangeRates");

            var url = string.IsNullOrWhiteSpace(apiKey)
                ? providerUrl
                : $"{providerUrl}{(providerUrl.Contains('?') ? '&' : '?')}apikey={apiKey}";

            using var response = await client.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var doc    = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root          = doc.RootElement;

            JsonElement ratesEl;
            if (!root.TryGetProperty("rates", out ratesEl) &&
                !root.TryGetProperty("conversion_rates", out ratesEl))
            {
                _logger.LogWarning("Exchange rate provider response has no 'rates' key.");
                return null;
            }

            var supported = GetSupportedCurrencies();
            var rates     = new Dictionary<string, decimal> { ["USD"] = 1m };

            foreach (var entry in ratesEl.EnumerateObject())
            {
                if (supported.Contains(entry.Name) &&
                    entry.Value.TryGetDecimal(out var rate))
                {
                    rates[entry.Name] = rate;
                }
            }

            _logger.LogInformation(
                "Exchange rates refreshed from live provider. Currencies: {Currencies}",
                string.Join(", ", rates.Keys));

            return new CurrencyRatesResponse
            {
                BaseCurrency   = "USD",
                Rates          = rates,
                LastUpdatedUtc = DateTime.UtcNow,
                IsLive         = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Live exchange rate fetch failed — falling back to config rates.");
            return null;
        }
    }

    private CurrencyRatesResponse BuildFallbackResponse()
    {
        var section = _config.GetSection("ExchangeRates:FallbackRates");
        var rates   = new Dictionary<string, decimal> { ["USD"] = 1m };

        foreach (var child in section.GetChildren())
        {
            if (decimal.TryParse(child.Value,
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var rate))
            {
                rates[child.Key] = rate;
            }
        }

        _logger.LogInformation(
            "Using appsettings fallback rates. Currencies: {Currencies}",
            string.Join(", ", rates.Keys));

        return new CurrencyRatesResponse
        {
            BaseCurrency   = "USD",
            Rates          = rates,
            LastUpdatedUtc = DateTime.UtcNow,
            IsLive         = false
        };
    }

    private HashSet<string> GetSupportedCurrencies()
    {
        var list = _config.GetSection("ExchangeRates:SupportedCurrencies")
                          .Get<string[]>();
        return list?.Length > 0
            ? new HashSet<string>(list)
            : ["USD", "AZN", "EUR", "GBP", "TRY"];
    }
}
