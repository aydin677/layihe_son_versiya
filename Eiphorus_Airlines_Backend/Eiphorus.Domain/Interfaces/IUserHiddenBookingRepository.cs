using Eiphorus.Domain.Entities;

namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// Repository for managing user-specific hidden bookings.
/// </summary>
public interface IUserHiddenBookingRepository
{
    /// <summary>Marks a booking as hidden for a specific user.</summary>
    Task AddAsync(UserHiddenBooking hiddenBooking, CancellationToken ct = default);

    /// <summary>Gets all booking IDs hidden by a specific user.</summary>
    Task<IEnumerable<int>> GetHiddenBookingIdsForUserAsync(string userId, CancellationToken ct = default);

    /// <summary>Checks if a specific booking is hidden for a user.</summary>
    Task<bool> IsBookingHiddenAsync(string userId, int bookingId, CancellationToken ct = default);

    /// <summary>Removes the hidden status (used when admin deletes the booking).</summary>
    Task RemoveByBookingIdAsync(int bookingId, CancellationToken ct = default);
}
