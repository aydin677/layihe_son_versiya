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
    public int? FlightId { get; set; }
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

    /// <summary>
    /// Zero-based index of the passenger who is the booking owner.
    /// Null if owner information is not available.
    /// </summary>
    public int? OwnerPassengerIndex { get; set; }

    /// <summary>
    /// Persisted information and selections for each passenger in the reservation.
    /// The list is built from PassengerCount, so passengers without extras or a
    /// seat reservation remain visible to the administrator.
    /// </summary>
    public List<AdminBookingPassengerResponse> Passengers { get; set; } = new();
}

/// <summary>
/// A passenger's persisted reservation information. PassengerIndex is zero-based
/// and matches the checkout seat/extras selection order.
/// </summary>
public class AdminBookingPassengerResponse
{
    public int PassengerIndex { get; set; }
    public string? FullName { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Nationality { get; set; }
    public string? DocumentType { get; set; }
    public string? DocumentSubtype { get; set; }
    public string? FinCode { get; set; }
    public string? SerialNumber { get; set; }
    public string? DocumentNumber { get; set; }
    public string? DocumentExpiryDate { get; set; }
    public string? CountryCallingCode { get; set; }
    public string? PhonePrefix { get; set; }
    public string? PhoneNumber { get; set; }
    public string? SeatNumber { get; set; }
    public string? SeatType { get; set; }
    public List<AdminBookingPassengerExtraResponse> Extras { get; set; } = new();
}

/// <summary>One persisted extra selection for a passenger.</summary>
public class AdminBookingPassengerExtraResponse
{
    public string Category { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Quantity { get; set; }
}
