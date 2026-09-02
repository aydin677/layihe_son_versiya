using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
using Eiphorus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Infrastructure.Repositories;

/// <summary>
/// ISeatRepository implementasyonu.
/// </summary>
public class SeatRepository : Repository<Seat>, ISeatRepository
{
    public SeatRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<Seat>> GetSeatsByFlightAndCabinAsync(
        int flightId,
        CabinClass cabinClass,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Where(s => s.FlightId == flightId && s.CabinClass == cabinClass)
            .OrderBy(s => s.Row)
            .ThenBy(s => s.Letter)
            .ToListAsync(cancellationToken);

    public async Task<IEnumerable<Seat>> GetSeatsByFlightAsync(
        int flightId,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Where(s => s.FlightId == flightId)
            .OrderBy(s => s.CabinClass)
            .ThenBy(s => s.Row)
            .ThenBy(s => s.Letter)
            .ToListAsync(cancellationToken);

    public async Task<Seat?> GetSeatByCodeAsync(
        int flightId,
        string seatCode,
        CancellationToken cancellationToken = default)
    {
        // seatCode → "3C" gibi, Row=3 Letter="C"
        var row    = int.Parse(seatCode[..^1]);
        var letter = seatCode[^1..];

        return await _dbSet
            .FirstOrDefaultAsync(
                s => s.FlightId == flightId && s.Row == row && s.Letter == letter,
                cancellationToken
            );
    }

    /// <summary>
    /// Preferred overload — includes CabinClass to avoid ambiguity when the same
    /// seat code (e.g. "1D") exists in multiple cabin classes for the same flight.
    /// </summary>
    public async Task<Seat?> GetSeatByCodeAsync(
        int flightId,
        CabinClass cabinClass,
        string seatCode,
        CancellationToken cancellationToken = default)
    {
        var row    = int.Parse(seatCode[..^1]);
        var letter = seatCode[^1..];

        return await _dbSet
            .FirstOrDefaultAsync(
                s => s.FlightId   == flightId
                  && s.CabinClass == cabinClass
                  && s.Row        == row
                  && s.Letter     == letter,
                cancellationToken
            );
    }

    /// <summary>
    /// Get multiple seats by their codes for price calculation.
    /// </summary>
    public async Task<IEnumerable<Seat>> GetSeatsByCodesAsync(
        int flightId,
        CabinClass cabinClass,
        IEnumerable<string> seatCodes,
        CancellationToken cancellationToken = default)
    {
        var seats = new List<Seat>();
        
        foreach (var seatCode in seatCodes)
        {
            if (string.IsNullOrWhiteSpace(seatCode)) continue;
            
            var row = int.Parse(seatCode[..^1]);
            var letter = seatCode[^1..];

            var seat = await _dbSet
                .FirstOrDefaultAsync(
                    s => s.FlightId   == flightId
                      && s.CabinClass == cabinClass
                      && s.Row        == row
                      && s.Letter     == letter,
                    cancellationToken
                );

            if (seat != null)
            {
                seats.Add(seat);
            }
        }

        return seats;
    }
}
