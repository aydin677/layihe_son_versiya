using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;
using Eiphorus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Infrastructure.Repositories;

/// <summary>
/// IBookingRepository implementasyonu.
/// </summary>
public class BookingRepository : Repository<Booking>, IBookingRepository
{
    public BookingRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<Booking?> GetByReferenceAsync(
        string bookingReference,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Include(b => b.User)
            .Include(b => b.Flight)
                .ThenInclude(f => f.Aircraft)
            .Include(b => b.Flight)
                .ThenInclude(f => f.DepartureAirport)
            .Include(b => b.Flight)
                .ThenInclude(f => f.ArrivalAirport)
            .Include(b => b.Extras)
                .ThenInclude(be => be.ExtraOption)
            .Include(b => b.SeatReservations)
            .FirstOrDefaultAsync(
                b => b.BookingReference == bookingReference,
                cancellationToken
            );

    public async Task<IEnumerable<Booking>> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Include(b => b.User)
            .Include(b => b.Flight)
                .ThenInclude(f => f.Aircraft)
            .Include(b => b.Flight)
                .ThenInclude(f => f.DepartureAirport)
            .Include(b => b.Flight)
                .ThenInclude(f => f.ArrivalAirport)
            .Include(b => b.Flight)
                .ThenInclude(f => f.ReturnDepartureAirport)
            .Include(b => b.Flight)
                .ThenInclude(f => f.ReturnArrivalAirport)
            .Include(b => b.Extras)
                .ThenInclude(be => be.ExtraOption)
            .Include(b => b.SeatReservations)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IEnumerable<Booking>> GetByFlightIdAsync(
        int flightId,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Where(b => b.FlightId == flightId)
            .ToListAsync(cancellationToken);

    public async Task<IEnumerable<Booking>> GetAllWithDetailsAsync(
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Include(b => b.User)
            .Include(b => b.Flight)
            .Include(b => b.SeatReservations)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(cancellationToken);
}
