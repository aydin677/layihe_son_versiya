# Stripe Test Cards — Eiphorus Airlines

> **Test Mode only.** These cards only work with Stripe test API keys
> (`sk_test_*` / `pk_test_*`). They are rejected by live keys.
>
> Use any:
> - Future expiry date — e.g. **12/34**
> - Any 3-digit CVC — e.g. **123**
> - Any cardholder name — e.g. **Test User**
>
> unless the card description explicitly tests one of those fields.

---

## Payment Flow (how every card is processed)

```
[User clicks "Confirm Payment"]
         │
         ▼
[1] POST /api/bookings          → BookingService.CreateBookingAsync()
         │                        BookingStatus = Pending
         │                        PaymentTransaction not yet created
         ▼
[2] POST /api/payments/create-intent
         │                        Amount read from booking.GrandTotal (never from client)
         │                        Stripe PaymentIntent created (status: requires_payment_method)
         │                        PaymentTransaction row inserted (Status = Pending)
         │                        clientSecret returned to frontend
         ▼
[3] stripe.confirmCardPayment(clientSecret)     ← runs entirely in Stripe iframe
         │                        Card data NEVER reaches the backend
         │                        3DS modal shown if required by the card
         ▼
[4] POST /api/payments/confirm  → StripePaymentService.VerifyPaymentIntentAsync()
         │                        Backend re-fetches the PaymentIntent from Stripe
         │                        (never trusts the client-side result)
         │
         ├── Status = "succeeded"  → PaymentTransaction.Status = Succeeded
         │                           → POST /api/seats/reserve (seats become Reserved)
         │                           → SeatHold.IsConfirmed = true
         │                           → Success card shown
         │
         └── Status ≠ "succeeded"  → PaymentTransaction.Status = Failed
                                      → Booking remains Pending
                                      → SeatHolds expire naturally (after HoldMinutes)
                                      → Seats NOT reserved
                                      → Localized error shown inline
```

---

## Test Cards

### ✅ Successful Payment

| Field       | Value                  |
|-------------|------------------------|
| Card number | `4242 4242 4242 4242`   |
| Expiry      | Any future date (12/34)|
| CVC         | Any 3 digits (123)     |
| Name        | Any name               |

| Outcome                    | Result                        |
|----------------------------|-------------------------------|
| Stripe                     | PaymentIntent → **succeeded** |
| PaymentTransaction.Status  | **Succeeded**                 |
| Booking created?           | ✅ Yes                        |
| Seats reserved?            | ✅ Yes                        |
| SeatHold confirmed?        | ✅ Yes                        |
| Frontend UI                | Success card shown            |

---

### ❌ Card Declined

| Field       | Value                  |
|-------------|------------------------|
| Card number | `4000 0000 0000 0002`  |
| Expiry      | Any future date        |
| CVC         | Any 3 digits           |

| Outcome                    | Result                                    |
|----------------------------|-------------------------------------------|
| Stripe error code          | `card_declined`                           |
| Stripe decline code        | `generic_decline`                         |
| PaymentTransaction.Status  | **Failed**                                |
| Booking created?           | ✅ Yes (Pending — not confirmed)           |
| Seats reserved?            | ❌ No                                     |
| Frontend UI                | Inline error: "Kart rədd edildi." / "Card declined." / "Карта отклонена." |

---

### ❌ Insufficient Funds

| Field       | Value                  |
|-------------|------------------------|
| Card number | `4000 0000 0000 9995`  |
| Expiry      | Any future date        |
| CVC         | Any 3 digits           |

| Outcome                    | Result                                           |
|----------------------------|--------------------------------------------------|
| Stripe error code          | `card_declined`                                  |
| Stripe decline code        | `insufficient_funds`                             |
| PaymentTransaction.Status  | **Failed**                                       |
| Booking created?           | ✅ Yes (Pending)                                 |
| Seats reserved?            | ❌ No                                            |
| Frontend UI                | Inline error: "Balansda vəsait yoxdur." / "Insufficient funds." / "Недостаточно средств." |

---

### 🔐 3D Secure Authentication Required

| Field       | Value                  |
|-------------|------------------------|
| Card number | `4000 0025 0000 3155`  |
| Expiry      | Any future date        |
| CVC         | Any 3 digits           |

| Outcome (user completes 3DS) | Result                       |
|------------------------------|------------------------------|
| Stripe                       | PaymentIntent → **succeeded**|
| PaymentTransaction.Status    | **Succeeded**                |
| Booking created?             | ✅ Yes                       |
| Seats reserved?              | ✅ Yes                       |
| Frontend UI                  | 3DS modal → Success card     |

| Outcome (user cancels 3DS) | Result                        |
|----------------------------|-------------------------------|
| Stripe                     | PaymentIntent → **canceled**  |
| PaymentTransaction.Status  | **Failed**                    |
| Seats reserved?            | ❌ No                         |
| Frontend UI                | Inline error shown            |

---

### ❌ Expired Card

| Field       | Value                  |
|-------------|------------------------|
| Card number | `4000 0000 0000 0069`  |
| Expiry      | Any future date        |
| CVC         | Any 3 digits           |

| Outcome                    | Result                                         |
|----------------------------|------------------------------------------------|
| Stripe error code          | `expired_card`                                 |
| PaymentTransaction.Status  | **Failed**                                     |
| Booking created?           | ✅ Yes (Pending)                               |
| Seats reserved?            | ❌ No                                          |
| Frontend UI                | Inline error: "Kartın müddəti bitib." / "Card expired." / "Срок действия карты истёк." |

---

### ❌ Incorrect CVC

| Field       | Value                  |
|-------------|------------------------|
| Card number | `4000 0000 0000 0127`  |
| Expiry      | Any future date        |
| CVC         | Any 3 digits           |

| Outcome                    | Result                                            |
|----------------------------|---------------------------------------------------|
| Stripe error code          | `incorrect_cvc`                                   |
| PaymentTransaction.Status  | **Failed**                                        |
| Booking created?           | ✅ Yes (Pending)                                  |
| Seats reserved?            | ❌ No                                             |
| Frontend UI                | Inline error: "CVC kodu yanlışdır." / "Incorrect CVC." / "Неверный CVC." |

---

### ❌ Processing Error

| Field       | Value                  |
|-------------|------------------------|
| Card number | `4000 0000 0000 0119`  |
| Expiry      | Any future date        |
| CVC         | Any 3 digits           |

| Outcome                    | Result                                              |
|----------------------------|-----------------------------------------------------|
| Stripe error code          | `card_declined`                                     |
| Stripe decline code        | `processing_error`                                  |
| PaymentTransaction.Status  | **Failed**                                          |
| Booking created?           | ✅ Yes (Pending)                                    |
| Seats reserved?            | ❌ No                                               |
| Frontend UI                | Inline error: "Ödəniş emal edilərkən xəta." / "Processing error." / "Ошибка обработки." |

---

## Stripe Decline Code → Localization Key Map

Implemented in `check_out.js` as `STRIPE_DECLINE_MESSAGES`:

| Stripe decline_code / error.code | Localization key                          |
|----------------------------------|-------------------------------------------|
| `insufficient_funds`             | `stripe_error_insufficient_funds`         |
| `card_declined` / `generic_decline` | `stripe_error_card_declined`           |
| `expired_card`                   | `stripe_error_expired_card`               |
| `incorrect_cvc`                  | `stripe_error_incorrect_cvc`              |
| `processing_error`               | `stripe_error_processing_error`           |
| `do_not_honor`                   | `stripe_error_card_declined`              |
| `lost_card`                      | `stripe_error_card_declined`              |
| `stolen_card`                    | `stripe_error_card_declined`              |
| `authentication_required`        | `stripe_error_authentication_required`    |
| *(fallback)*                     | `check_out_payment_failed`                |

---

## Security notes

- Card numbers, CVV, and expiry dates **never reach the backend**.
- The backend stores only `PaymentIntentId` (pi_xxx) and `TransactionId` (ch_xxx).
- The amount charged is always read from `booking.GrandTotal` in the database — never from the frontend.
- `POST /api/payments/confirm` re-fetches the intent from Stripe server-side before confirming anything.

---

## Environment setup

Add your Stripe **test** keys to `appsettings.json`:

```json
"Stripe": {
  "SecretKey":      "sk_test_YOUR_SECRET_KEY",
  "PublishableKey": "pk_test_YOUR_PUBLISHABLE_KEY"
}
```

Get test keys from: https://dashboard.stripe.com/test/apikeys
