using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// Persistence contract for PaymentTransaction records.
/// Implementations live in Eiphorus.Infrastructure.
/// </summary>
public interface IPaymentTransactionRepository
{
    /// <summary>Add a new transaction row (not yet saved — caller calls SaveChanges).</summary>
    Task AddAsync(PaymentTransaction transaction, CancellationToken ct = default);

    /// <summary>Find by Stripe PaymentIntent ID.</summary>
    Task<PaymentTransaction?> GetByPaymentIntentIdAsync(
        string paymentIntentId, CancellationToken ct = default);

    /// <summary>All transactions for a given booking, newest first.</summary>
    Task<IEnumerable<PaymentTransaction>> GetByBookingIdAsync(
        int bookingId, CancellationToken ct = default);

    /// <summary>Update an existing transaction (not yet saved — caller calls SaveChanges).</summary>
    void Update(PaymentTransaction transaction);
    
    /// <summary>Delete a transaction (not yet saved — caller calls SaveChanges).</summary>
    void Delete(PaymentTransaction transaction);
}
