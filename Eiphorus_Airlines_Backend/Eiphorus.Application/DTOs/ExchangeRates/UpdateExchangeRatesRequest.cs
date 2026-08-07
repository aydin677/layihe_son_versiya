using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Eiphorus.Application.DTOs.ExchangeRates;

public class UpdateExchangeRatesRequest
{
    [Required]
    [Range(0.0001, 999999, ErrorMessage = "USD to AZN rate must be greater than 0")]
    [JsonPropertyName("usdToAzn")]
    public decimal UsdToAzn { get; set; }

    [Required]
    [Range(0.0001, 999999, ErrorMessage = "USD to EUR rate must be greater than 0")]
    [JsonPropertyName("usdToEur")]
    public decimal UsdToEur { get; set; }
}
