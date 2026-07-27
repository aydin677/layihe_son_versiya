using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
using System.Text.Json;

namespace Eiphorus.Application.Services;

/// <summary>
/// Service for automatic flight generation from FlightSchedule templates.
/// Generates bookable flight instances based on schedule rules.
/// </summary>
public class FlightGenerationService : IFlightGenerationService
{
    private readonly IFlightScheduleRepository _scheduleRepository;
    private readonly IFlightRepository _flightRepository;
    private readonly IUnitOfWork _unitOfWork;

    public FlightGenerationService(
        IFlightScheduleRepository scheduleRepository,
        IFlightRepository flightRepository,
        IUnitOfWork unitOfWork)
    {
        _scheduleRepository = scheduleRepository;
        _flightRepository = flightRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<int> GenerateFlightsFromSchedulesAsync(
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default)
    {
        var schedules = await _scheduleRepository.GetActiveSchedulesAsync(cancellationToken);
        
        int totalGenerated = 0;
        foreach (var schedule in schedules)
        {
            totalGenerated += await GenerateFlightsFromScheduleAsync(
                schedule.Id,
                startDate,
                endDate,
                cancellationToken);
        }

        return totalGenerated;
    }

    public async Task<int> GenerateFlightsFromScheduleAsync(
        int scheduleId,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default)
    {
        var schedule = await _scheduleRepository.GetByIdAsync(scheduleId, cancellationToken);
        if (schedule == null || !schedule.IsActive)
            return 0;

        // Parse days of week from JSON
        var daysOfWeek = ParseDaysOfWeek(schedule.DaysOfWeekJson);
        if (daysOfWeek.Count == 0)
            return 0;

        int generated = 0;
        var currentDate = startDate;

        while (currentDate <= endDate && currentDate <= schedule.ValidTo)
        {
            // Skip dates before schedule validity
            if (currentDate < schedule.ValidFrom)
            {
                currentDate = currentDate.AddDays(1);
                continue;
            }

            // Check if flight operates on this day of week (1=Monday, 7=Sunday)
            int dayOfWeek = ((int)currentDate.DayOfWeek == 0) ? 7 : (int)currentDate.DayOfWeek;
            
            if (daysOfWeek.Contains(dayOfWeek))
            {
                // Check if flight already exists for this date
                bool exists = await _flightRepository.FlightExistsForScheduleAndDateAsync(
                    scheduleId,
                    currentDate,
                    cancellationToken);

                if (!exists)
                {
                    // Generate flight
                    var flight = CreateFlightFromSchedule(schedule, currentDate);
                    await _flightRepository.AddAsync(flight, cancellationToken);
                    generated++;
                }
            }

            currentDate = currentDate.AddDays(1);
        }

        if (generated > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return generated;
    }

    public async Task<int> ArchiveCompletedFlightsAsync(
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        
        // Get flights that are past their date but not marked as completed
        var flights = await _flightRepository.FindAsync(
            f => f.FlightDate < today && f.Status != FlightStatus.Completed && f.Status != FlightStatus.Cancelled,
            cancellationToken);

        int archived = 0;
        foreach (var flight in flights)
        {
            flight.Status = FlightStatus.Completed;
            flight.UpdatedAt = DateTime.UtcNow;
            _flightRepository.Update(flight);
            archived++;
        }

        if (archived > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return archived;
    }

    public async Task<int> UpdateFlightStatusesAsync(
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var currentTime = TimeOnly.FromDateTime(now);

        // Get scheduled flights for today
        var flights = await _flightRepository.FindAsync(
            f => f.FlightDate == today && f.Status == FlightStatus.Scheduled,
            cancellationToken);

        int updated = 0;
        foreach (var flight in flights)
        {
            // Check if flight has departed (current time > departure time + 30 minutes)
            if (currentTime > flight.DepartureTime.AddMinutes(30))
            {
                flight.Status = FlightStatus.Departed;
                flight.UpdatedAt = now;
                _flightRepository.Update(flight);
                updated++;
            }
            // Check if it's boarding time (current time > departure time - 45 minutes)
            else if (currentTime > flight.DepartureTime.AddMinutes(-45))
            {
                flight.Status = FlightStatus.Boarding;
                flight.UpdatedAt = now;
                _flightRepository.Update(flight);
                updated++;
            }
        }

        // Mark departed flights as completed if arrival time has passed
        var departedFlights = await _flightRepository.FindAsync(
            f => f.FlightDate == today && f.Status == FlightStatus.Departed,
            cancellationToken);

        foreach (var flight in departedFlights)
        {
            if (currentTime > flight.ArrivalTime.AddMinutes(30))
            {
                flight.Status = FlightStatus.Completed;
                flight.UpdatedAt = now;
                _flightRepository.Update(flight);
                updated++;
            }
        }

        if (updated > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return updated;
    }

    #region Private Helper Methods

    private Flight CreateFlightFromSchedule(FlightSchedule schedule, DateOnly flightDate)
    {
        // Generate flight number with date suffix (e.g., EA201-250726 for 26 July 2025)
        string dateSuffix = flightDate.ToString("ddMMyy");
        string flightNumber = $"{schedule.FlightNumberPrefix}-{dateSuffix}";

        return new Flight
        {
            FlightScheduleId = schedule.Id,
            FlightNumber = flightNumber,
            Airline = schedule.Airline,
            FlightDate = flightDate,
            
            // Route
            RouteFrom = schedule.DepartureAirport.Code,
            RouteTo = schedule.ArrivalAirport.Code,
            DepartureAirportId = schedule.DepartureAirportId,
            ArrivalAirportId = schedule.ArrivalAirportId,
            
            // Schedule
            DepartureTime = schedule.DepartureTime,
            ArrivalTime = schedule.ArrivalTime,
            DurationMinutes = schedule.DurationMinutes,
            
            // Pricing
            PriceCurrency = schedule.PriceCurrency,
            PriceEconomy = schedule.PriceEconomy,
            PricePremiumEconomy = schedule.PricePremiumEconomy,
            PriceBusiness = schedule.PriceBusiness,
            PriceFirst = schedule.PriceFirst,
            
            // Configuration
            TripType = schedule.TripType,
            Stops = schedule.Stops,
            AircraftId = schedule.AircraftId,
            
            // Capacity (will be set from aircraft cabin configuration)
            TotalSeats = CalculateTotalSeats(schedule.Aircraft),
            AvailableSeats = CalculateTotalSeats(schedule.Aircraft),
            
            // Status
            Status = FlightStatus.Scheduled,
            
            // Legacy fields (for backward compatibility)
            OperationStartDate = flightDate,
            OperationEndDate = flightDate,
            DaysOfWeekJson = "[]",
            
            // Audit
            CreatedAt = DateTime.UtcNow
        };
    }

    private int CalculateTotalSeats(Aircraft aircraft)
    {
        // Calculate total seats from aircraft cabin configuration
        if (aircraft.Cabins == null || !aircraft.Cabins.Any())
            return 180; // Default fallback
        
        int total = 0;
        foreach (var cabin in aircraft.Cabins)
        {
            // Parse seat letters to count seats per row
            var seatLetters = ParseSeatLetters(cabin.SeatLettersJson);
            int seatsPerRow = seatLetters.Count;
            total += cabin.Rows * seatsPerRow;
        }
        
        return total > 0 ? total : 180;
    }

    private List<string> ParseSeatLetters(string json)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(json))
                return new List<string>();

            return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
        }
        catch
        {
            return new List<string>();
        }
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
