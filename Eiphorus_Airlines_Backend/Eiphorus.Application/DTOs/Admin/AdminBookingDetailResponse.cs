namespace Eiphorus.Application.DTOs.Admin;

/// <summary>
/// Detailed booking information for the admin panel booking details modal.
/// Contains additional fields not shown in the bookings table.
/// </summary>
public class AdminBookingDetailResponse
{
    // System Information
    public int Id { get; set; }
    public string? UserId { get; set; }
    public int FlightId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    
    // Booking Details (not in table)
    public string CabinClass { get; set; } = string.Empty;
    public string TripType { get; set; } = string.Empty;
    public string? DepartureDate { get; set; }
    public string? ReturnDate { get; set; }
    public string? SelectedSeat { get; set; }
    public string? SelectedSeatType { get; set; }
    
    // Pricing (not in table)
    public decimal TicketPrice { get; set; }
    public decimal SeatExtraTotal { get; set; }
    public decimal ExtrasTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public string Currency { get; set; } = "USD";
    
    // Payment Information
    public string? PaymentStatus { get; set; }
    public string? PaymentMethod { get; set; }
    public decimal? RefundAmount { get; set; }
    public string? PaymentIntentId { get; set; }
    public string? TransactionId { get; set; }
    public DateTime? PaymentCreatedAt { get; set; }
    
    // Timeline
    public DateTime? CheckInTime { get; set; }
    public DateTime? CancellationTime { get; set; }
    
    // Additional Info
    public List<string> SelectedExtras { get; set; } = new();
    public int SeatReservationCount { get; set; }
}
