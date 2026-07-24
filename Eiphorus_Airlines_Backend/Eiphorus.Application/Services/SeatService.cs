using Eiphorus.Application.DTOs.Seats;
using Eiphorus.Application.Interfaces;
using Eiphorus.Application.Mapping;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;

namespace Eiphorus.Application.Services;

/// <summary>
/// Koltuk haritası servis implementasyonu.
/// </summary>
public class SeatService : ISeatService
{
    private readonly ISeatRepository _seatRepository;

    public SeatService(ISeatRepository seatRepository)
    {
        _seatRepository = seatRepository;
    }

    public async Task<IEnumerable<SeatResponse>> GetSeatsByFlightAsync(
        int flightId,
        string cabinClass,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<CabinClass>(
                cabinClass.Replace(" ", ""),
                ignoreCase: true,
                out var cabin))
            throw new ArgumentException($"Invalid cabin class: {cabinClass}");

        var seats = await _seatRepository.GetSeatsByFlightAndCabinAsync(
            flightId, cabin, cancellationToken);

        return seats.Select(s => s.ToResponse());
    }
}
