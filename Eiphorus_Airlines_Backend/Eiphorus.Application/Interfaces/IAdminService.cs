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
}
