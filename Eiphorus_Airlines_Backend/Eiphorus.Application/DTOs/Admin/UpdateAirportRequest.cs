using System.ComponentModel.DataAnnotations;

namespace Eiphorus.Application.DTOs.Admin;

/// <summary>
/// Request DTO for updating an existing airport.
/// All multilingual fields are required.
/// </summary>
public class UpdateAirportRequest
{
    /// <summary>IATA airport code (3 characters, e.g., GYD, IST, LHR)</summary>
    [Required(ErrorMessage = "IATA code is required.")]
    [StringLength(3, MinimumLength = 3, ErrorMessage = "IATA code must be exactly 3 characters.")]
    [RegularExpression(@"^[A-Z]{3}$", ErrorMessage = "IATA code must contain only uppercase letters.")]
    public string Code { get; set; } = string.Empty;

    /// <summary>Airport name in Azerbaijani</summary>
    [Required(ErrorMessage = "Airport name in Azerbaijani is required.")]
    [StringLength(200, ErrorMessage = "Airport name in Azerbaijani cannot exceed 200 characters.")]
    public string NameAz { get; set; } = string.Empty;

    /// <summary>Airport name in English</summary>
    [Required(ErrorMessage = "Airport name in English is required.")]
    [StringLength(200, ErrorMessage = "Airport name in English cannot exceed 200 characters.")]
    public string NameEn { get; set; } = string.Empty;

    /// <summary>Airport name in Russian</summary>
    [Required(ErrorMessage = "Airport name in Russian is required.")]
    [StringLength(200, ErrorMessage = "Airport name in Russian cannot exceed 200 characters.")]
    public string NameRu { get; set; } = string.Empty;

    /// <summary>City name in Azerbaijani</summary>
    [Required(ErrorMessage = "City name in Azerbaijani is required.")]
    [StringLength(100, ErrorMessage = "City name in Azerbaijani cannot exceed 100 characters.")]
    public string CityAz { get; set; } = string.Empty;

    /// <summary>City name in English</summary>
    [Required(ErrorMessage = "City name in English is required.")]
    [StringLength(100, ErrorMessage = "City name in English cannot exceed 100 characters.")]
    public string CityEn { get; set; } = string.Empty;

    /// <summary>City name in Russian</summary>
    [Required(ErrorMessage = "City name in Russian is required.")]
    [StringLength(100, ErrorMessage = "City name in Russian cannot exceed 100 characters.")]
    public string CityRu { get; set; } = string.Empty;

    /// <summary>Country name in Azerbaijani</summary>
    [Required(ErrorMessage = "Country name in Azerbaijani is required.")]
    [StringLength(100, ErrorMessage = "Country name in Azerbaijani cannot exceed 100 characters.")]
    public string CountryAz { get; set; } = string.Empty;

    /// <summary>Country name in English</summary>
    [Required(ErrorMessage = "Country name in English is required.")]
    [StringLength(100, ErrorMessage = "Country name in English cannot exceed 100 characters.")]
    public string CountryEn { get; set; } = string.Empty;

    /// <summary>Country name in Russian</summary>
    [Required(ErrorMessage = "Country name in Russian is required.")]
    [StringLength(100, ErrorMessage = "Country name in Russian cannot exceed 100 characters.")]
    public string CountryRu { get; set; } = string.Empty;

    /// <summary>IANA time zone identifier (e.g., Asia/Baku, Europe/Istanbul)</summary>
    [Required(ErrorMessage = "Time zone ID is required.")]
    [StringLength(100, ErrorMessage = "Time zone ID cannot exceed 100 characters.")]
    public string TimeZoneId { get; set; } = "UTC";
}
