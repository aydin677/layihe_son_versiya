using System.Text.Json;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
using Eiphorus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Infrastructure.Repositories;

public class FlightRepository : Repository<Flight>, IFlightRepository
{
    public FlightRepository(AppDbContext context) : base(context) { }

    public async Task<IEnumerable<Flight>> SearchFlightsAsync(
        string fromCode,
        string toCode,
        DateOnly departureDate,
        CabinClass cabinClass,
        CancellationToken cancellationToken = default)
    {
        // ISO haftanın günü: Pazartesi=1 … Pazar=7
        int dayOfWeek = departureDate.DayOfWeek == DayOfWeek.Sunday
            ? 7
            : (int)departureDate.DayOfWeek;

        var candidates = await _dbSet
            .Include(f => f.Aircraft)
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .Where(f =>
                f.Status == FlightStatus.Active &&
                f.RouteFrom == fromCode.ToUpperInvariant() &&
                f.RouteTo   == toCode.ToUpperInvariant() &&
                f.OperationStartDate <= departureDate &&
                f.OperationEndDate   >= departureDate)
            .ToListAsync(cancellationToken);

        // DaysOfWeekJson ve fiyat filtresi — in-memory
        return candidates.Where(f =>
        {
            var days = JsonSerializer.Deserialize<List<int>>(f.DaysOfWeekJson) ?? new();
            if (!days.Contains(dayOfWeek)) return false;

            return cabinClass switch
            {
                CabinClass.Economy        => f.PriceEconomy.HasValue,
                CabinClass.PremiumEconomy => f.PricePremiumEconomy.HasValue,
                CabinClass.Business       => f.PriceBusiness.HasValue,
                CabinClass.First          => f.PriceFirst.HasValue,
                _                         => false
            };
        });
    }

    public async Task<Flight?> GetByFlightNumberAsync(
        string flightNumber,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Include(f => f.Aircraft)
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .FirstOrDefaultAsync(f => f.FlightNumber == flightNumber, cancellationToken);

    public override async Task<IEnumerable<Flight>> GetAllAsync(
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Include(f => f.Aircraft)
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .ToListAsync(cancellationToken);

    public override async Task<Flight?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Include(f => f.Aircraft)
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
}
