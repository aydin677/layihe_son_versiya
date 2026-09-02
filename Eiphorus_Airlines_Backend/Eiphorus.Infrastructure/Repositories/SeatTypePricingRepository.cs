using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
using Eiphorus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Infrastructure.Repositories;

public class SeatTypePricingRepository : ISeatTypePricingRepository
{
    private readonly AppDbContext _context;

    public SeatTypePricingRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<SeatTypePricing>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SeatTypePricings
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<SeatTypePricing?> GetBySeatTypeAsync(SeatType seatType, CancellationToken cancellationToken = default)
    {
        return await _context.SeatTypePricings
            .FirstOrDefaultAsync(s => s.SeatType == seatType, cancellationToken);
    }

    public async Task<SeatTypePricing?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.SeatTypePricings
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task UpdateAsync(SeatTypePricing pricing, CancellationToken cancellationToken = default)
    {
        _context.SeatTypePricings.Update(pricing);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
