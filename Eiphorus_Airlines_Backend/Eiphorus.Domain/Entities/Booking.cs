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

    public int?    FlightId { get; set; }
    public Flight? Flight   { get; set; }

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

    // ── Exchange rate snapshot (immutable after booking creation) ────
    /// <summary>Exchange rate USD→AZN at the time of booking creation. Immutable.</summary>
    public decimal? ExchangeRateAZN { get; set; }
    
    /// <summary>Exchange rate USD→EUR at the time of booking creation. Immutable.</summary>
    public decimal? ExchangeRateEUR { get; set; }

    // ── Flight snapshot (immutable after booking creation, used when Flight is deleted) ────
    /// <summary>Flight number at booking time (e.g. "EA110"). Preserved even if Flight is deleted.</summary>
    public string? FlightNumberSnapshot { get; set; }

    /// <summary>Departure airport code at booking time (e.g. "GYD"). Preserved even if Flight is deleted.</summary>
    public string? DepartureAirportSnapshot { get; set; }

    /// <summary>Arrival airport code at booking time (e.g. "IST"). Preserved even if Flight is deleted.</summary>
    public string? ArrivalAirportSnapshot { get; set; }

    /// <summary>Aircraft model at booking time (e.g. "Airbus A350-900"). Preserved even if Flight is deleted.</summary>
    public string? AircraftModelSnapshot { get; set; }

    // ── Reservation Policy Snapshot (immutable after booking creation) ────
    /// <summary>Refund percentage for cancellations more than 7 days before flight at booking time (0-100)</summary>
    public int? PolicyRefundOver7Days { get; set; }

    /// <summary>Refund percentage for cancellations 24 hours to 7 days before flight at booking time (0-100)</summary>
    public int? PolicyRefund24hTo7d { get; set; }

    /// <summary>Refund percentage for cancellations 3 to 24 hours before flight at booking time (0-100)</summary>
    public int? PolicyRefund3hTo24h { get; set; }

    /// <summary>Allow cancellations less than 3 hours before departure at booking time</summary>
    public bool? PolicyAllowCancellationUnder3h { get; set; }

    /// <summary>Allow cancellations after online check-in at booking time</summary>
    public bool? PolicyAllowCancellationAfterCheckin { get; set; }

    /// <summary>Timestamp when the customer accepted the reservation policy</summary>
    public DateTime? PolicyAcceptedAt { get; set; }

    // Navigation properties
    public ICollection<BookingExtra> Extras { get; set; } = new List<BookingExtra>();
    public ICollection<SeatReservation> SeatReservations { get; set; } = new List<SeatReservation>();
    public ICollection<Passenger> Passengers { get; set; } = new List<Passenger>();
}
