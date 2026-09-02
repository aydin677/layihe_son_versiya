using System.Linq.Expressions;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;
using Eiphorus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Infrastructure.Repositories;

/// <summary>
/// Aircraft-specific repository that includes Cabins navigation property.
/// </summary>
public class AircraftRepository : Repository<Aircraft>, IRepository<Aircraft>
{
    public AircraftRepository(AppDbContext context) : base(context)
    {
    }

    public override async Task<Aircraft?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.Cabins)
            .Include(a => a.Flights)
                .ThenInclude(f => f.Bookings)
            .Include(a => a.FlightSchedules)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public override async Task<IEnumerable<Aircraft>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .Include(a => a.Cabins)
            .Include(a => a.Flights)
                .ThenInclude(f => f.Bookings)
            .Include(a => a.FlightSchedules);
            
        var result = await query.ToListAsync(cancellationToken);
        
        // Log what was retrieved
        foreach (var aircraft in result)
        {
            var flightCount = aircraft.Flights?.Count ?? 0;
            Console.WriteLine($"[AircraftRepository.GetAllAsync] Aircraft {aircraft.Model} (ID: {aircraft.Id}) - Flights loaded: {flightCount}");
        }
        
        return result;
    }

    public new async Task<IEnumerable<Aircraft>> FindAsync(
        Expression<Func<Aircraft, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.Cabins)
            .Include(a => a.Flights)
                .ThenInclude(f => f.Bookings)
            .Include(a => a.FlightSchedules)
            .Where(predicate)
            .ToListAsync(cancellationToken);
    }
}
