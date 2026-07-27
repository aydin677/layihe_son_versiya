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
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public override async Task<IEnumerable<Aircraft>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.Cabins)
            .ToListAsync(cancellationToken);
    }

    public new async Task<IEnumerable<Aircraft>> FindAsync(
        Expression<Func<Aircraft, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.Cabins)
            .Where(predicate)
            .ToListAsync(cancellationToken);
    }
}
