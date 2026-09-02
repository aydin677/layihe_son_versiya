using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;
using Eiphorus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Infrastructure.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IUserHiddenBookingRepository"/>.
/// </summary>
public class UserHiddenBookingRepository : IUserHiddenBookingRepository
{
    private readonly AppDbContext _db;

    public UserHiddenBookingRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(UserHiddenBooking hiddenBooking, CancellationToken ct = default)
    {
        await _db.UserHiddenBookings.AddAsync(hiddenBooking, ct);
    }

    public async Task<IEnumerable<int>> GetHiddenBookingIdsForUserAsync(string userId, CancellationToken ct = default)
    {
        return await _db.UserHiddenBookings
            .Where(h => h.UserId == userId)
            .Select(h => h.BookingId)
            .ToListAsync(ct);
    }

    public async Task<bool> IsBookingHiddenAsync(string userId, int bookingId, CancellationToken ct = default)
    {
        return await _db.UserHiddenBookings
            .AnyAsync(h => h.UserId == userId && h.BookingId == bookingId, ct);
    }

    public async Task RemoveByBookingIdAsync(int bookingId, CancellationToken ct = default)
    {
        var records = await _db.UserHiddenBookings
            .Where(h => h.BookingId == bookingId)
            .ToListAsync(ct);
        
        _db.UserHiddenBookings.RemoveRange(records);
    }
}
