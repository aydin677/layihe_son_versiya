namespace Eiphorus.Application.DTOs.Admin;

/// <summary>
/// Admin panel airport list item response DTO.
/// Contains localized airport data based on requested language.
/// </summary>
public class AdminAirportListItemResponse
{
    /// <summary>Airport ID</summary>
    public int Id { get; set; }

    /// <summary>IATA airport code (e.g., GYD, IST, LHR)</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Airport name (localized)</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>City name (localized)</summary>
    public string City { get; set; } = string.Empty;

    /// <summary>Country name (localized)</summary>
    public string Country { get; set; } = string.Empty;

    /// <summary>IANA time zone identifier (e.g., Asia/Baku, Europe/Istanbul)</summary>
    public string TimeZoneId { get; set; } = "UTC";

    /// <summary>Number of flights using this airport (departure or arrival)</summary>
    public int FlightCount { get; set; }

    /// <summary>Number of planned flights (status = Scheduled)</summary>
    public int PlannedFlightCount { get; set; }

    /// <summary>Number of in-progress flights (status = Departed)</summary>
    public int InProgressFlightCount { get; set; }

    /// <summary>Airport active status (true if has planned or in-progress flights)</summary>
    public bool IsActive { get; set; }
}
