using Eiphorus.Domain.Entities;

namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// Booking'e özgü sorgular için genişletilmiş repository interface'i.
/// </summary>
public interface IBookingRepository : IRepository<Booking>
{
    Task<Booking?> GetByReferenceAsync(string bookingReference, CancellationToken cancellationToken = default);

    Task<IEnumerable<Booking>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all bookings for a specific flight.
    /// </summary>
    Task<IEnumerable<Booking>> GetByFlightIdAsync(int flightId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all bookings with related entities (Flight, User, SeatReservations) for admin panel.
    /// </summary>
    Task<IEnumerable<Booking>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default);
}
