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
            .Include(b => b.Flight)
                .ThenInclude(f => f.ReturnDepartureAirport)
            .Include(b => b.Flight)
                .ThenInclude(f => f.ReturnArrivalAirport)
            .Include(b => b.Extras)
                .ThenInclude(be => be.ExtraOption)
            .Include(b => b.SeatReservations)
            .Include(b => b.Passengers)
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
            .Include(b => b.Passengers)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IEnumerable<Booking>> GetByFlightIdAsync(
        int flightId,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Include(b => b.SeatReservations)
            .Include(b => b.Flight)
            .Where(b => b.FlightId.HasValue && b.FlightId.Value == flightId)
            .ToListAsync(cancellationToken);

    public async Task<IEnumerable<Booking>> GetAllWithDetailsAsync(
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Include(b => b.User)
            .Include(b => b.Flight)
                .ThenInclude(f => f.DepartureAirport)
            .Include(b => b.Flight)
                .ThenInclude(f => f.ArrivalAirport)
            .Include(b => b.Flight)
                .ThenInclude(f => f.ReturnDepartureAirport)
            .Include(b => b.Flight)
                .ThenInclude(f => f.ReturnArrivalAirport)
            .Include(b => b.SeatReservations)
            .Include(b => b.Passengers)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IEnumerable<Booking>> GetActiveBookingsByUserAndFlightsAsync(
        int userId,
        List<int> flightIds,
        CancellationToken cancellationToken = default)
    {
        if (!flightIds.Any())
            return Enumerable.Empty<Booking>();

        var userIdStr = userId.ToString();
        
        var bookings = await _dbSet
            .Where(b => b.UserId == userIdStr 
                     && b.FlightId.HasValue && flightIds.Contains(b.FlightId.Value)
                     && (b.Status == Domain.Enums.BookingStatus.Pending
                      || b.Status == Domain.Enums.BookingStatus.Confirmed
                      || b.Status == Domain.Enums.BookingStatus.CheckedIn))
            .ToListAsync(cancellationToken);
            
        Console.WriteLine($"[GetActiveBookingsByUserAndFlightsAsync] UserId={userId} (string={userIdStr}), FlightIds={string.Join(",", flightIds)}, Found={bookings.Count}");
        foreach (var b in bookings)
        {
            Console.WriteLine($"  - Booking: {b.BookingReference}, FlightId={b.FlightId}, Status={b.Status}, UserId={b.UserId}");
        }
        
        return bookings;
    }
}
