using Eiphorus.Application.DTOs.Flights;
using Eiphorus.Application.Interfaces;
using Eiphorus.Application.Mapping;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;

namespace Eiphorus.Application.Services;

/// <summary>
/// Uçuş arama ve listeleme servis implementasyonu.
/// </summary>
public class FlightService : IFlightService
{
    private readonly IFlightRepository _flightRepository;

    public FlightService(IFlightRepository flightRepository)
    {
        _flightRepository = flightRepository;
    }

    public async Task<IEnumerable<FlightResponse>> SearchFlightsAsync(
        FlightSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.FromCode) ||
            string.IsNullOrWhiteSpace(request.ToCode))
            throw new ArgumentException("Departure and arrival airport codes are required.");

        if (!Enum.TryParse<CabinClass>(
                request.TravelClass.Replace(" ", ""),
                ignoreCase: true,
                out var cabinClass))
            throw new ArgumentException($"Invalid travel class: {request.TravelClass}");

        var flights = await _flightRepository.SearchFlightsAsync(
            request.FromCode,
            request.ToCode,
            request.DepartureDate,
            cabinClass,
            cancellationToken);

        // Seçilen kabin sınıfına göre birim fiyatı hesapla
        return flights.Select(f =>
        {
            var price = cabinClass switch
            {
                CabinClass.Economy        => f.PriceEconomy ?? 0,
                CabinClass.PremiumEconomy => f.PricePremiumEconomy ?? 0,
                CabinClass.Business       => f.PriceBusiness ?? 0,
                CabinClass.First          => f.PriceFirst ?? 0,
                _                         => 0
            };
            return f.ToResponse(price);
        });
    }

    public async Task<FlightResponse?> GetFlightByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var flight = await _flightRepository.GetByIdAsync(id, cancellationToken);
        return flight?.ToResponse();
    }

    public async Task<IEnumerable<FlightResponse>> GetAllFlightsAsync(
        CancellationToken cancellationToken = default)
    {
        var flights = await _flightRepository.GetAllAsync(cancellationToken);
        return flights.Select(f => f.ToResponse());
    }
}
