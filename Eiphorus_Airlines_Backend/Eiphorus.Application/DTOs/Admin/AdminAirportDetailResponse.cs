namespace Eiphorus.Application.DTOs.Admin;

/// <summary>
/// Admin panel airport detail response DTO for editing.
/// Contains all language versions of airport data.
/// </summary>
public class AdminAirportDetailResponse
{
    /// <summary>Airport ID</summary>
    public int Id { get; set; }

    /// <summary>IATA airport code (e.g., GYD, IST, LHR)</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Airport name in Azerbaijani</summary>
    public string NameAz { get; set; } = string.Empty;

    /// <summary>Airport name in English</summary>
    public string NameEn { get; set; } = string.Empty;

    /// <summary>Airport name in Russian</summary>
    public string NameRu { get; set; } = string.Empty;

    /// <summary>City name in Azerbaijani</summary>
    public string CityAz { get; set; } = string.Empty;

    /// <summary>City name in English</summary>
    public string CityEn { get; set; } = string.Empty;

    /// <summary>City name in Russian</summary>
    public string CityRu { get; set; } = string.Empty;

    /// <summary>Country name in Azerbaijani</summary>
    public string CountryAz { get; set; } = string.Empty;

    /// <summary>Country name in English</summary>
    public string CountryEn { get; set; } = string.Empty;

    /// <summary>Country name in Russian</summary>
    public string CountryRu { get; set; } = string.Empty;

    /// <summary>IANA time zone identifier (e.g., Asia/Baku, Europe/Istanbul)</summary>
    public string TimeZoneId { get; set; } = "UTC";

    /// <summary>Number of flights using this airport (departure or arrival)</summary>
    public int FlightCount { get; set; }

    /// <summary>Airport active status (true if flights exist, false otherwise)</summary>
    public bool IsActive { get; set; }
}
