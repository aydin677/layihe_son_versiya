namespace Eiphorus.Application.DTOs.SeatTypePricing;

public class SeatTypePricingResponse
{
    public int Id { get; set; }
    public string SeatType { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime UpdatedAt { get; set; }
}
