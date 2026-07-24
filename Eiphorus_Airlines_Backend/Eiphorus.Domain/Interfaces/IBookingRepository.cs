using Eiphorus.Domain.Entities;

namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// Booking'e özgü sorgular için genişletilmiş repository interface'i.
/// </summary>
public interface IBookingRepository : IRepository<Booking>
{
    Task<Booking?> GetByReferenceAsync(string bookingReference, CancellationToken cancellationToken = default);

    Task<IEnumerable<Booking>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
}
