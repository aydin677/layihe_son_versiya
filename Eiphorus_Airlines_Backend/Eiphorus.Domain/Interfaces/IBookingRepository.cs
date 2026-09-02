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

    /// <summary>
    /// Gets active bookings for a specific user and set of flights.
    /// Used to check if user already has a booking for flights in search results.
    /// Active bookings include: Pending, Confirmed, CheckedIn (excludes Cancelled, Completed).
    /// </summary>
    Task<IEnumerable<Booking>> GetActiveBookingsByUserAndFlightsAsync(
        int userId,
        List<int> flightIds,
        CancellationToken cancellationToken = default);
}
