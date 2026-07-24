namespace Eiphorus.Application.DTOs.Flights;

/// <summary>
/// Uçuş arama sonuç listesinde ve uçuş detay sayfasında kullanılan yanıt DTO'su.
/// Frontend flight_booking.js render fonksiyonuyla uyumlu yapıda tasarlanmıştır.
/// </summary>
public class FlightResponse
{
    public int    Id           { get; set; }
    public string Airline      { get; set; } = string.Empty;
    public string FlightNumber { get; set; } = string.Empty;

    public FlightRouteDto  Route    { get; set; } = null!;
    public FlightScheduleDto Schedule { get; set; } = null!;
    public FlightPriceDto  Prices   { get; set; } = null!;

    public string Aircraft { get; set; } = string.Empty;
    public int    Stops    { get; set; }
    public string Status   { get; set; } = string.Empty;

    /// <summary>İstenen kabin sınıfı için birim fiyat.</summary>
    public decimal SelectedClassPrice { get; set; }
}

public class FlightRouteDto
{
    public string From { get; set; } = string.Empty;
    public string To   { get; set; } = string.Empty;
}

public class FlightScheduleDto
{
    public string DepartureTime   { get; set; } = string.Empty;
    public string ArrivalTime     { get; set; } = string.Empty;
    public int    DurationMinutes { get; set; }
}

public class FlightPriceDto
{
    public string   Currency       { get; set; } = string.Empty;
    public decimal? Economy        { get; set; }
    public decimal? PremiumEconomy { get; set; }
    public decimal? Business       { get; set; }
    public decimal? First          { get; set; }
}
