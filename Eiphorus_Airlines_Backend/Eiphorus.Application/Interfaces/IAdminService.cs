using Eiphorus.Application.DTOs.Admin;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Admin panel service interface.
/// Provides statistics and data access for administrators.
/// </summary>
public interface IAdminService
{
    /// <summary>
    /// Gets dashboard statistics (total users, flights, bookings, revenue).
    /// </summary>
    Task<AdminDashboardStatsResponse> GetDashboardStatsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all bookings for the admin panel bookings table.
    /// Returns bookings sorted by CreatedAt descending (newest first).
    /// </summary>
    Task<List<AdminBookingListItemResponse>> GetAllBookingsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets detailed information about a specific booking for the admin panel details modal.
    /// </summary>
    /// <param name="bookingReference">The booking reference (e.g. BK-202623840).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Detailed booking information or null if not found.</returns>
    Task<AdminBookingDetailResponse?> GetBookingDetailAsync(string bookingReference, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancels a booking as admin (applies same refund rules as customer cancellation).
    /// Uses the existing BookingService cancellation logic without userId validation.
    /// </summary>
    /// <param name="bookingReference">The booking reference (e.g. BK-202623840).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">Booking not found.</exception>
    /// <exception cref="InvalidOperationException">Cancellation not allowed (already cancelled, checked in, or too close to departure).</exception>
    Task CancelBookingAsync(string bookingReference, CancellationToken cancellationToken = default);

    /// <summary>
    /// Permanently deletes a booking as admin.
    /// Handles all booking statuses: Cancelled, Pending/Confirmed, CheckedIn.
    /// - Cancelled bookings: directly deleted without additional cancellation
    /// - Pending/Confirmed: cancelled with refund (current policy), then deleted
    /// - CheckedIn: cancelled with refund (booking's policy snapshot), then deleted
    /// </summary>
    /// <param name="bookingReference">The booking reference (e.g. BK-202623840).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">Booking not found.</exception>
    Task DeleteBookingAsync(string bookingReference, CancellationToken cancellationToken = default);

    /// <summary>
    /// Physically deletes a cancelled booking from the database (permanent deletion).
    /// Only cancelled bookings can be deleted.
    /// </summary>
    /// <param name="bookingReference">Booking reference to permanently delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">Booking not found.</exception>
    /// <exception cref="InvalidOperationException">Booking is not cancelled.</exception>
    Task PermanentlyDeleteBookingAsync(string bookingReference, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all users for the admin panel users table.
    /// Excludes the admin account.
    /// </summary>
    Task<List<AdminUserListItemResponse>> GetAllUsersAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a user account (admin only).
    /// </summary>
    /// <param name="userId">The ID of the user to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">User not found.</exception>
    /// <exception cref="InvalidOperationException">Cannot delete admin account.</exception>
    Task DeleteUserAccountAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all flights for the admin panel flights table.
    /// </summary>
    Task<List<AdminFlightListItemResponse>> GetAllFlightsAsync(string language = "en", CancellationToken cancellationToken = default);

    /// <summary>
    /// Permanently deletes a flight as admin.
    /// - If flight has reservations, handles them first according to their status:
    ///   * Cancelled: permanently deleted
    ///   * Pending/Confirmed: cancelled with refund using current policy, then deleted
    ///   * CheckedIn: cancelled with refund using booking's policy snapshot, then deleted
    /// - After all reservations are handled, deletes the flight itself
    /// </summary>
    /// <param name="flightId">The flight ID to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">Flight not found.</exception>
    Task DeleteFlightAsync(int flightId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all aircrafts for the admin panel aircrafts table.
    /// </summary>
    Task<List<AdminAircraftListItemResponse>> GetAllAircraftsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all airports for the admin panel airports table.
    /// </summary>
    /// <param name="language">Language code (az, en, ru) for localized fields.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<List<AdminAirportListItemResponse>> GetAllAirportsAsync(string language = "en", CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a single airport with all language fields for editing.
    /// </summary>
    /// <param name="id">Airport ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Airport detail with all language fields, or null if not found.</returns>
    Task<AdminAirportDetailResponse?> GetAirportByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new airport.
    /// </summary>
    /// <param name="request">Airport creation data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>ID of the created airport.</returns>
    /// <exception cref="InvalidOperationException">IATA code already exists.</exception>
    Task<int> CreateAirportAsync(CreateAirportRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing airport.
    /// </summary>
    /// <param name="id">Airport ID.</param>
    /// <param name="request">Airport update data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">Airport not found.</exception>
    /// <exception cref="InvalidOperationException">IATA code already exists for another airport.</exception>
    Task UpdateAirportAsync(int id, UpdateAirportRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes an airport.
    /// </summary>
    /// <param name="id">Airport ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">Airport not found.</exception>
    /// <exception cref="InvalidOperationException">Airport is currently in use by flights.</exception>
    Task DeleteAirportAsync(int id, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Generates comprehensive admin reports with optional date filtering.
    /// </summary>
    /// <param name="filter">Optional date range filter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<AdminReportsResponse> GenerateReportsAsync(ReportFilterRequest? filter = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all admin settings (profile, system settings, reservation rules).
    /// </summary>
    /// <param name="adminUserId">The admin user ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<AdminSettingsResponse> GetSettingsAsync(string adminUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates admin profile information.
    /// </summary>
    /// <param name="adminUserId">The admin user ID.</param>
    /// <param name="request">Profile update data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">Admin user not found.</exception>
    /// <exception cref="InvalidOperationException">Email already in use.</exception>
    Task UpdateProfileAsync(string adminUserId, AdminProfileRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if an email is available for the admin user.
    /// </summary>
    Task<bool> IsEmailAvailableAsync(string email, string currentUserId);

    /// <summary>
    /// Checks if a phone number is available for the admin user.
    /// </summary>
    Task<bool> IsPhoneAvailableAsync(string phone, string currentUserId);

    /// <summary>
    /// Changes admin password.
    /// </summary>
    /// <param name="adminUserId">The admin user ID.</param>
    /// <param name="request">Password change data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="KeyNotFoundException">Admin user not found.</exception>
    /// <exception cref="InvalidOperationException">Current password is incorrect.</exception>
    Task ChangePasswordAsync(string adminUserId, ChangePasswordRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates system default settings (language, currency, timezone).
    /// </summary>
    /// <param name="request">System settings data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task UpdateSystemSettingsAsync(SystemSettingsDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates reservation cancellation and refund rules.
    /// </summary>
    /// <param name="request">Reservation rules data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task UpdateReservationRulesAsync(ReservationRulesDto request, CancellationToken cancellationToken = default);
}
