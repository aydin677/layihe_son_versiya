using Eiphorus.Application.DTOs.Airports;
using Eiphorus.Application.Interfaces;
using Eiphorus.Application.Mapping;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Helpers;
using Eiphorus.Domain.Interfaces;

namespace Eiphorus.Application.Services;

/// <summary>
/// Havalimanı listeleme servis implementasyonu.
/// Supports multilingual responses (az, en, ru).
/// </summary>
public class AirportService : IAirportService
{
    private readonly IRepository<Airport> _airportRepository;
    private readonly IFlightRepository _flightRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AirportService(
        IRepository<Airport> airportRepository,
        IFlightRepository flightRepository,
        IUnitOfWork unitOfWork)
    {
        _airportRepository = airportRepository;
        _flightRepository = flightRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<AirportResponse>> GetAllAirportsAsync(
        string language = "en",
        CancellationToken cancellationToken = default)
    {
        var airports = await _airportRepository.GetAllAsync(cancellationToken);
        
        // Get all flights with navigation properties loaded
        var allFlights = (await _flightRepository.GetAllAsync(cancellationToken)).ToList();
        
        // Update flight statuses based on current time before calculating counts
        await UpdateFlightStatusesForAirportsAsync(allFlights, cancellationToken);
        
        return airports.Select(a => a.ToResponse(language, allFlights));
    }

    public async Task<AirportResponse?> GetAirportByCodeAsync(
        string code,
        string language = "en",
        CancellationToken cancellationToken = default)
    {
        var airports = await _airportRepository.FindAsync(
            a => a.Code == code.ToUpperInvariant(),
            cancellationToken);
        
        var airport = airports.FirstOrDefault();
        if (airport == null) return null;
        
        // Get all flights with navigation properties loaded
        var allFlights = (await _flightRepository.GetAllAsync(cancellationToken)).ToList();
        
        // Update flight statuses based on current time before calculating counts
        await UpdateFlightStatusesForAirportsAsync(allFlights, cancellationToken);
        
        return airport.ToResponse(language, allFlights);
    }

    /// <summary>
    /// Updates flight statuses based on current UTC time.
    /// This is a copy of FlightService.UpdateFlightStatusesAsync to avoid circular dependency.
    /// </summary>
    private async Task UpdateFlightStatusesForAirportsAsync(
        List<Flight> flights,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        bool hasChanges = false;

        foreach (var flight in flights)
        {
            var newStatus = FlightStatusHelper.ComputeFlightStatus(flight, now);

            if (newStatus != flight.Status)
            {
                flight.Status = newStatus;
                _flightRepository.Update(flight);
                hasChanges = true;
            }
        }

        if (hasChanges)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
