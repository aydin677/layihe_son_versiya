namespace Eiphorus.Application.DTOs.Seats;

/// <summary>
/// Tek bir koltuğun durum ve fiyat bilgisi yanıt DTO'su.
/// Frontend seat_selection.js'in koltuk haritası render'ı ile uyumludur.
/// </summary>
public class SeatResponse
{
    public int    Id         { get; set; }
    public int    Row        { get; set; }
    public string Letter     { get; set; } = string.Empty;
    public string SeatCode   { get; set; } = string.Empty;

    /// <summary>"Economy", "Business", "First"</summary>
    public string CabinClass { get; set; } = string.Empty;

    /// <summary>"Standard", "Window", "Aisle", "Middle", "ExtraLegroom"</summary>
    public string SeatType   { get; set; } = string.Empty;

    /// <summary>"Available", "Reserved", "Occupied", "Confirmed"</summary>
    public string Status     { get; set; } = string.Empty;

    /// <summary>Koltup tipi ek ücreti (USD).</summary>
    public decimal ExtraPrice { get; set; }
}
