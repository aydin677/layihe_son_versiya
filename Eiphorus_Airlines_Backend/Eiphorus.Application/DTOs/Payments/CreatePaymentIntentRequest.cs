namespace Eiphorus.Application.DTOs.Payments;

/// <summary>
/// Sent by the frontend to initialise a payment session.
/// With the fake gateway the card number is collected upfront so the
/// backend can determine the payment scenario immediately.
/// </summary>
public class CreatePaymentIntentRequest
{
    /// <summary>The booking the payment is for.</summary>
    public int BookingId { get; set; }

    /// <summary>Three-letter ISO currency code (lower-case). Default: "usd".</summary>
    public string Currency { get; set; } = "usd";

    /// <summary>
    /// Card number (digits only, spaces stripped by the frontend).
    /// Used by FakePaymentService to determine the test scenario.
    /// A real payment provider would never accept card numbers here —
    /// this field is ignored when a real gateway is plugged in.
    /// </summary>
    public string? CardNumber { get; set; }
}
