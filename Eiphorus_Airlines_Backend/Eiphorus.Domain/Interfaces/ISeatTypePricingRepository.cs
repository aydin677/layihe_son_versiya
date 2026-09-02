using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Interfaces;

public interface ISeatTypePricingRepository
{
    Task<IEnumerable<SeatTypePricing>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<SeatTypePricing?> GetBySeatTypeAsync(SeatType seatType, CancellationToken cancellationToken = default);
    Task<SeatTypePricing?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task UpdateAsync(SeatTypePricing pricing, CancellationToken cancellationToken = default);
}
