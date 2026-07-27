namespace Eiphorus.Application.DTOs.Seats;

/// <summary>
/// DTO for checking seat availability for a specific flight.
/// Includes seat information and reservation status.
/// </summary>
public class SeatAvailabilityResponse
{
    public int Id { get; set; }
    public string SeatCode { get; set; } = string.Empty;
    public int Row { get; set; }
    public string Letter { get; set; } = string.Empty;
    
    public string CabinClass { get; set; } = string.Empty;
    public string SeatType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    
    public decimal ExtraPrice { get; set; }
    public bool IsAvailable { get; set; }
    public bool IsReserved { get; set; }
}
