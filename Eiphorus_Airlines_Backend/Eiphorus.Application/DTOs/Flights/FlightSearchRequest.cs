namespace Eiphorus.Application.DTOs.Flights;

/// <summary>
/// Uçuş arama isteği DTO'su.
/// Frontend'deki flight booking formunun sessionStorage'a kaydettiği
/// bookingData yapısıyla birebir eşleşir.
/// </summary>
public class FlightSearchRequest
{
    /// <summary>"one-way" veya "round-trip"</summary>
    public string TripType { get; set; } = string.Empty;

    /// <summary>Kalkış IATA kodu. Örn: GYD</summary>
    public string FromCode { get; set; } = string.Empty;

    /// <summary>Varış IATA kodu. Örn: IST</summary>
    public string ToCode { get; set; } = string.Empty;

    /// <summary>ISO 8601. Örn: "2026-08-15"</summary>
    public DateOnly DepartureDate { get; set; }

    /// <summary>Dönüş tarihi. Sadece round-trip için gerekli.</summary>
    public DateOnly? ReturnDate { get; set; }

    /// <summary>Yolcu sayısı (1–9).</summary>
    public int Passengers { get; set; } = 1;

    /// <summary>"Economy", "Premium Economy", "Business", "First"</summary>
    public string TravelClass { get; set; } = string.Empty;
}
