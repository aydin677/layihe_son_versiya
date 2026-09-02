namespace Eiphorus.Application.DTOs.Admin;

/// <summary>
/// Admin dashboard statistics response.
/// Contains counts and totals for the admin panel dashboard.
/// </summary>
public class AdminDashboardStatsResponse
{
    /// <summary>
    /// Total number of registered users (excluding admin).
    /// </summary>
    public int TotalUsers { get; set; }

    /// <summary>
    /// Total number of flights in the system.
    /// </summary>
    public int TotalFlights { get; set; }

    /// <summary>
    /// Total number of airports in the system.
    /// </summary>
    public int TotalAirports { get; set; }

    /// <summary>
    /// Total number of aircrafts in the system.
    /// </summary>
    public int TotalAircrafts { get; set; }

    /// <summary>
    /// Total number of bookings (all statuses).
    /// </summary>
    public int TotalBookings { get; set; }

    /// <summary>
    /// Total revenue from all confirmed/checked-in bookings.
    /// </summary>
    public decimal TotalRevenue { get; set; }
}
