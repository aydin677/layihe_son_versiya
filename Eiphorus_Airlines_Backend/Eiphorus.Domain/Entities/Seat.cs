using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Entities;

/// <summary>
/// Bir uçuşa ait tek bir koltuk.
/// Koltuk numarası (örn. "3C") satır + harf kombinasyonundan oluşur.
/// </summary>
public class Seat
{
    public int Id { get; set; }

    public int FlightId { get; set; }
    public Flight Flight { get; set; } = null!;

    /// <summary>Sıra numarası. Örn: 3</summary>
    public int Row { get; set; }

    /// <summary>Koltuk harfi. Örn: C</summary>
    public string Letter { get; set; } = string.Empty;

    /// <summary>Tam koltuk kodu. Örn: 3C</summary>
    public string SeatCode => $"{Row}{Letter}";

    public CabinClass CabinClass { get; set; }
    public SeatType   SeatType   { get; set; }
    public SeatStatus Status     { get; set; } = SeatStatus.Available;

    /// <summary>Bu koltuğun ek ücreti (USD). Örn: Window=15, Aisle=10, Standard=0</summary>
    public decimal ExtraPrice { get; set; } = 0;

    // ── Navigation ───────────────────────────────────────────
    public ICollection<SeatReservation> Reservations { get; set; } = new List<SeatReservation>();
}
