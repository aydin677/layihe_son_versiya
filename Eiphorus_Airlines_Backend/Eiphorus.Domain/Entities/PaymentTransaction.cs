using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Entities;

/// <summary>
/// Stores a single payment attempt for a booking.
/// Card numbers and CVV are NEVER stored here — only Stripe-issued identifiers.
///
/// Relation: one Booking → many PaymentTransactions
/// (a failed attempt is kept so a second attempt can be made on the same booking).
/// </summary>
public class PaymentTransaction
{
    public int Id { get; set; }

    // ── Booking link ──────────────────────────────────────────────────
    /// <summary>FK to the booking this payment is for.</summary>
    public int    BookingId { get; set; }
    public Booking Booking  { get; set; } = null!;

    // ── Stripe identifiers (no card data ever stored) ─────────────────
    /// <summary>Stripe PaymentIntent ID — pi_xxx format.</summary>
    public string PaymentIntentId { get; set; } = string.Empty;

    /// <summary>
    /// Stripe Charge / BalanceTransaction ID once captured.
    /// Null until the PaymentIntent transitions to succeeded.
    /// </summary>
    public string? TransactionId { get; set; }

    // ── Amount ────────────────────────────────────────────────────────
    /// <summary>Amount in the smallest currency unit (cents for USD).</summary>
    public long    AmountCents { get; set; }

    /// <summary>Three-letter ISO currency code. Default: "usd".</summary>
    public string  Currency    { get; set; } = "usd";

    // ── Status ────────────────────────────────────────────────────────
    public PaymentTransactionStatus Status { get; set; } = PaymentTransactionStatus.Pending;

    /// <summary>
    /// Human-readable failure reason from Stripe (e.g. "card_declined").
    /// Null when Status == Succeeded.
    /// </summary>
    public string? FailureReason { get; set; }

    // ── Timestamps ────────────────────────────────────────────────────
    public DateTime CreatedAt  { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
