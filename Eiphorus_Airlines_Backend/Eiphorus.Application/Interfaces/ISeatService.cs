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

    /// <summary>
    /// Get seat availability for a specific flight.
    /// Includes reservation status for each seat.
    /// </summary>
    Task<IEnumerable<SeatAvailabilityResponse>> GetSeatAvailabilityAsync(
        int flightId,
        string? cabinClass = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reserve a seat for a booking.
    /// </summary>
    Task<SeatReservationResponse> ReserveSeatAsync(
        int flightId,
        int bookingId,
        int seatId,
        string? passengerName = null,
        string? userId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if a specific seat is available for reservation.
    /// </summary>
    Task<bool> IsSeatAvailableAsync(
        int seatId,
        int flightId,
        CancellationToken cancellationToken = default);
}
