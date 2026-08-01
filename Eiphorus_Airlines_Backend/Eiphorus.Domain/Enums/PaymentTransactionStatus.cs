namespace Eiphorus.Domain.Enums;

/// <summary>
/// Lifecycle states of a Stripe PaymentIntent as tracked in PaymentTransactions.
/// Maps to Stripe's own intent statuses, using our own names for portability.
/// </summary>
public enum PaymentTransactionStatus
{
    /// <summary>PaymentIntent created; awaiting client confirmation.</summary>
    Pending = 0,

    /// <summary>Payment was confirmed and funds captured successfully.</summary>
    Succeeded = 1,

    /// <summary>Payment was declined, timed out, or otherwise failed.</summary>
    Failed = 2,

    /// <summary>Payment was cancelled before confirmation.</summary>
    Cancelled = 3
}
