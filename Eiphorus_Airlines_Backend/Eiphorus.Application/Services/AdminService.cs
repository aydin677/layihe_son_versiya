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
    private readonly IRepository<PaymentTransaction> _paymentTransactionRepository;
    private readonly IRepository<SeatReservation> _seatReservationRepository;

    public AdminService(
        UserManager<AppUser> userManager,
        IBookingRepository bookingRepository,
        IFlightRepository flightRepository,
        IRepository<PaymentTransaction> paymentTransactionRepository,
        IRepository<SeatReservation> seatReservationRepository)
    {
        _userManager = userManager;
        _bookingRepository = bookingRepository;
        _flightRepository = flightRepository;
        _paymentTransactionRepository = paymentTransactionRepository;
        _seatReservationRepository = seatReservationRepository;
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

        // Calculate net revenue from PaymentTransactions
        // Net Revenue = Sum(Succeeded Payments) - Sum(Succeeded Refunds)
        var allTransactions = await _paymentTransactionRepository.GetAllAsync(cancellationToken);
        
        var succeededPayments = allTransactions
            .Where(t => t.Status == PaymentTransactionStatus.Succeeded && 
                       t.TransactionType == PaymentTransactionType.Payment)
            .Sum(t => t.AmountCents);
        
        var succeededRefunds = allTransactions
            .Where(t => t.Status == PaymentTransactionStatus.Succeeded && 
                       t.TransactionType == PaymentTransactionType.Refund)
            .Sum(t => t.AmountCents);
        
        // Convert from cents to dollars
        var totalRevenue = (succeededPayments - succeededRefunds) / 100.0m;

        return new AdminDashboardStatsResponse
        {
            TotalUsers = totalUsers,
            TotalFlights = totalFlights,
            TotalBookings = totalBookings,
            TotalRevenue = totalRevenue
        };
    }

    /// <summary>
    /// Gets all bookings for the admin panel bookings table.
    /// Returns bookings sorted by CreatedAt descending (newest first).
    /// </summary>
    public async Task<List<AdminBookingListItemResponse>> GetAllBookingsAsync(
        CancellationToken cancellationToken = default)
    {
        // Get all bookings with related entities (Flight, User, SeatReservations)
        var bookings = await _bookingRepository.GetAllWithDetailsAsync(cancellationToken);

        var result = new List<AdminBookingListItemResponse>();

        foreach (var booking in bookings)
        {
            // Get owner full name
            string ownerFullName = "-";
            
            if (!string.IsNullOrEmpty(booking.UserId) && booking.User != null)
            {
                ownerFullName = $"{booking.User.FirstName} {booking.User.LastName}";
            }
            else if (booking.SeatReservations != null && booking.SeatReservations.Any())
            {
                // Fallback: use passenger name from first seat reservation
                var firstReservation = booking.SeatReservations.FirstOrDefault();
                if (firstReservation != null && !string.IsNullOrEmpty(firstReservation.PassengerName))
                {
                    ownerFullName = firstReservation.PassengerName;
                }
            }

            // Get flight number from navigation property
            string flightNumber = booking.Flight?.FlightNumber ?? "-";

            result.Add(new AdminBookingListItemResponse
            {
                BookingReference = booking.BookingReference,
                OwnerFullName = ownerFullName,
                PassengerCount = booking.PassengerCount,
                FlightNumber = flightNumber,
                Status = booking.Status.ToString(),
                CreatedAt = booking.CreatedAt
            });
        }

        return result;
    }

    /// <summary>
    /// Gets all users for the admin panel users table.
    /// Excludes the admin account.
    /// </summary>
    public async Task<List<AdminUserListItemResponse>> GetAllUsersAsync(
        CancellationToken cancellationToken = default)
    {
        // Get all users except admin
        var users = await _userManager.Users
            .Where(u => u.ParticipantNumber != "EP-11111111" && u.Email != "eiphorus.airlines@gmail.com")
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync(cancellationToken);

        var result = new List<AdminUserListItemResponse>();

        foreach (var user in users)
        {
            // Determine user status (for now, just use "Registered" - can be enhanced later with online status)
            string status = "Registered";

            result.Add(new AdminUserListItemResponse
            {
                Id = user.Id,
                FullName = $"{user.FirstName} {user.LastName}",
                ParticipantNumber = user.ParticipantNumber,
                Email = user.Email ?? "-",
                PhoneNumber = user.PhoneNumber ?? "-",
                Status = status,
                BirthDate = user.BirthDate != default ? user.BirthDate.ToString("yyyy-MM-dd") : null,
                Gender = user.Gender.ToString(),
                CitizenshipCountryCode = user.CitizenshipCountryCode,
                DocumentType = user.DocumentType.ToString(),
                DocumentNumber = user.DocumentNumber,
                ExpiryDate = user.ExpiryDate != default ? user.ExpiryDate.ToString("yyyy-MM-dd") : null,
                CreatedAt = user.CreatedAt
            });
        }

        return result;
    }

    /// <summary>
    /// Deletes a user account (admin only).
    /// Prevents deletion of admin account.
    /// </summary>
    public async Task DeleteUserAccountAsync(string userId, CancellationToken cancellationToken = default)
    {
        // Find the user
        var user = await _userManager.FindByIdAsync(userId);
        
        if (user == null)
        {
            throw new KeyNotFoundException($"User with ID {userId} not found.");
        }

        // Prevent deletion of admin account
        if (user.ParticipantNumber == "EP-11111111" || user.Email == "eiphorus.airlines@gmail.com")
        {
            throw new InvalidOperationException("Cannot delete the admin account.");
        }

        // Delete the user (this will also delete related data due to cascade delete)
        var result = await _userManager.DeleteAsync(user);
        
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to delete user: {errors}");
        }
    }

    /// <summary>
    /// Gets all flights for the admin panel flights table.
    /// </summary>
    public async Task<List<AdminFlightListItemResponse>> GetAllFlightsAsync(
        CancellationToken cancellationToken = default)
    {
        // Get all flights with related entities
        var flights = await _flightRepository.GetAllAsync(cancellationToken);

        var result = new List<AdminFlightListItemResponse>();

        foreach (var flight in flights)
        {
            // Calculate reserved seats
            int reservedSeats = flight.TotalSeats - flight.AvailableSeats;

            // Get booking statistics
            var flightBookings = await _bookingRepository.GetByFlightIdAsync(flight.Id, cancellationToken);
            var bookingsList = flightBookings.ToList();
            int totalBookings = bookingsList.Count;
            int confirmedBookings = bookingsList.Count(b => b.Status == BookingStatus.Confirmed);
            int checkedInBookings = bookingsList.Count(b => b.Status == BookingStatus.CheckedIn);
            int cancelledBookings = bookingsList.Count(b => b.Status == BookingStatus.Cancelled);

            // Get checked-in passengers count
            var seatReservations = await _seatReservationRepository.GetAllAsync(cancellationToken);
            int checkedInPassengers = seatReservations
                .Count(sr => sr.FlightId == flight.Id && sr.IsCheckedIn);

            // Format departure date and time
            string departureDate = flight.FlightDate.ToString("yyyy-MM-dd");
            string departureTime = flight.DepartureTime.ToString("HH:mm");

            // Calculate arrival date (handle cross-day flights)
            var departureDateTime = flight.FlightDate.ToDateTime(flight.DepartureTime);
            var arrivalDateTime = departureDateTime.AddMinutes(flight.DurationMinutes);
            string arrivalDate = DateOnly.FromDateTime(arrivalDateTime).ToString("yyyy-MM-dd");
            string arrivalTime = TimeOnly.FromDateTime(arrivalDateTime).ToString("HH:mm");

            // Compute UTC offset from TimeZoneId
            string departureUtcOffset = ComputeUtcOffset(flight.DepartureAirport?.TimeZoneId, departureDateTime);
            string arrivalUtcOffset = ComputeUtcOffset(flight.ArrivalAirport?.TimeZoneId, arrivalDateTime);

            // Use English city names (can be enhanced to support multi-language later)
            string departureCity = flight.DepartureAirport?.CityEn ?? "-";
            string arrivalCity = flight.ArrivalAirport?.CityEn ?? "-";

            result.Add(new AdminFlightListItemResponse
            {
                Id = flight.Id,
                FlightNumber = flight.FlightNumber,
                RouteFrom = flight.RouteFrom,
                RouteTo = flight.RouteTo,
                TripType = flight.TripType.ToString(),
                AircraftModel = flight.Aircraft?.Model ?? "-",
                DepartureDate = departureDate,
                DepartureTime = departureTime,
                DepartureCity = departureCity,
                DepartureUtcOffset = departureUtcOffset,
                ArrivalDate = arrivalDate,
                ArrivalTime = arrivalTime,
                ArrivalCity = arrivalCity,
                ArrivalUtcOffset = arrivalUtcOffset,
                Status = flight.Status.ToString(),
                DurationMinutes = flight.DurationMinutes,
                TotalSeats = flight.TotalSeats,
                AvailableSeats = flight.AvailableSeats,
                ReservedSeats = reservedSeats,
                CheckedInPassengers = checkedInPassengers,
                TotalBookings = totalBookings,
                ConfirmedBookings = confirmedBookings,
                CheckedInBookings = checkedInBookings,
                CancelledBookings = cancelledBookings
            });
        }

        return result;
    }

    /// <summary>
    /// Computes UTC offset string from IANA TimeZoneId.
    /// </summary>
    private string ComputeUtcOffset(string? timeZoneId, DateTime dateTime)
    {
        if (string.IsNullOrEmpty(timeZoneId))
            return "UTC+0";

        try
        {
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            var offset = timeZone.GetUtcOffset(dateTime);
            var hours = offset.Hours;
            var sign = hours >= 0 ? "+" : "";
            return $"UTC{sign}{hours}";
        }
        catch
        {
            return "UTC+0";
        }
    }
}
