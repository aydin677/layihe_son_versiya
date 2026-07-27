using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;
using Eiphorus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Infrastructure.Repositories;

public class SeatReservationRepository : Repository<SeatReservation>, ISeatReservationRepository
{
    public SeatReservationRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<SeatReservation>> GetReservationsByFlightAsync(
        int flightId,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(sr => sr.Seat)
            .Include(sr => sr.Booking)
            .Where(sr => sr.FlightId == flightId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<SeatReservation>> GetReservationsByBookingAsync(
        int bookingId,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(sr => sr.Seat)
            .Include(sr => sr.Flight)
            .Where(sr => sr.BookingId == bookingId)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IsSeatReservedAsync(
        int seatId,
        int flightId,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AnyAsync(sr =>
                sr.SeatId == seatId &&
                sr.FlightId == flightId,
                cancellationToken);
    }

    public async Task<SeatReservation?> GetReservationBySeatAndFlightAsync(
        int seatId,
        int flightId,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(sr => sr.Seat)
            .Include(sr => sr.Booking)
            .FirstOrDefaultAsync(sr =>
                sr.SeatId == seatId &&
                sr.FlightId == flightId,
                cancellationToken);
    }
}
