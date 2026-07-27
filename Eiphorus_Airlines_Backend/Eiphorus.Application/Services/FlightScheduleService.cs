using Eiphorus.Application.DTOs.Flights;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;
using System.Text.Json;

namespace Eiphorus.Application.Services;

/// <summary>
/// Service for managing flight schedules (templates).
/// </summary>
public class FlightScheduleService : IFlightScheduleService
{
    private readonly IFlightScheduleRepository _scheduleRepository;
    private readonly IRepository<Airport> _airportRepository;

    public FlightScheduleService(
        IFlightScheduleRepository scheduleRepository,
        IRepository<Airport> airportRepository)
    {
        _scheduleRepository = scheduleRepository;
        _airportRepository = airportRepository;
    }

    public async Task<IEnumerable<FlightScheduleResponse>> GetAllSchedulesAsync(
        CancellationToken cancellationToken = default)
    {
        var schedules = await _scheduleRepository.GetAllAsync(cancellationToken);
        return schedules.Select(MapToResponse);
    }

    public async Task<FlightScheduleResponse?> GetScheduleByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var schedule = await _scheduleRepository.GetByIdAsync(id, cancellationToken);
        return schedule == null ? null : MapToResponse(schedule);
    }

    public async Task<IEnumerable<FlightScheduleResponse>> GetSchedulesByRouteAsync(
        string departureCode,
        string arrivalCode,
        CancellationToken cancellationToken = default)
    {
        // Get all airports to find IDs by codes
        var airports = await _airportRepository.GetAllAsync(cancellationToken);
        
        var departureAirport = airports.FirstOrDefault(a => 
            a.Code.Equals(departureCode, StringComparison.OrdinalIgnoreCase));
        var arrivalAirport = airports.FirstOrDefault(a => 
            a.Code.Equals(arrivalCode, StringComparison.OrdinalIgnoreCase));

        if (departureAirport == null || arrivalAirport == null)
            return Enumerable.Empty<FlightScheduleResponse>();

        // Use repository method with airport IDs
        var schedules = await _scheduleRepository.GetSchedulesByRouteAsync(
            departureAirport.Id,
            arrivalAirport.Id,
            cancellationToken);

        return schedules.Select(MapToResponse);
    }

    #region Private Mapping Methods

    private FlightScheduleResponse MapToResponse(Domain.Entities.FlightSchedule schedule)
    {
        var daysOfWeek = ParseDaysOfWeek(schedule.DaysOfWeekJson);

        return new FlightScheduleResponse
        {
            Id = schedule.Id,
            Airline = schedule.Airline,
            FlightNumberPrefix = schedule.FlightNumberPrefix,

            // Route
            DepartureAirportCode = schedule.DepartureAirport.Code,
            DepartureAirportName = schedule.DepartureAirport.NameEn,
            DepartureCity = schedule.DepartureAirport.CityEn,
            ArrivalAirportCode = schedule.ArrivalAirport.Code,
            ArrivalAirportName = schedule.ArrivalAirport.NameEn,
            ArrivalCity = schedule.ArrivalAirport.CityEn,

            // Schedule
            DepartureTime = schedule.DepartureTime.ToString("HH:mm"),
            ArrivalTime = schedule.ArrivalTime.ToString("HH:mm"),
            DurationMinutes = schedule.DurationMinutes,

            // Operating period
            ValidFrom = schedule.ValidFrom.ToString("yyyy-MM-dd"),
            ValidTo = schedule.ValidTo.ToString("yyyy-MM-dd"),
            DaysOfWeek = daysOfWeek,

            // Aircraft
            AircraftModel = schedule.Aircraft.Model,

            // Pricing
            Prices = new FlightPriceDto
            {
                Currency = schedule.PriceCurrency,
                Economy = schedule.PriceEconomy,
                PremiumEconomy = schedule.PricePremiumEconomy,
                Business = schedule.PriceBusiness,
                First = schedule.PriceFirst
            },

            // Configuration
            TripType = schedule.TripType.ToString(),
            Stops = schedule.Stops,
            IsActive = schedule.IsActive
        };
    }

    private List<int> ParseDaysOfWeek(string json)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(json))
                return new List<int>();

            return JsonSerializer.Deserialize<List<int>>(json) ?? new List<int>();
        }
        catch
        {
            return new List<int>();
        }
    }

    #endregion
}
