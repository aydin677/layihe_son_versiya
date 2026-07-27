using Eiphorus.Domain.Entities;

namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// Repository interface for SeatReservation entity.
/// </summary>
public interface ISeatReservationRepository : IRepository<SeatReservation>
{
    /// <summary>
    /// Get all seat reservations for a specific flight.
    /// </summary>
    Task<IEnumerable<SeatReservation>> GetReservationsByFlightAsync(
        int flightId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all seat reservations for a specific booking.
    /// </summary>
    Task<IEnumerable<SeatReservation>> GetReservationsByBookingAsync(
        int bookingId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if a seat is already reserved for a flight.
    /// </summary>
    Task<bool> IsSeatReservedAsync(
        int seatId,
        int flightId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get reservation for a specific seat on a flight.
    /// </summary>
    Task<SeatReservation?> GetReservationBySeatAndFlightAsync(
        int seatId,
        int flightId,
        CancellationToken cancellationToken = default);
}
