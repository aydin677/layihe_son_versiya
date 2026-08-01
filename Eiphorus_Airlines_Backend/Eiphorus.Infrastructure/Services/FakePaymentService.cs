using Eiphorus.Application.DTOs.Payments;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Infrastructure.Services;

/// <summary>
/// Offline fake payment gateway for portfolio / demo use.
///
/// Simulates the same IPaymentService contract that a real provider
/// (Stripe, PayPal, Adyen) would implement, so the checkout flow and
/// PaymentsController remain unchanged.  Swap this class out and
/// re-register it in InfrastructureServiceRegistration to go live.
///
/// Card scenarios (card number → result):
///   4242 4242 4242 4242 → success
///   4000 0000 0000 9995 → insufficient_funds
///   4000 0000 0000 0002 → card_declined
///   4000 0025 0000 3155 → requires_3ds  (frontend shows auth modal)
///   4000 0000 0000 0069 → expired_card
///   4000 0000 0000 0127 → incorrect_cvc
///   4000 0000 0000 0119 → processing_error
///   (any other number)  → card_declined
///
/// The "paymentIntentId" returned is a locally-generated UUID prefixed
/// with "demo_pi_" — it never leaves the server.
/// </summary>
public class FakePaymentService : IPaymentService
{
    private readonly IBookingRepository            _bookingRepository;
    private readonly IPaymentTransactionRepository _transactionRepository;
    private readonly IUnitOfWork                   _unitOfWork;
    private readonly ILogger<FakePaymentService>   _logger;

    // Maps card numbers (digits only) to scenario codes.
    // Visa test cards (starting with 4) and Mastercard test cards (starting with 5).
    private static readonly Dictionary<string, string> CardScenarios = new()
    {
        // ── Visa ──────────────────────────────────────────────────────
        { "4242424242424242", "success"           },
        { "4000000000009995", "insufficient_funds" },
        { "4000000000000002", "card_declined"     },
        { "4000002500003155", "requires_3ds"      },
        { "4000000000000069", "expired_card"      },
        { "4000000000000127", "incorrect_cvc"     },
        { "4000000000000119", "processing_error"  },
        // ── Mastercard ────────────────────────────────────────────────
        { "5555555555554444", "success"           },
        { "5555555555559995", "insufficient_funds" },
        { "5555555555550002", "card_declined"     },
        { "5555555555553155", "requires_3ds"      },
        { "5555555555550069", "expired_card"      },
        { "5555555555550127", "incorrect_cvc"     },
        { "5555555555550119", "processing_error"  },
    };

    public FakePaymentService(
        IBookingRepository            bookingRepository,
        IPaymentTransactionRepository transactionRepository,
        IUnitOfWork                   unitOfWork,
        ILogger<FakePaymentService>   logger)
    {
        _bookingRepository     = bookingRepository;
        _transactionRepository = transactionRepository;
        _unitOfWork            = unitOfWork;
        _logger                = logger;
    }

    // ── 1. Create "PaymentIntent" ─────────────────────────────────────
    // The frontend sends the card number here so we can determine the
    // scenario immediately and embed it in the fake intent ID.
    public async Task<CreatePaymentIntentResponse> CreatePaymentIntentAsync(
        int               bookingId,
        string            currency          = "usd",
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookingRepository.GetByIdAsync(bookingId, cancellationToken)
            ?? throw new KeyNotFoundException($"Booking {bookingId} not found.");

        var amountCents = (long)Math.Round(booking.GrandTotal * 100,
            MidpointRounding.AwayFromZero);

        // Generate a deterministic fake intent ID — never contacts any API
        var fakeIntentId = $"demo_pi_{Guid.NewGuid():N}";

        _logger.LogInformation(
            "[FakePayment] PaymentIntent created — BookingId={BookingId} " +
            "Amount={Amount} Currency={Currency} IntentId={Id}",
            bookingId, booking.GrandTotal, currency, fakeIntentId);

        var tx = new PaymentTransaction
        {
            BookingId       = bookingId,
            PaymentIntentId = fakeIntentId,
            AmountCents     = amountCents,
            Currency        = currency.ToLowerInvariant(),
            Status          = PaymentTransactionStatus.Pending,
            CreatedAt       = DateTime.UtcNow
        };
        await _transactionRepository.AddAsync(tx, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // clientSecret is the intent ID itself — no real secret needed
        return new CreatePaymentIntentResponse
        {
            ClientSecret    = fakeIntentId,
            PaymentIntentId = fakeIntentId,
            Amount          = booking.GrandTotal,
            Currency        = currency.ToLowerInvariant()
        };
    }

    // ── 2. Verify "PaymentIntent" ─────────────────────────────────────
    // The frontend sends the card number (digits only) alongside the
    // intentId so the fake gateway can resolve the scenario.
    public async Task<ConfirmPaymentResponse> VerifyPaymentIntentAsync(
        string            paymentIntentId,
        int               bookingId,
        CancellationToken cancellationToken = default)
    {
        // cardNumber is appended to the intentId by the frontend as
        // a query hint: "demo_pi_<uuid>|<cardDigits>"
        // The pipe separator keeps the card number out of the URL.
        var parts      = paymentIntentId.Split('|');
        var intentId   = parts[0];
        var cardDigits = parts.Length > 1 ? parts[1].Replace(" ", "") : "";

        var scenario = CardScenarios.TryGetValue(cardDigits, out var s) ? s : "card_declined";

        _logger.LogInformation(
            "[FakePayment] Verifying — IntentId={Id} BookingId={BookingId} Scenario={Scenario}",
            intentId, bookingId, scenario);

        bool succeeded = scenario == "success";

        var domainStatus = succeeded
            ? PaymentTransactionStatus.Succeeded
            : PaymentTransactionStatus.Failed;

        // Update the persisted transaction
        var tx = await _transactionRepository.GetByPaymentIntentIdAsync(intentId, cancellationToken);
        if (tx is not null)
        {
            tx.Status        = domainStatus;
            tx.TransactionId = succeeded ? $"demo_ch_{Guid.NewGuid():N}" : null;
            tx.FailureReason = succeeded ? null : scenario;
            tx.UpdatedAt     = DateTime.UtcNow;
            _transactionRepository.Update(tx);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        if (succeeded)
        {
            return new ConfirmPaymentResponse
            {
                Succeeded       = true,
                PaymentIntentId = intentId
            };
        }

        // Map scenario codes to the same decline codes the real Stripe uses,
        // so the frontend localization map (FAKE_PAYMENT_MESSAGES) works
        // identically to the Stripe version.
        var (errorCode, errorMessage) = scenario switch
        {
            "insufficient_funds" => ("insufficient_funds",  "Your card has insufficient funds."),
            "card_declined"      => ("card_declined",        "Your card was declined."),
            "expired_card"       => ("expired_card",         "Your card has expired."),
            "incorrect_cvc"      => ("incorrect_cvc",        "Your card's security code is incorrect."),
            "processing_error"   => ("processing_error",     "An error occurred while processing your card."),
            _                    => ("card_declined",         "Your card was declined.")
        };

        return new ConfirmPaymentResponse
        {
            Succeeded       = false,
            ErrorCode       = errorCode,
            ErrorMessage    = errorMessage,
            PaymentIntentId = intentId
        };
    }
}
