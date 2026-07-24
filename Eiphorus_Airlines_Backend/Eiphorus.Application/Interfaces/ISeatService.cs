using Eiphorus.Application.DTOs.Seats;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Koltuk haritası ve durum sorgulama servis contract'ı.
/// </summary>
public interface ISeatService
{
    /// <summary>
    /// Bir uçuşa ait, belirtilen kabin sınıfındaki tüm koltukları döndürür.
    /// Frontend seat_selection.js koltuk haritasını bu endpoint'ten besleyecek.
    /// </summary>
    Task<IEnumerable<SeatResponse>> GetSeatsByFlightAsync(
        int flightId,
        string cabinClass,
        CancellationToken cancellationToken = default);
}
