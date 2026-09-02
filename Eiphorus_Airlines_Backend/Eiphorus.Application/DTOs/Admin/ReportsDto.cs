namespace Eiphorus.Application.DTOs.Admin;

/// <summary>
/// Comprehensive admin reports response
/// </summary>
public class AdminReportsResponse
{
    public BookingReportDto BookingReport { get; set; } = new();
    public RevenueReportDto RevenueReport { get; set; } = new();
    public FlightReportDto FlightReport { get; set; } = new();
    public PassengerReportDto PassengerReport { get; set; } = new();
    public AirportReportDto AirportReport { get; set; } = new();
    public AircraftReportDto AircraftReport { get; set; } = new();
    public List<MonthlyRevenueDto> RevenueByMonth { get; set; } = new();
    public List<BookingStatusCountDto> BookingsByStatus { get; set; } = new();
    public List<TopFlightDto> TopFlights { get; set; } = new();
    public List<TopAirportDto> TopAirports { get; set; } = new();
    public DateTime GeneratedAt { get; set; }
}

public class BookingReportDto
{
    public int TotalBookings { get; set; }
    public int ConfirmedBookings { get; set; }
    public int CheckedInBookings { get; set; }
    public int CancelledBookings { get; set; }
    public int PendingBookings { get; set; }
}

public class RevenueReportDto
{
    public decimal TotalIncome { get; set; }
    public decimal TotalRefunds { get; set; }
    public decimal CurrentBalance { get; set; }
}

public class FlightReportDto
{
    public int TotalFlights { get; set; }
    public int ScheduledFlights { get; set; }
    public int InProgressFlights { get; set; }
    public int CompletedFlights { get; set; }
    public int CancelledFlights { get; set; }
    public int DelayedFlights { get; set; }
}

public class PassengerReportDto
{
    public int TotalPassengers { get; set; }
}

public class AirportReportDto
{
    public int TotalAirports { get; set; }
    public int ActiveAirports { get; set; }
    public int InactiveAirports { get; set; }
}

public class AircraftReportDto
{
    public int TotalAircraft { get; set; }
    public int ActiveAircraft { get; set; }
    public int InactiveAircraft { get; set; }
}

public class MonthlyRevenueDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public int BookingCount { get; set; }
}

public class BookingStatusCountDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Percentage { get; set; }
}

public class TopFlightDto
{
    public string FlightNumber { get; set; } = string.Empty;
    public string Route { get; set; } = string.Empty;
    public int BookingCount { get; set; }
    public decimal Revenue { get; set; }
}

public class TopAirportDto
{
    public string AirportCode { get; set; } = string.Empty;
    public string AirportName { get; set; } = string.Empty;
    public int FlightCount { get; set; }
    public int PassengerCount { get; set; }
    public decimal Revenue { get; set; }
}

public class ReportFilterRequest
{
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
}
