namespace Eiphorus.Domain.Entities;

/// <summary>
/// Stores administrator-managed currency exchange rates.
/// Base currency is always USD.
/// Only AZN and EUR are supported.
/// </summary>
public class ExchangeRate
{
    public int Id { get; set; }
    
    /// <summary>Currency code (AZN or EUR)</summary>
    public string CurrencyCode { get; set; } = string.Empty;
    
    /// <summary>Exchange rate from USD to this currency (e.g., 1 USD = 1.7000 AZN)</summary>
    public decimal Rate { get; set; }
    
    /// <summary>Last updated timestamp</summary>
    public DateTime UpdatedAt { get; set; }
}
