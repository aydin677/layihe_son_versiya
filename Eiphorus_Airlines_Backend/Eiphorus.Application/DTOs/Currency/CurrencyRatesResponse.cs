namespace Eiphorus.Application.DTOs.Currency;

/// <summary>
/// Response returned by GET /api/currency/rates.
/// All rates are relative to USD (base currency).
/// Frontend uses these to convert display prices — the database
/// always stores amounts in USD and never stores converted values.
/// </summary>
public class CurrencyRatesResponse
{
    /// <summary>Base currency — always "USD".</summary>
    public string BaseCurrency { get; set; } = "USD";

    /// <summary>
    /// Rate map: currency code → units of that currency per 1 USD.
    /// Example: { "AZN": 1.70, "EUR": 0.92, "GBP": 0.79 }
    /// </summary>
    public Dictionary<string, decimal> Rates { get; set; } = new();

    /// <summary>UTC timestamp of when the rates were last refreshed.</summary>
    public DateTime LastUpdatedUtc { get; set; }

    /// <summary>
    /// True when rates came from the live provider.
    /// False when fallback/config values are in use.
    /// </summary>
    public bool IsLive { get; set; }
}
