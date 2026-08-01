using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;
using Eiphorus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Infrastructure.Repositories;

/// <summary>
/// ISeatHoldRepository implementation.
/// Used by SeatService.ReserveSeatAsync to validate and confirm holds
/// during the post-payment reservation flow.
/// </summary>
public class SeatHoldRepository : ISeatHoldRepository
{
    private readonly AppDbContext _db;

    public SeatHoldRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<SeatHold?> GetActiveHoldForSeatAsync(
        int seatId,
        int flightId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _db.SeatHolds
            .FirstOrDefaultAsync(
                h => h.SeatId      == seatId
                  && h.FlightId    == flightId
                  && !h.IsConfirmed
                  && h.ExpiresAtUtc > now,
                cancellationToken);
    }

    public Task ConfirmHoldAsync(
        SeatHold hold,
        CancellationToken cancellationToken = default)
    {
        hold.IsConfirmed = true;
        _db.SeatHolds.Update(hold);
        // Caller is responsible for calling SaveChanges (via IUnitOfWork).
        return Task.CompletedTask;
    }
}
