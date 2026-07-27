namespace Eiphorus.Application.DTOs.Seats;

/// <summary>
/// DTO for SeatReservation - represents a booked seat for a specific flight.
/// </summary>
public class SeatReservationResponse
{
    public int Id { get; set; }
    
    public int FlightId { get; set; }
    public int BookingId { get; set; }
    public int SeatId { get; set; }

    public string SeatCode { get; set; } = string.Empty;
    public string CabinClass { get; set; } = string.Empty;
    public string SeatType { get; set; } = string.Empty;
    public decimal SeatPrice { get; set; }

    public string? PassengerName { get; set; }
    public string? PassengerDocument { get; set; }

    public bool IsConfirmed { get; set; }
    public bool IsCheckedIn { get; set; }

    public DateTime CreatedAt { get; set; }
}
