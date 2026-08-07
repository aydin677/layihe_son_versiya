namespace Eiphorus.Application.DTOs.Admin;

/// <summary>
/// Admin panel flight list item response.
/// Used for the flights table in the admin panel.
/// </summary>
public class AdminFlightListItemResponse
{
    public int Id { get; set; }
    public string FlightNumber { get; set; } = string.Empty;
    public string RouteFrom { get; set; } = string.Empty;
    public string RouteTo { get; set; } = string.Empty;
    public string TripType { get; set; } = string.Empty;
    public string AircraftModel { get; set; } = string.Empty;
    
    // Departure
    public string DepartureDate { get; set; } = string.Empty;
    public string DepartureTime { get; set; } = string.Empty;
    public string DepartureCity { get; set; } = string.Empty;
    public string DepartureUtcOffset { get; set; } = string.Empty;
    
    // Arrival
    public string ArrivalDate { get; set; } = string.Empty;
    public string ArrivalTime { get; set; } = string.Empty;
    public string ArrivalCity { get; set; } = string.Empty;
    public string ArrivalUtcOffset { get; set; } = string.Empty;
    
    public string Status { get; set; } = string.Empty;
    
    // Prices (in USD)
    public decimal? PriceEconomy { get; set; }
    public decimal? PricePremiumEconomy { get; set; }
    public decimal? PriceBusiness { get; set; }
    public decimal? PriceFirst { get; set; }
    
    // Details (for modal)
    public int DurationMinutes { get; set; }
    public int TotalSeats { get; set; }
    public int AvailableSeats { get; set; }
    public int ReservedSeats { get; set; }
    public int CheckedInPassengers { get; set; }
    public int TotalBookings { get; set; }
    public int ConfirmedBookings { get; set; }
    public int CheckedInBookings { get; set; }
    public int CancelledBookings { get; set; }
}
