using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;
using Eiphorus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Infrastructure.Repositories;

public class FlightScheduleRepository : Repository<FlightSchedule>, IFlightScheduleRepository
{
    public FlightScheduleRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<FlightSchedule>> GetActiveSchedulesAsync(
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return await _dbSet
            .Include(fs => fs.Aircraft)
            .Include(fs => fs.DepartureAirport)
            .Include(fs => fs.ArrivalAirport)
            .Where(fs =>
                fs.IsActive &&
                fs.ValidFrom <= today &&
                fs.ValidTo >= today)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<FlightSchedule>> GetSchedulesByRouteAsync(
        int departureAirportId,
        int arrivalAirportId,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(fs => fs.Aircraft)
            .Include(fs => fs.DepartureAirport)
            .Include(fs => fs.ArrivalAirport)
            .Where(fs =>
                fs.IsActive &&
                fs.DepartureAirportId == departureAirportId &&
                fs.ArrivalAirportId == arrivalAirportId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<FlightSchedule>> GetSchedulesForDateAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(fs => fs.Aircraft)
            .Include(fs => fs.DepartureAirport)
            .Include(fs => fs.ArrivalAirport)
            .Where(fs =>
                fs.IsActive &&
                fs.ValidFrom <= date &&
                fs.ValidTo >= date)
            .ToListAsync(cancellationToken);
    }

    public override async Task<FlightSchedule?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(fs => fs.Aircraft)
            .Include(fs => fs.DepartureAirport)
            .Include(fs => fs.ArrivalAirport)
            .FirstOrDefaultAsync(fs => fs.Id == id, cancellationToken);
    }

    public override async Task<IEnumerable<FlightSchedule>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(fs => fs.Aircraft)
            .Include(fs => fs.DepartureAirport)
            .Include(fs => fs.ArrivalAirport)
            .ToListAsync(cancellationToken);
    }
}
