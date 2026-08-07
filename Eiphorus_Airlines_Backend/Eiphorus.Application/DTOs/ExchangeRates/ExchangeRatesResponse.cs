using System.Text.Json.Serialization;

namespace Eiphorus.Application.DTOs.ExchangeRates;

public class ExchangeRatesResponse
{
    [JsonPropertyName("usdToAzn")]
    public decimal UsdToAzn { get; set; }
    
    [JsonPropertyName("usdToEur")]
    public decimal UsdToEur { get; set; }
    
    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; }
}
