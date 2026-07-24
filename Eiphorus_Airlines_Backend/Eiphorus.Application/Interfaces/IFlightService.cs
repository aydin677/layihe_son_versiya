using Eiphorus.Application.DTOs.Flights;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Uçuş arama ve listeleme servis contract'ı.
/// </summary>
public interface IFlightService
{
    Task<IEnumerable<FlightResponse>> SearchFlightsAsync(
        FlightSearchRequest request,
        CancellationToken cancellationToken = default);

    Task<FlightResponse?> GetFlightByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IEnumerable<FlightResponse>> GetAllFlightsAsync(CancellationToken cancellationToken = default);
}
