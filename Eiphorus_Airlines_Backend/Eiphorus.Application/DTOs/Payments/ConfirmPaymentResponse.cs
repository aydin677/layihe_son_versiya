namespace Eiphorus.Application.DTOs.Payments;

/// <summary>
/// Returned after server-side verification of the PaymentIntent.
/// </summary>
public class ConfirmPaymentResponse
{
    /// <summary>True when Stripe reports the intent as "succeeded".</summary>
    public bool Succeeded { get; set; }

    /// <summary>
    /// Machine-readable Stripe decline code or error code.
    /// Null when Succeeded == true.
    /// Examples: "card_declined", "insufficient_funds", "expired_card"
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>Human-readable failure reason. Null when Succeeded == true.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>PaymentIntent ID echoed back for client-side correlation.</summary>
    public string PaymentIntentId { get; set; } = string.Empty;

    /// <summary>
    /// Booking reference generated after successful payment + booking confirmation.
    /// Null when Succeeded == false.
    /// </summary>
    public string? BookingReference { get; set; }
}
