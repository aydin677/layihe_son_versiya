using Eiphorus.Application.DTOs.Payments;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Payment gateway abstraction.
///
/// Current implementation: FakePaymentService (offline demo simulator).
/// To go live: implement this interface against Stripe / PayPal / Adyen
/// and swap the registration in InfrastructureServiceRegistration.
///
/// Contract:
///  1. CreatePaymentIntentAsync — initialise a payment session; returns a
///     token (clientSecret / intentId) the frontend uses to complete payment.
///  2. VerifyPaymentIntentAsync — server-side check after the frontend
///     reports that authentication / payment is complete.
/// </summary>
public interface IPaymentService
{
    /// <summary>
    /// Create a payment session for the given booking.
    /// Amount is always read from the booking server-side.
    /// </summary>
    Task<CreatePaymentIntentResponse> CreatePaymentIntentAsync(
        int               bookingId,
        string            currency          = "usd",
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verify that the payment has reached a terminal succeeded state.
    /// The paymentIntentId may carry a pipe-delimited card hint for the
    /// fake gateway: "demo_pi_<uuid>|<cardDigits>".
    /// Real gateways ignore everything after the first pipe.
    /// </summary>
    Task<ConfirmPaymentResponse> VerifyPaymentIntentAsync(
        string            paymentIntentId,
        int               bookingId,
        CancellationToken cancellationToken = default);
}
