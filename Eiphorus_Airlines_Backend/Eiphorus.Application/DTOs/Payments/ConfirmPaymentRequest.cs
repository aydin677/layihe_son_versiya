namespace Eiphorus.Application.DTOs.Payments;

/// <summary>
/// Sent by the frontend to confirm / verify a payment after the user
/// completes any required authentication (e.g. fake 3DS modal).
/// </summary>
public class ConfirmPaymentRequest
{
    /// <summary>Payment intent ID returned from /create-intent.</summary>
    public string PaymentIntentId { get; set; } = string.Empty;

    /// <summary>Booking this payment is attached to.</summary>
    public int BookingId { get; set; }
}
