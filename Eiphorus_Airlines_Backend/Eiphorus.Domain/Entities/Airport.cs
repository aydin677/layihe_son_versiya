namespace Eiphorus.Domain.Entities;

/// <summary>
/// IATA kodu, şehir ve ülke bilgisini içeren havalimanı entity'si.
/// Airports API ve uçuş arama dropdown'ları için kullanılır.
/// Supports multilingual fields (AZ, EN, RU).
/// </summary>
public class Airport
{
    public int Id { get; set; }

    /// <summary>IATA havalimanı kodu. Örn: GYD, IST, LHR</summary>
    public string Code { get; set; } = string.Empty;

    // Multilingual Name fields
    /// <summary>Airport name in Azerbaijani. Örn: Heydər Əliyev Beynəlxalq Hava Limanı</summary>
    public string NameAz { get; set; } = string.Empty;

    /// <summary>Airport name in English. Örn: Heydar Aliyev International Airport</summary>
    public string NameEn { get; set; } = string.Empty;

    /// <summary>Airport name in Russian. Örn: Международный аэропорт Гейдар Алиев</summary>
    public string NameRu { get; set; } = string.Empty;

    // Multilingual City fields
    /// <summary>City name in Azerbaijani. Örn: Bakı</summary>
    public string CityAz { get; set; } = string.Empty;

    /// <summary>City name in English. Örn: Baku</summary>
    public string CityEn { get; set; } = string.Empty;

    /// <summary>City name in Russian. Örn: Баку</summary>
    public string CityRu { get; set; } = string.Empty;

    // Multilingual Country fields
    /// <summary>Country name in Azerbaijani. Örn: Azərbaycan</summary>
    public string CountryAz { get; set; } = string.Empty;

    /// <summary>Country name in English. Örn: Azerbaijan</summary>
    public string CountryEn { get; set; } = string.Empty;

    /// <summary>Country name in Russian. Örn: Азербайджан</summary>
    public string CountryRu { get; set; } = string.Empty;

    // Navigation properties
    public ICollection<Flight>         DepartureFlights   { get; set; } = new List<Flight>();
    public ICollection<Flight>         ArrivalFlights     { get; set; } = new List<Flight>();
    public ICollection<FlightSchedule> DepartureSchedules { get; set; } = new List<FlightSchedule>();
    public ICollection<FlightSchedule> ArrivalSchedules   { get; set; } = new List<FlightSchedule>();

    /// <summary>
    /// IANA time zone identifier for this airport's local timezone.
    /// Examples: "Asia/Baku", "Europe/Istanbul", "America/New_York"
    /// Used to compute accurate UTC offsets that respect DST transitions.
    /// Frontend receives the pre-computed offset from FlightResponse;
    /// this field is stored server-side for correct computation.
    /// </summary>
    public string TimeZoneId { get; set; } = "UTC";
}
