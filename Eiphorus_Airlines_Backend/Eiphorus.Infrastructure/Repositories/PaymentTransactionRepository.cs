using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;
using Eiphorus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Infrastructure.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IPaymentTransactionRepository"/>.
/// Does not call SaveChanges — callers use IUnitOfWork.
/// </summary>
public class PaymentTransactionRepository : IPaymentTransactionRepository
{
    private readonly AppDbContext _db;

    public PaymentTransactionRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(PaymentTransaction transaction, CancellationToken ct = default)
        => await _db.PaymentTransactions.AddAsync(transaction, ct);

    public async Task<PaymentTransaction?> GetByPaymentIntentIdAsync(
        string paymentIntentId, CancellationToken ct = default)
        => await _db.PaymentTransactions
            .FirstOrDefaultAsync(t => t.PaymentIntentId == paymentIntentId, ct);

    public async Task<IEnumerable<PaymentTransaction>> GetByBookingIdAsync(
        int bookingId, CancellationToken ct = default)
        => await _db.PaymentTransactions
            .Where(t => t.BookingId == bookingId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(ct);

    public void Update(PaymentTransaction transaction)
        => _db.PaymentTransactions.Update(transaction);
        
    public void Delete(PaymentTransaction transaction)
        => _db.PaymentTransactions.Remove(transaction);
}
