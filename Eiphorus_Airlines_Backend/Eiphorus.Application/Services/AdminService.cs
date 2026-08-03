using Eiphorus.Application.DTOs.Admin;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Application.Services;

/// <summary>
/// Admin panel service implementation.
/// Provides statistics and data access for administrators.
/// </summary>
public class AdminService : IAdminService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IBookingRepository _bookingRepository;
    private readonly IFlightRepository _flightRepository;

    public AdminService(
        UserManager<AppUser> userManager,
        IBookingRepository bookingRepository,
        IFlightRepository flightRepository)
    {
        _userManager = userManager;
        _bookingRepository = bookingRepository;
        _flightRepository = flightRepository;
    }

    /// <summary>
    /// Gets dashboard statistics from the database.
    /// </summary>
    public async Task<AdminDashboardStatsResponse> GetDashboardStatsAsync(
        CancellationToken cancellationToken = default)
    {
        // Count total users (exclude admin account)
        var totalUsers = await _userManager.Users
            .Where(u => u.ParticipantNumber != "EP-11111111" && u.Email != "eiphorus.airlines@gmail.com")
            .CountAsync(cancellationToken);

        // Count total flights
        var totalFlights = await _flightRepository.GetAllAsync(cancellationToken)
            .ContinueWith(t => t.Result.Count(), cancellationToken);

        // Get all bookings
        var allBookings = await _bookingRepository.GetAllAsync(cancellationToken);
        var totalBookings = allBookings.Count();

        // Calculate total revenue from confirmed and checked-in bookings
        var totalRevenue = allBookings
            .Where(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn)
            .Sum(b => b.GrandTotal);

        return new AdminDashboardStatsResponse
        {
            TotalUsers = totalUsers,
            TotalFlights = totalFlights,
            TotalBookings = totalBookings,
            TotalRevenue = totalRevenue
        };
    }
}
