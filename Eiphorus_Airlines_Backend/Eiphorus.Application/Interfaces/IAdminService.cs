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
    Task<List<AdminFlightListItemResponse>> GetAllFlightsAsync(CancellationToken cancellationToken = default);
}
