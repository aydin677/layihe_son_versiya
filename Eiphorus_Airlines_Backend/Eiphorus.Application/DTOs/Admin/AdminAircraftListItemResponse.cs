namespace Eiphorus.Application.DTOs.Admin;

/// <summary>
/// Admin panel aircraft list item response.
/// Used for the aircrafts table in the admin panel.
/// </summary>
public class AdminAircraftListItemResponse
{
    public int Id { get; set; }
    public string Model { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public int TotalCapacity { get; set; }
    public int TotalFlights { get; set; }
    public int PlannedFlightCount { get; set; }
    public int InProgressFlightCount { get; set; }
    
    // Details for modal
    public int EconomySeats { get; set; }
    public int BusinessSeats { get; set; }
    public int PremiumEconomySeats { get; set; }
    public int FirstClassSeats { get; set; }
    public List<CabinInfo> Cabins { get; set; } = new();
}

/// <summary>
/// Cabin configuration information for modal display.
/// </summary>
public class CabinInfo
{
    public string CabinClass { get; set; } = string.Empty;
    public string Layout { get; set; } = string.Empty;
    public int Rows { get; set; }
    public int SeatCount { get; set; }
}
