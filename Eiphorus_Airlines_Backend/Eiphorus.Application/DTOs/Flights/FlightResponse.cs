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

    /// <summary>Actual flight date (ISO 8601 format: YYYY-MM-DD)</summary>
    public string FlightDate { get; set; } = string.Empty;

    /// <summary>
    /// Arrival date (ISO 8601 format: YYYY-MM-DD).
    /// Equals FlightDate for same-day arrivals; FlightDate + 1 when the flight
    /// crosses midnight (arrivalTime &lt; departureTime).
    /// </summary>
    public string ArrivalDate { get; set; } = string.Empty;

    public FlightRouteDto  Route    { get; set; } = null!;
    public FlightScheduleDto Schedule { get; set; } = null!;
    public FlightPriceDto  Prices   { get; set; } = null!;

    public string Aircraft { get; set; } = string.Empty;
    public int    Stops    { get; set; }
    public string Status   { get; set; } = string.Empty;

    /// <summary>İstenen kabin sınıfı için birim fiyat.</summary>
    public decimal SelectedClassPrice { get; set; }

    /// <summary>Number of available seats remaining</summary>
    public int AvailableSeats { get; set; }

    /// <summary>Total capacity of the aircraft</summary>
    public int TotalSeats { get; set; }

    /// <summary>
    /// UTC offset in hours of the departure airport's local timezone.
    /// Computed from the airport's IANA TimeZoneId at query time — DST aware.
    /// Null when airport timezone data is not available.
    /// </summary>
    public decimal? DepartureUtcOffset { get; set; }

    /// <summary>
    /// UTC offset in hours of the arrival airport's local timezone.
    /// Computed from the airport's IANA TimeZoneId at query time — DST aware.
    /// Null when airport timezone data is not available.
    /// </summary>
    public decimal? ArrivalUtcOffset { get; set; }

    /// <summary>IANA time zone identifier of the departure airport. E.g. "Asia/Baku"</summary>
    public string? DepartureTimeZoneId { get; set; }

    /// <summary>IANA time zone identifier of the arrival airport. E.g. "Europe/Istanbul"</summary>
    public string? ArrivalTimeZoneId { get; set; }

    /// <summary>
    /// True if the authenticated user already has an active booking for this flight.
    /// Used to disable the "Select Flight" button and show a warning message.
    /// Null when the request is not authenticated.
    /// </summary>
    public bool? HasActiveBooking { get; set; }

    /// <summary>
    /// Return leg for Round Trip flights. Null for One Way.
    /// Populated from the same Flight row (ReturnDeparture* / ReturnArrival* columns).
    /// </summary>
    public ReturnLegDto? ReturnLeg { get; set; }
}

/// <summary>
/// Return leg data embedded on a Round Trip flight row.
/// Mirrors the outbound schedule/route/timezone fields for the return journey.
/// </summary>
public class ReturnLegDto
{
    public string  FlightDate    { get; set; } = string.Empty;
    public string  ArrivalDate   { get; set; } = string.Empty;

    public string  From          { get; set; } = string.Empty;
    public string  To            { get; set; } = string.Empty;

    public string  DepartureTime   { get; set; } = string.Empty;
    public string  ArrivalTime     { get; set; } = string.Empty;
    public int     DurationMinutes { get; set; }

    public decimal? DepartureUtcOffset  { get; set; }
    public decimal? ArrivalUtcOffset    { get; set; }
    public string?  DepartureTimeZoneId { get; set; }
    public string?  ArrivalTimeZoneId   { get; set; }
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
