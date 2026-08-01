using Eiphorus.Application.DTOs.Payments;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Payment endpoints — backed by FakePaymentService (offline simulator).
///
/// Flow:
///   1. POST /api/payments/create-intent
///      Frontend sends bookingId + cardNumber (digits only).
///      Backend creates a fake PaymentIntent and returns a clientSecret
///      that encodes the card scenario: "demo_pi_<uuid>|<cardDigits>".
///      The 3DS card (4000002500003155) receives scenario "requires_3ds"
///      in the response so the frontend can show its auth modal.
///
///   2. POST /api/payments/confirm
///      Frontend sends back the paymentIntentId after the user completes
///      any required step (approve / cancel on the 3DS modal).
///      Backend decodes the card scenario from the intentId and returns
///      succeeded: true/false with a specific error code.
///
///   3. GET /api/payments/config   [AllowAnonymous]
///      Returns { "provider": "fake", "publishableKey": "" } so the
///      frontend knows which gateway is active.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly IBookingService _bookingService;

    // 3DS test card — frontend must show an auth modal for this card
    private const string ThreeDsCard = "4000002500003155";

    public PaymentsController(
        IPaymentService paymentService,
        IBookingService bookingService)
    {
        _paymentService = paymentService;
        _bookingService = bookingService;
    }

    /// <summary>
    /// Returns provider information for the frontend.
    /// With the fake gateway no publishable key is needed.
    /// GET /api/payments/config
    /// </summary>
    [HttpGet("config")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult GetConfig()
        => Ok(new { provider = "fake", publishableKey = "" });

    /// <summary>
    /// POST /api/payments/create-intent
    /// Body: { "bookingId": 42, "currency": "usd", "cardNumber": "4242424242424242" }
    ///
    /// Returns: { clientSecret, paymentIntentId, amount, currency, requires3ds }
    ///
    /// The clientSecret encodes the card scenario for the verify step:
    ///   "demo_pi_<uuid>|<cardDigits>"
    /// The frontend passes this back unchanged as paymentIntentId.
    /// </summary>
    [HttpPost("create-intent")]
    [ProducesResponseType(typeof(CreatePaymentIntentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateIntent(
        [FromBody] CreatePaymentIntentRequest request,
        CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        try
        {
            var response = await _paymentService.CreatePaymentIntentAsync(
                request.BookingId, request.Currency, ct);

            // Embed the card number into the clientSecret so the verify step
            // can resolve the scenario without a second DB round-trip.
            // Format: "demo_pi_<uuid>|<cardDigits>"
            var cardDigits = (request.CardNumber ?? "").Replace(" ", "");
            response.ClientSecret    = $"{response.ClientSecret}|{cardDigits}";
            response.PaymentIntentId = response.ClientSecret;

            // Tell the frontend whether this card requires 3DS authentication
            var requires3Ds = cardDigits == ThreeDsCard;

            return Ok(new
            {
                response.ClientSecret,
                response.PaymentIntentId,
                response.Amount,
                response.Currency,
                requires3Ds
            });
        }
        catch (KeyNotFoundException ex) { return NotFound(new  { error = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
    }

    /// <summary>
    /// POST /api/payments/confirm
    /// Body: { "paymentIntentId": "demo_pi_<uuid>|<cardDigits>", "bookingId": 42 }
    ///
    /// On success:
    ///   BookingStatus → Confirmed
    ///   Returns { succeeded: true, bookingReference: "BK-xxx" }
    ///
    /// On failure:
    ///   BookingStatus stays Pending
    ///   Returns { succeeded: false, errorCode: "insufficient_funds", ... }
    /// </summary>
    [HttpPost("confirm")]
    [ProducesResponseType(typeof(ConfirmPaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Confirm(
        [FromBody] ConfirmPaymentRequest request,
        CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var verification = await _paymentService.VerifyPaymentIntentAsync(
            request.PaymentIntentId, request.BookingId, ct);

        if (!verification.Succeeded)
            return Ok(verification);   // 200 with succeeded:false — frontend shows error

        // ── Payment verified — mark booking Confirmed ─────────────────
        try
        {
            await _bookingService.ConfirmBookingAsync(request.BookingId, ct);
        }
        catch (KeyNotFoundException ex)  { return NotFound(new  { error = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }

        var booking = await _bookingService.GetBookingByIdAsync(request.BookingId, ct);
        if (booking is not null)
            verification.BookingReference = booking.BookingReference;

        return Ok(verification);
    }
}
