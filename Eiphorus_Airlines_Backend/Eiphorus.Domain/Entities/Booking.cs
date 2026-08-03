using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Entities;

/// <summary>
/// Kullanıcının bir uçuş için oluşturduğu rezervasyon.
/// Koltuk seçimi, extras ve ödeme özeti bu entity'de toplanır.
/// </summary>
public class Booking
{
    public int Id { get; set; }

    /// <summary>Sistem tarafından üretilen benzersiz rezervasyon referansı. Örn: BK-20240001</summary>
    public string BookingReference { get; set; } = string.Empty;

    // Foreign keys
    /// <summary>
    /// User who created the booking. Nullable to allow account deletion while preserving checked-in bookings.
    /// </summary>
    public string? UserId { get; set; }
    public AppUser? User  { get; set; }

    public int    FlightId { get; set; }
    public Flight Flight   { get; set; } = null!;

    public CabinClass CabinClass  { get; set; }
    public TripType   TripType    { get; set; }

    /// <summary>Yolcu sayısı (1–9).</summary>
    public int PassengerCount { get; set; }

    public DateOnly DepartureDate { get; set; }
    public DateOnly? ReturnDate   { get; set; }

    /// <summary>Seçilen koltuk kodu. Örn: 3C</summary>
    public string? SelectedSeat     { get; set; }
    public SeatType? SelectedSeatType { get; set; }

    // Fiyatlar
    public decimal TicketPrice    { get; set; }
    /// <summary>Seat-type surcharge total (USD). 0 when no seat surcharge applies.</summary>
    public decimal SeatExtraTotal { get; set; } = 0;
    public decimal ExtrasTotal    { get; set; }
    public decimal GrandTotal     { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    public DateTime CreatedAt  { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public ICollection<BookingExtra> Extras { get; set; } = new List<BookingExtra>();
    public ICollection<SeatReservation> SeatReservations { get; set; } = new List<SeatReservation>();
}
