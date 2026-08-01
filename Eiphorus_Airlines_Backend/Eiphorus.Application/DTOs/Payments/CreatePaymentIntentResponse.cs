namespace Eiphorus.Application.DTOs.Payments;

/// <summary>
/// Returned to the frontend after a Stripe PaymentIntent is created.
/// The clientSecret is passed to Stripe.js to render the payment UI and
/// confirm the intent — the backend never touches the card directly.
/// </summary>
public class CreatePaymentIntentResponse
{
    /// <summary>
    /// Stripe client secret — passed to stripe.confirmCardPayment().
    /// Treat as a short-lived credential; never log or persist it.
    /// </summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>Stripe PaymentIntent ID (pi_xxx). Stored in PaymentTransaction.</summary>
    public string PaymentIntentId { get; set; } = string.Empty;

    /// <summary>Amount in whole currency units (e.g. 120.00 for $120).</summary>
    public decimal Amount { get; set; }

    /// <summary>Three-letter ISO currency code (lower-case). E.g. "usd".</summary>
    public string Currency { get; set; } = "usd";
}
