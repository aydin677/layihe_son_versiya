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
        TripType tripType,
        CancellationToken cancellationToken = default)
    {
        // Filter by status (only Scheduled and Delayed flights are bookable)
        var bookableStatuses = new[] { FlightStatus.Scheduled, FlightStatus.Delayed };

        // First try to find flights with FlightDate (new dynamic system)
        var dynamicFlights = await _dbSet
            .Include(f => f.Aircraft)
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .Include(f => f.ReturnDepartureAirport)
            .Include(f => f.ReturnArrivalAirport)
            .Where(f =>
                bookableStatuses.Contains(f.Status) &&
                f.TripType == tripType &&
                f.RouteFrom == fromCode.ToUpperInvariant() &&
                f.RouteTo == toCode.ToUpperInvariant() &&
                f.FlightDate == departureDate)
            .ToListAsync(cancellationToken);

        if (dynamicFlights.Any())
        {
            // Filter by cabin class price availability
            return dynamicFlights.Where(f => cabinClass switch
            {
                CabinClass.Economy => f.PriceEconomy.HasValue,
                CabinClass.PremiumEconomy => f.PricePremiumEconomy.HasValue,
                CabinClass.Business => f.PriceBusiness.HasValue,
                CabinClass.First => f.PriceFirst.HasValue,
                _ => false
            });
        }

        // Fallback to legacy flight system (scheduled with date ranges and days of week)
        int dayOfWeek = departureDate.DayOfWeek == DayOfWeek.Sunday
            ? 7
            : (int)departureDate.DayOfWeek;

        var candidates = await _dbSet
            .Include(f => f.Aircraft)
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .Include(f => f.ReturnDepartureAirport)
            .Include(f => f.ReturnArrivalAirport)
            .Where(f =>
                f.Status == FlightStatus.Scheduled &&
                f.TripType == tripType &&
                f.RouteFrom == fromCode.ToUpperInvariant() &&
                f.RouteTo == toCode.ToUpperInvariant() &&
                f.OperationStartDate <= departureDate &&
                f.OperationEndDate >= departureDate)
            .ToListAsync(cancellationToken);

        // DaysOfWeekJson and price filter - in-memory
        return candidates.Where(f =>
        {
            var days = JsonSerializer.Deserialize<List<int>>(f.DaysOfWeekJson) ?? new();
            if (!days.Contains(dayOfWeek)) return false;

            return cabinClass switch
            {
                CabinClass.Economy => f.PriceEconomy.HasValue,
                CabinClass.PremiumEconomy => f.PricePremiumEconomy.HasValue,
                CabinClass.Business => f.PriceBusiness.HasValue,
                CabinClass.First => f.PriceFirst.HasValue,
                _ => false
            };
        });
    }

    public async Task<IEnumerable<Flight>> GetFlightsByDateAndRouteAsync(
        int departureAirportId,
        int arrivalAirportId,
        DateOnly flightDate,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(f => f.Aircraft)
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .Include(f => f.ReturnDepartureAirport)
            .Include(f => f.ReturnArrivalAirport)
            .Where(f =>
                f.FlightDate == flightDate &&
                f.DepartureAirportId == departureAirportId &&
                f.ArrivalAirportId == arrivalAirportId)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> FlightExistsForScheduleAndDateAsync(
        int scheduleId,
        DateOnly flightDate,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AnyAsync(f =>
                f.FlightScheduleId == scheduleId &&
                f.FlightDate == flightDate,
                cancellationToken);
    }

    public async Task<IEnumerable<Flight>> GetFlightsToCompleteAsync(
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        
        return await _dbSet
            .Where(f =>
                f.FlightDate < today &&
                f.Status != FlightStatus.Completed &&
                f.Status != FlightStatus.Cancelled)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Flight>> GetFlightsByStatusAsync(
        FlightStatus status,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(f => f.Aircraft)
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .Include(f => f.ReturnDepartureAirport)
            .Include(f => f.ReturnArrivalAirport)
            .Where(f => f.Status == status)
            .ToListAsync(cancellationToken);
    }

    public async Task<Flight?> GetByFlightNumberAsync(
        string flightNumber,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Include(f => f.Aircraft)
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .Include(f => f.ReturnDepartureAirport)
            .Include(f => f.ReturnArrivalAirport)
            .FirstOrDefaultAsync(f => f.FlightNumber == flightNumber, cancellationToken);

    public override async Task<IEnumerable<Flight>> GetAllAsync(
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Include(f => f.Aircraft)
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .Include(f => f.ReturnDepartureAirport)
            .Include(f => f.ReturnArrivalAirport)
            .ToListAsync(cancellationToken);

    public override async Task<Flight?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
        => await _dbSet
            .Include(f => f.Aircraft)
                .ThenInclude(a => a.Cabins)
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .Include(f => f.ReturnDepartureAirport)
            .Include(f => f.ReturnArrivalAirport)
            .FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
}
