namespace Eiphorus.Application.DTOs.SeatTypePricing;

public class UpdateSeatTypePricingRequest
{
    public string SeatType { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
