/* =========================
   CHECKOUT PAGE
   ─────────────────────────────────────────────────────────────────────
   Source of truth: localStorage "selectedBooking"

   Price calculation rule — always from USD base, never from
   previously converted display values:

     flightUsd   = booking.basePrice × booking.passengers
     seatUsd     = booking.seatExtraTotal
     extrasUsd   = booking.extrasBaseTotal
     totalUsd    = flightUsd + seatUsd + extrasUsd

   CurrencyService converts each USD amount to the selected display
   currency at render time.  The booking object is NOT mutated with
   converted prices.
========================= */


/* =========================
   BACK BUTTON
========================= */
const backButton = document.getElementById("backButton");
if (backButton) {
    backButton.addEventListener("click", e => {
        e.preventDefault();
        history.back();
    });
}


/* =========================
   GUARD — booking must exist
========================= */
const booking = JSON.parse(localStorage.getItem("selectedBooking"));

if (!booking || !booking.flightId) {
    window.location.href = "../flight_booking/flight_booking.html";
    throw new Error("No booking found — redirecting.");
}

// ── Resume the booking session inactivity timer ───────────────────────
if (window.BookingSession) BookingSession.start();


/* =========================
   ELEMENTS
========================= */
const passengerName = document.getElementById("passengerName");
const passengers    = document.getElementById("passengers");

const airline       = document.getElementById("airline");
const flightNumber  = document.getElementById("flightNumber");
const route         = document.getElementById("route");
const aircraft      = document.getElementById("aircraft");
const cabinClass    = document.getElementById("cabinClass");
const seat          = document.getElementById("seat");

const ticketPrice   = document.getElementById("ticketPrice");
const extrasPrice   = document.getElementById("extrasPrice");
const grandTotal    = document.getElementById("grandTotal");

const payButton     = document.getElementById("payButton");

const cardholderName = document.getElementById("cardholderName");


/* =========================
   PAYMENT FIELD HELPERS
   ─────────────────────────────────────────────────────────────────────
   All messages are read from window.translations at the moment they are
   needed — never hardcoded — so they update automatically on language
   switch.

   Allowed cardholder characters:
     Latin A-Z a-z, Azerbaijani Ə ə Ö ö Ü ü Ğ ğ Ç ç Ş ş İ ı,
     Cyrillic А-Я а-я Ёё,
     space, apostrophe, hyphen.
========================= */

/**
 * Unicode letter + space test for cardholder name.
 * \p{L} matches any Unicode alphabetic character — covers Latin, Cyrillic,
 * Arabic, Chinese, Japanese, Korean, Greek, Hebrew, Georgian, and every other
 * script.  Spaces are allowed between name parts.  Nothing else is permitted:
 * no digits, no apostrophes, no hyphens, no punctuation of any kind.
 * The `u` flag is required for Unicode property escapes.
 */
const CARDHOLDER_RE        = /^[\p{L}\s]+$/u;
const CARDHOLDER_STRIP_RE  = /[^\p{L}\s]/gu;   // inverse — used to strip invalid chars

/** Show or clear the error paragraph beneath a payment field. */
function setPayErr(errEl, msgKey) {
    const t   = window.translations || {};
    const msg = msgKey ? (t[msgKey] || msgKey) : "";
    errEl.textContent = msg;
    errEl.style.display = msg ? "block" : "none";
}

// ── Cardholder Name ──────────────────────────────────────────────────
// Allows any Unicode letter (any language) and spaces.
// Numbers, apostrophes, hyphens, dots, commas, symbols — all rejected.
// • Invalid char typed → strip it, show "letters only" message immediately.
// • Value becomes clean → clear the error.
// • Empty field → clear the error (required check happens on submit).
if (cardholderName) {
    cardholderName.addEventListener("input", () => {
        const errEl = document.getElementById("errorCardholderName");
        if (!errEl) return;

        const raw     = cardholderName.value;
        const cleaned = raw.replace(CARDHOLDER_STRIP_RE, "");

        const hadInvalid = raw !== cleaned;

        if (hadInvalid) {
            cardholderName.value = cleaned;
            setPayErr(errEl, "error_cardholder_name_invalid");
        } else if (cleaned && !CARDHOLDER_RE.test(cleaned)) {
            setPayErr(errEl, "error_cardholder_name_invalid");
        } else {
            setPayErr(errEl, null);
        }
    });
}

// ── Card Number ──────────────────────────────────────────────────────
// Digits only, cap at 16, auto-insert spaces every 4 digits.
/* =========================
   FAKE PAYMENT GATEWAY
   ─────────────────────────────────────────────────────────────────────
   Offline simulator — no external service is contacted.

   Card scenarios (card number → outcome):
     4242 4242 4242 4242 → success
     4000 0000 0000 9995 → insufficient_funds
     4000 0000 0000 0002 → card_declined
     4000 0025 0000 3155 → requires_3ds  (fake auth modal shown)
     4000 0000 0000 0069 → expired_card
     4000 0000 0000 0127 → incorrect_cvc
     4000 0000 0000 0119 → processing_error

   Maps decline codes to localization keys (AZ / EN / RU):
========================= */
const FAKE_PAYMENT_MESSAGES = {
    "insufficient_funds":  "stripe_error_insufficient_funds",
    "card_declined":       "stripe_error_card_declined",
    "generic_decline":     "stripe_error_card_declined",
    "expired_card":        "stripe_error_expired_card",
    "incorrect_cvc":       "stripe_error_incorrect_cvc",
    "processing_error":    "stripe_error_processing_error",
};

/**
 * Return a localized message for a decline/error code.
 * Falls back to the generic payment-failed key.
 */
function localizePaymentError(errorCode) {
    const t      = window.translations || {};
    const locKey = FAKE_PAYMENT_MESSAGES[errorCode] || "stripe_error_generic";
    return t[locKey]
        || t["stripe_error_generic"]
        || t["check_out_payment_failed"]
        || "Payment failed. Please try again.";
}

/**
 * Show a payment error in the #paymentError element and re-enable the pay
 * button.  Also logs the raw detail to the console for debugging.
 */
function showPaymentError(message, detail) {
    const errEl = document.getElementById("paymentError");
    if (errEl) {
        errEl.textContent   = message;
        errEl.style.display = "block";
    }
    if (detail) console.warn("[Payment] error detail:", detail);
    const t = window.translations || {};
    payButton.disabled    = false;
    payButton.textContent = t.check_out_pay_button || "Confirm Payment";
}

/** Clear the payment error element. */
function clearPaymentError() {
    const errEl = document.getElementById("paymentError");
    if (errEl) { errEl.textContent = ""; errEl.style.display = "none"; }
}

// ── Live card-input formatting, brand detection, and expiry UX ────────

// Card brand logo paths
const CARD_BRAND_LOGOS = {
    visa:       "../../assets/images/cards/visa.png",
    mastercard: "../../assets/images/cards/mastercard.svg",
};

/**
 * Detect card brand from leading digit(s).
 * Returns "visa", "mastercard", or "" (unknown).
 */
function detectCardBrand(digits) {
    if (!digits) return "";
    if (digits[0] === "4") return "visa";
    if (digits[0] === "5") return "mastercard";
    return "";
}

// Card number — digits only, groups of 4 separated by spaces; live brand detection
const cardNumberEl = document.getElementById("cardNumber");
const cardBrandLogo = document.getElementById("cardBrandLogo");
if (cardNumberEl) {
    cardNumberEl.addEventListener("input", () => {
        const raw       = cardNumberEl.value.replace(/\D/g, "").slice(0, 16);
        const formatted = raw.replace(/(.{4})/g, "$1 ").trim();
        if (cardNumberEl.value !== formatted) cardNumberEl.value = formatted;

        // Update brand logo
        if (cardBrandLogo) {
            const brand = detectCardBrand(raw);
            if (brand && CARD_BRAND_LOGOS[brand]) {
                cardBrandLogo.src     = CARD_BRAND_LOGOS[brand];
                cardBrandLogo.alt     = brand;
                cardBrandLogo.style.display = "block";
            } else {
                cardBrandLogo.src     = "";
                cardBrandLogo.alt     = "";
                cardBrandLogo.style.display = "none";
            }
        }
    });
}

// Expiry — smart MM/YY auto-format:
//   • Digit 1-9 as first character → prepend 0, append /, move cursor after /
//   • Digit 0 as first character → wait for second digit
//   • Two digits 10-12 → append /, move cursor after /
//   • Two digits 00, 13-99 → show error immediately
//   • Backspace through the / gracefully
const cardExpiryEl = document.getElementById("cardExpiry");
if (cardExpiryEl) {
    cardExpiryEl.addEventListener("input", () => {
        const errEl = document.getElementById("errorCardExpiry");
        // Strip everything non-digit except the slash we insert
        const raw = cardExpiryEl.value.replace(/[^\d]/g, "").slice(0, 4);

        if (raw.length === 0) {
            cardExpiryEl.value = "";
            if (errEl) setPayErr(errEl, null);
            return;
        }

        const d1 = parseInt(raw[0], 10);

        // ── First digit only (partial month) ─────────────────────────
        if (raw.length === 1) {
            if (d1 >= 2 && d1 <= 9) {
                // 2–9: auto-complete month as 0x and jump to year
                cardExpiryEl.value = `0${d1}/`;
                // Push cursor to end (after the slash)
                setTimeout(() => cardExpiryEl.setSelectionRange(3, 3), 0);
            } else {
                // 0 or 1: wait for second digit
                cardExpiryEl.value = raw;
            }
            if (errEl) setPayErr(errEl, null);
            return;
        }

        // ── Two month digits ──────────────────────────────────────────
        const mm = parseInt(raw.slice(0, 2), 10);
        if (mm < 1 || mm > 12) {
            // Invalid month: keep only first digit for correction
            cardExpiryEl.value = raw[0];
            if (errEl) setPayErr(errEl, "error_expiry_invalid");
            return;
        }

        if (errEl) setPayErr(errEl, null);

        const monthStr = String(mm).padStart(2, "0");

        if (raw.length === 2) {
            // Month complete — auto-insert slash and position cursor after it
            cardExpiryEl.value = `${monthStr}/`;
            setTimeout(() => cardExpiryEl.setSelectionRange(3, 3), 0);
            return;
        }

        // ── Year digits (raw[2] and optionally raw[3]) ─────────────────
        const yearPart = raw.slice(2, 4);
        cardExpiryEl.value = `${monthStr}/${yearPart}`;

        // ── Validate full date once both year digits are typed ─────────
        // Uses month-precision: card is valid only when it is at least
        // 1 month after the current month and at most 20 years (240 months) ahead.
        if (yearPart.length === 2 && errEl) {
            const yy  = parseInt(yearPart, 10);
            const now = new Date();
            // Expand 2-digit year to full 4-digit year (2000-based)
            const fullYear  = 2000 + yy;
            const cardMonths = fullYear * 12 + mm;               // card date as month index
            const nowMonths  = now.getFullYear() * 12 + (now.getMonth() + 1); // current month index

            let liveKey = null;
            if (cardMonths < nowMonths + 1) {
                // Expired or same as current month — must be at least next month
                liveKey = "error_expiry_invalid";
            } else if (cardMonths > nowMonths + 240) {
                // More than 20 years × 12 months = 240 months into the future
                liveKey = "error_expiry_too_far";
            }
            setPayErr(errEl, liveKey);
            if (liveKey) cardExpiryEl.classList.add("field-error");
            else         cardExpiryEl.classList.remove("field-error");
        }
    });

    cardExpiryEl.addEventListener("keydown", e => {
        // Let Backspace delete the slash along with the digit behind it naturally
        if (e.key === "Backspace" && cardExpiryEl.value.endsWith("/")) {
            e.preventDefault();
            cardExpiryEl.value = cardExpiryEl.value.slice(0, -1);
        }
    });
}

// CVV — digits only, max 3
const cardCvvEl = document.getElementById("cardCvv");
if (cardCvvEl) {
    cardCvvEl.addEventListener("input", () => {
        const raw = cardCvvEl.value.replace(/\D/g, "").slice(0, 3);
        if (cardCvvEl.value !== raw) cardCvvEl.value = raw;
    });
}

/* =========================
   PAYMENT FIELD VALIDATION
   Validates all four card fields before the pay button submits.
========================= */
function validatePaymentFields() {
    const t   = window.translations || {};
    let valid = true;

    const digits = val => (val || "").replace(/\D/g, "");

    // ── Cardholder Name ────────────────────────────────────────────────
    const nameEl  = document.getElementById("cardholderName");
    const nameErr = document.getElementById("errorCardholderName");
    if (nameEl && nameErr) {
        const name = (nameEl.value || "").trim();
        if (!name) {
            setPayErr(nameErr, "error_cardholder_name_required");
            nameEl.classList.add("field-error");
            valid = false;
        } else if (!CARDHOLDER_RE.test(name)) {
            setPayErr(nameErr, "error_cardholder_name_invalid");
            nameEl.classList.add("field-error");
            valid = false;
        } else {
            setPayErr(nameErr, null);
            nameEl.classList.remove("field-error");
        }
    }

    // ── Card Number ────────────────────────────────────────────────────
    const numEl  = document.getElementById("cardNumber");
    const numErr = document.getElementById("errorCardNumber");
    if (numEl && numErr) {
        const d = digits(numEl.value);
        if (d.length !== 16) {
            setPayErr(numErr, "error_card_number_invalid");
            numEl.classList.add("field-error");
            valid = false;
        } else {
            setPayErr(numErr, null);
            numEl.classList.remove("field-error");
        }
    }

    // ── Expiry ─────────────────────────────────────────────────────────
    const expEl  = document.getElementById("cardExpiry");
    const expErr = document.getElementById("errorCardExpiry");
    if (expEl && expErr) {
        const match = /^(\d{2})\/(\d{2})$/.exec((expEl.value || "").trim());
        let expKey  = null;
        if (!match) {
            expKey = "error_expiry_invalid";
        } else {
            const mm = parseInt(match[1], 10);
            const yy = parseInt(match[2], 10);
            // Expand 2-digit year to full year (2000-based) and compare with
            // month-precision to avoid century-wrap issues.
            const fullYear   = 2000 + yy;
            const now        = new Date();
            const cardMonths = fullYear * 12 + mm;
            const nowMonths  = now.getFullYear() * 12 + (now.getMonth() + 1);

            if (mm < 1 || mm > 12) {
                expKey = "error_expiry_invalid";
            } else if (cardMonths < nowMonths + 1) {
                // Card must be valid for at least 1 more month
                expKey = "error_expiry_invalid";
            } else if (cardMonths > nowMonths + 240) {
                // Cannot be more than 20 years (240 months) in the future
                expKey = "error_expiry_too_far";
            }
        }
        if (expKey) {
            setPayErr(expErr, expKey);
            expEl.classList.add("field-error");
            valid = false;
        } else {
            setPayErr(expErr, null);
            expEl.classList.remove("field-error");
        }
    }

    // ── CVV ────────────────────────────────────────────────────────────
    const cvvEl  = document.getElementById("cardCvv");
    const cvvErr = document.getElementById("errorCardCvv");
    if (cvvEl && cvvErr) {
        const d = digits(cvvEl.value);
        if (d.length !== 3) {
            setPayErr(cvvErr, "error_cvv_invalid");
            cvvEl.classList.add("field-error");
            valid = false;
        } else {
            setPayErr(cvvErr, null);
            cvvEl.classList.remove("field-error");
        }
    }

    return valid;
}


/* =========================
   EXTRA TITLE LOCALIZATION
   Same map as extras.js — maps backend ExtraOption.Id → translation key.
   Resolves the localised title for a selected extra option.
   Falls back to option.title (EN backend string) when key not found.
========================= */
const EXTRA_KEY_MAP = {
    1: "extras_bag_0_title",
    2: "extras_bag_20_title",
    3: "extras_bag_32_title",
    4: "extras_meal_standard_title",
    5: "extras_meal_vegetarian_title",
    6: "extras_meal_premium_title",
    7: "extras_assist_none_title",
    8: "extras_assist_wheelchair_title",
    9: "extras_assist_medical_title"
};

function resolveExtraTitle(option) {
    if (!option) return null;
    const key = EXTRA_KEY_MAP[option.id];
    return (key && window.translations?.[key]) || option.title || "—";
}


function fmt(usdAmount) {
    if (window.CurrencyService) return CurrencyService.format(usdAmount);
    return `$${Number(usdAmount).toFixed(2)}`;
}


/* =========================
   PASSENGER DETAILS
   ─────────────────────────────────────────────────────────────────────
   Ticket holder name comes from the backend authenticated user profile
   via GET /api/auth/me — returns firstName and lastName exactly as
   entered during registration (document-accurate spelling).

   Passenger count remains a separate field from booking.passengers.
========================= */
async function loadPassenger() {
    // Passenger count — from booking search criteria, not the profile
    if (passengers) {
        passengers.textContent = booking.passengers || "1";
    }

    // Ticket holder name — from the authenticated user's backend profile
    if (passengerName) {
        const result = await AuthAPI.getMe();
        if (result.ok && result.data) {
            // Display first and last name
            passengerName.textContent =
                `${result.data.firstName} ${result.data.lastName}`.trim();
        } else {
            // Fallback: use fullName cached in localStorage on login
            const cachedUser = Auth.getUser();
            if (cachedUser?.fullName) {
                passengerName.textContent = cachedUser.fullName;
            } else if (cachedUser?.firstName && cachedUser?.lastName) {
                passengerName.textContent = `${cachedUser.firstName} ${cachedUser.lastName}`.trim();
            } else {
                passengerName.textContent = "—";
            }
        }
    }
}


/* =========================
   FLIGHT DETAILS
   All values read directly from selectedBooking flat fields
   (written by flight_booking.js SELECT FLIGHT handler).
   No nested booking.flight object is used.
========================= */
function loadFlight() {
    const t = window.translations;

    // ── Shared helpers ────────────────────────────────────────────────
    const setIfEl = (id, val) => {
        const el = document.getElementById(id);
        if (el) el.textContent = val;
    };
    const showIfEl = (id, visible) => {
        const el = document.getElementById(id);
        if (el) el.style.display = visible ? "" : "none";
    };

    // UTC offset label: "09:00 (UTC+4)"
    const fmtUtc = (offset, tzId) => {
        if (offset === null || offset === undefined) return "";
        const sign = offset >= 0 ? "+" : "";
        const abs  = Math.abs(offset);
        const h    = Math.floor(abs);
        const m    = Math.round((abs - h) * 60);
        const utc  = m > 0
            ? `UTC${sign}${h}:${String(m).padStart(2, "0")}`
            : `UTC${sign}${h}`;
        return ` (${utc})`;
    };

    // Cabin class label map (used for both outbound and return)
    const cabinMap = {
        "Economy":         t?.check_out_economy         || t?.flight_booking_economy         || "Economy",
        "PremiumEconomy": t?.check_out_premium_economy || t?.flight_booking_premium_economy || "Premium Economy",
        "Business":        t?.check_out_business        || t?.flight_booking_business        || "Business",
        "First":           t?.check_out_first           || t?.flight_booking_first_class     || "First Class"
    };

    const isRoundTrip = booking.tripType === "round-trip" && !!booking.returnFlight;

    // ── Outbound flight ───────────────────────────────────────────────
    // Show "OUTBOUND FLIGHT" sub-heading only when a return section also appears.
    showIfEl("checkoutOutboundHeading", isRoundTrip);

    if (airline)      airline.textContent      = booking.airline     || "Eiphorus Airlines";
    if (flightNumber) flightNumber.textContent  = booking.flightNumber || "—";
    if (aircraft)     aircraft.textContent      = booking.aircraftName || "—";
    if (cabinClass)   cabinClass.textContent    = cabinMap[booking.cabinClass] || booking.cabinClass || "—";

    if (route) {
        const from = booking.departureAirport || "—";
        const to   = booking.arrivalAirport   || "—";
        route.textContent = `${from} → ${to}`;
    }

    if (seat) {
        const seats = booking.selectedSeats;
        // selectedSeats is [{seatId,seatCode,cabinClass}]; extract codes for display.
        // Also handles legacy plain-string arrays from old bookings.
        const codes = (seats && seats.length > 0)
            ? seats.map(s => (typeof s === "object" ? s.seatCode : s)).filter(Boolean)
            : [];
        seat.textContent = codes.length > 0
            ? codes.join(", ")
            : (t?.check_out_not_selected || "—");
    }

    setIfEl("checkoutDepDate", booking.flightDate || "—");

    showIfEl("checkoutDepTimeRow", !!booking.departureTime);
    if (booking.departureTime) {
        setIfEl("checkoutDepTime",
            booking.departureTime + fmtUtc(booking.departureUtcOffset, booking.departureTimeZoneId));
    }

    showIfEl("checkoutArrDateRow", !!booking.arrivalDate);
    if (booking.arrivalDate) setIfEl("checkoutArrDate", booking.arrivalDate);

    showIfEl("checkoutArrTimeRow", !!booking.arrivalTime);
    if (booking.arrivalTime) {
        setIfEl("checkoutArrTime",
            booking.arrivalTime + fmtUtc(booking.arrivalUtcOffset, booking.arrivalTimeZoneId));
    }

    // ── Return flight (round-trip only) ───────────────────────────────
    // booking.returnFlight is written by flight_booking.js SELECT FLIGHT when
    // the flight has a returnLeg.  It contains all the same fields as outbound.
    showIfEl("checkoutReturnSection", isRoundTrip);

    if (isRoundTrip) {
        const ret = booking.returnFlight;

        setIfEl("retAirline",      booking.airline || "Eiphorus Airlines");
        setIfEl("retFlightNumber", ret.flightNumber || "—");
        setIfEl("retAircraft",     ret.aircraftName || booking.aircraftName || "—");
        setIfEl("retCabinClass",   cabinMap[ret.cabinClass || booking.cabinClass] || booking.cabinClass || "—");

        // Return flight seat(s) — same selected seats as outbound (round-trip shares one selection)
        const retSeats = booking.selectedSeats;
        const retCodes = (retSeats && retSeats.length > 0)
            ? retSeats.map(s => (typeof s === "object" ? s.seatCode : s)).filter(Boolean)
            : [];
        setIfEl("retSeat", retCodes.length > 0
            ? retCodes.join(", ")
            : (t?.check_out_not_selected || "—"));

        const retFrom = ret.departureAirport || "—";
        const retTo   = ret.arrivalAirport   || "—";
        setIfEl("retRoute", `${retFrom} → ${retTo}`);

        setIfEl("retDepDate", ret.flightDate || "—");

        showIfEl("retDepTimeRow", !!ret.departureTime);
        if (ret.departureTime) {
            setIfEl("retDepTime",
                ret.departureTime + fmtUtc(ret.departureUtcOffset, ret.departureTimeZoneId));
        }

        const retArrDate = ret.arrivalDate || ret.flightDate || "";
        showIfEl("retArrDateRow", !!retArrDate);
        if (retArrDate) setIfEl("retArrDate", retArrDate);

        showIfEl("retArrTimeRow", !!ret.arrivalTime);
        if (ret.arrivalTime) {
            setIfEl("retArrTime",
                ret.arrivalTime + fmtUtc(ret.arrivalUtcOffset, ret.arrivalTimeZoneId));
        }
    }

    // Apply locale-aware uppercase to flight subheadings.
    // language.js sets their textContent via data-lang before loadFlight() runs,
    // so by the time we reach here the text is already the translated string.
    document.querySelectorAll(".checkout-flight-subheading").forEach(el => {
        if (el.textContent) el.textContent = localeUpperCase(el.textContent);
    });
}


/* =========================
   PRICE CALCULATION
   ─────────────────────────────────────────────────────────────────────
   Source amounts — all USD, read from selectedBooking:
     basePrice        per-passenger flight price
     passengers       seat count
     seatExtraTotal   seat-type surcharges (USD)
     extrasBaseTotal  sum of selected extra prices (USD)

   Each line is independently converted to display currency.
   Converted values are NEVER summed — always sum USD first.
========================= */
function loadPrices() {
    const flightBaseUsd = Number(booking.basePrice)       || 0;
    const pax           = parseInt(booking.passengers)    || 1;
    const seatUsd       = Number(booking.seatExtraTotal)  || 0;
    const extrasUsd     = Number(booking.extrasBaseTotal) || 0;

    const flightTotalUsd = flightBaseUsd * pax;
    const grandTotalUsd  = flightTotalUsd + seatUsd + extrasUsd;

    if (ticketPrice) ticketPrice.textContent = fmt(flightTotalUsd);
    
    // Show seat price row only if there's a seat surcharge
    const seatPriceRow = document.getElementById("seatPriceRow");
    const seatPriceEl  = document.getElementById("seatPrice");
    if (seatUsd > 0 && seatPriceRow && seatPriceEl) {
        seatPriceRow.style.display = "";
        seatPriceEl.textContent = fmt(seatUsd);
    } else if (seatPriceRow) {
        seatPriceRow.style.display = "none";
    }
    
    if (extrasPrice) extrasPrice.textContent  = fmt(extrasUsd);
    if (grandTotal)  grandTotal.textContent   = fmt(grandTotalUsd);

    // Keep a USD snapshot on the booking for the payment step.
    // This is reference data only — payment flow must never convert
    // these values; it must always use the USD amounts.
    booking.payment = {
        flightUsd:  flightTotalUsd,
        seatUsd:    seatUsd,
        extrasUsd:  extrasUsd,
        totalUsd:   grandTotalUsd,
        currency:   "USD"
    };

    localStorage.setItem("selectedBooking", JSON.stringify(booking));
}


/* =========================
   BOOKING SUCCESS CARD
   ─────────────────────────────────────────────────────────────────────
   Built entirely from window.translations — no text is hardcoded here.
   Dynamic values (reservation number, flight details, prices) come from
   selectedBooking in localStorage.

   Layout:
     • Image + title + reservation number
     • Outbound flight section (always shown)
     • Return flight section (only for round-trip)
     • Passenger / seat / extras summary
     • Payment breakdown
     • Action buttons
========================= */

/** Format a date string — always returns ISO YYYY-MM-DD format. */
function formatDateDisplay(rawDate) {
    if (!rawDate) return "—";
    try {
        const s = String(rawDate).trim();
        // Already ISO date-only
        if (/^\d{4}-\d{2}-\d{2}$/.test(s)) return s;
        // ISO datetime — take the date part
        return s.slice(0, 10);
    } catch { return String(rawDate); }
}

/** Format duration minutes to localized string using compact format. */
function formatDuration(minutes, t) {
    if (!minutes) return "—";
    const h  = Math.floor(minutes / 60);
    const m  = minutes % 60;
    
    // Use compact format (no spaces) for confirmation card
    const hUnit = t?.check_out_duration_hours || "h";
    const mUnit = t?.check_out_duration_minutes || "m";
    
    if (m > 0) {
        return `${h}${hUnit} ${m}${mUnit}`;
    }
    return `${h}${hUnit}`;
}

/**
 * Locale-aware uppercase conversion.
 * For Azerbaijani (az), uses "az-AZ" locale so that i → İ (not I).
 * For all other languages the standard toUpperCase() behaviour is preserved.
 * CSS text-transform:uppercase cannot be made locale-aware, so uppercasing
 * for design elements is done here in JS instead.
 */
function localeUpperCase(str) {
    const lang = localStorage.getItem("lang") || "en";
    if (lang === "az") return str.toLocaleUpperCase("az-AZ");
    if (lang === "tr") return str.toLocaleUpperCase("tr-TR");
    return str.toUpperCase();
}

/** Format stops to localized string. */
function formatStops(stops, t) {
    const stopCount = stops ?? 0;
    if (stopCount === 0) {
        return t?.check_out_direct_flight || "Direct";
    }
    const stopLabel = stopCount === 1 
        ? (t?.check_out_stops_singular || "stop")
        : (t?.check_out_stops_plural || "stops");
    return `${stopCount} ${stopLabel}`;
}

/** Build one flight section block (outbound or return). */
function buildFlightSection(t, label, f, getCabinLabel) {
    const stops = formatStops(f.stops, t);
    const duration = formatDuration(f.durationMinutes, t);
    const cabin = getCabinLabel ? getCabinLabel(f.cabinClass) : (f.cabinClass || "—");

    // UTC offset helper — "09:00 (UTC+4)" merged inline with time
    const fmtUtc = (offset, tzId) => {
        if (offset === null || offset === undefined) return "";
        const sign = offset >= 0 ? "+" : "";
        const abs  = Math.abs(offset);
        const h    = Math.floor(abs);
        const m    = Math.round((abs - h) * 60);
        const utc  = m > 0
            ? `UTC${sign}${h}:${String(m).padStart(2,"0")}`
            : `UTC${sign}${h}`;
        return ` (${utc})`;
    };

    // Show arrival date always when present
    const showArrDate = !!f.arrivalDate;

    const row = (lbl, val) => val
        ? `<div class="success-row">
               <span>${lbl}</span>
               <strong>${val}</strong>
           </div>`
        : "";

    return `
        <div class="success-section-title">${localeUpperCase(label)}</div>
        ${row(t?.check_out_success_flight_label  || "Flight",          f.flightNumber)}
        ${row(t?.check_out_success_route_label   || "Route",           f.route)}
        ${row(t?.check_out_success_date_label    || "Date",            formatDateDisplay(f.flightDate))}
        ${row(t?.check_out_success_departure_time_label || "Departure",
            f.departureTime ? f.departureTime + fmtUtc(f.departureUtcOffset, f.departureTimeZoneId) : null)}
        ${row(t?.check_out_success_arrival_time_label   || "Arrival",
            f.arrivalTime   ? f.arrivalTime   + fmtUtc(f.arrivalUtcOffset,   f.arrivalTimeZoneId)   : null)}
        ${showArrDate ? row(t?.check_out_success_arrival_date_label || "Arrival Date", formatDateDisplay(f.arrivalDate)) : ""}
        ${row(t?.check_out_success_duration_label       || "Duration", duration)}
        ${row(t?.check_out_success_aircraft_label       || "Aircraft", f.aircraft)}
        ${row(t?.check_out_success_stops_label          || "Stops",    stops)}
        ${row(t?.check_out_success_cabin_label          || "Cabin",    cabin)}
    `.trim();
}

async function showSuccessCard(bookingReference = null) {
    const t = window.translations;

    // ── Load confirmed booking from backend ───────────────────────────
    // After payment success, fetch the actual booking data from the server
    // to display accurate prices that match the database
    let confirmedBooking = null;
    if (bookingReference) {
        try {
            const token = localStorage.getItem("access_token");
            const response = await fetch(`${window.API_BASE_URL}/bookings/${bookingReference}`, {
                method: "GET",
                headers: {
                    "Content-Type": "application/json",
                    "Authorization": `Bearer ${token}`
                }
            });
            
            if (response.ok) {
                confirmedBooking = await response.json();
                console.log("[SuccessCard] Loaded confirmed booking from backend:", confirmedBooking);
                console.log("[Confirmed Booking] Passenger extras:", confirmedBooking.passengerExtras);
                if (confirmedBooking.passengerExtras) {
                    confirmedBooking.passengerExtras.forEach((pax, idx) => {
                        console.log(`[Confirmed Booking] Passenger ${idx}:`, {
                            baggage: pax.baggage,
                            meal: pax.meal,
                            assistance: pax.assistance
                        });
                    });
                }
            } else {
                console.warn("[SuccessCard] Failed to load booking, using localStorage data");
            }
        } catch (error) {
            console.error("[SuccessCard] Error loading confirmed booking:", error);
        }
    }

    // Reservation reference
    let ref = bookingReference || booking.reservationRef;
    if (!ref) {
        const flightNum = booking.flightNumber || "EA001";
        const flightDate = booking.flightDate || new Date().toISOString().split('T')[0];
        const dateStr = flightDate.replace(/-/g, ''); // YYYYMMDD
        const randomCode = Math.random().toString(36).slice(2, 6).toUpperCase();
        ref = `${flightNum}-${dateStr}-${randomCode}`;
    }

    // ── Get passenger name dynamically ────────────────────────────────
    let passengerFullName = "—";
    try {
        const cachedUser = Auth.getUser();
        if (cachedUser?.fullName) {
            passengerFullName = cachedUser.fullName;
        } else if (cachedUser?.firstName && cachedUser?.lastName) {
            passengerFullName = `${cachedUser.firstName} ${cachedUser.lastName}`.trim();
        }
    } catch (e) {
        console.warn("Could not retrieve passenger name:", e);
    }

    // ── Cabin class localization map ──────────────────────────────────
    const getCabinLabel = (cabinClass) => {
        const cabinMap = {
            "Economy":         t?.check_out_economy         || "Economy",
            "PremiumEconomy": t?.check_out_premium_economy || "Premium Economy",
            "Business":        t?.check_out_business        || "Business",
            "First":           t?.check_out_first           || "First Class"
        };
        return cabinMap[cabinClass] || cabinClass || "—";
    };
    
    // ── Outbound flight data (all dynamic) ────────────────────────────
    const outbound = {
        flightNumber:        booking.flightNumber    || "—",
        route:               `${booking.departureAirport || "—"} → ${booking.arrivalAirport || "—"}`,
        flightDate:          booking.flightDate      || "",
        arrivalDate:         booking.arrivalDate     || booking.flightDate || "",
        departureTime:       booking.departureTime   || "—",
        arrivalTime:         booking.arrivalTime     || "—",
        departureUtcOffset:  booking.departureUtcOffset  ?? null,
        arrivalUtcOffset:    booking.arrivalUtcOffset    ?? null,
        departureTimeZoneId: booking.departureTimeZoneId ?? null,
        arrivalTimeZoneId:   booking.arrivalTimeZoneId   ?? null,
        durationMinutes:     booking.durationMinutes || 0,
        aircraft:            booking.aircraftName    || "—",
        stops:               booking.stops           ?? 0,
        cabinClass:          booking.cabinClass      || ""
    };

    // ── Return flight data (round-trip only) ──────────────────────────
    const isRoundTrip = booking.tripType === "round-trip"
                      && booking.returnFlight;
    const ret = isRoundTrip ? {
        flightNumber:        booking.returnFlight.flightNumber    || "—",
        route:               `${booking.returnFlight.departureAirport || "—"} → ${booking.returnFlight.arrivalAirport || "—"}`,
        flightDate:          booking.returnFlight.flightDate      || "",
        arrivalDate:         booking.returnFlight.arrivalDate     || booking.returnFlight.flightDate || "",
        departureTime:       booking.returnFlight.departureTime   || "—",
        arrivalTime:         booking.returnFlight.arrivalTime     || "—",
        departureUtcOffset:  booking.returnFlight.departureUtcOffset  ?? null,
        arrivalUtcOffset:    booking.returnFlight.arrivalUtcOffset    ?? null,
        departureTimeZoneId: booking.returnFlight.departureTimeZoneId ?? null,
        arrivalTimeZoneId:   booking.returnFlight.arrivalTimeZoneId   ?? null,
        durationMinutes:     booking.returnFlight.durationMinutes || 0,
        aircraft:            booking.returnFlight.aircraftName    || "—",
        stops:               booking.returnFlight.stops           ?? 0,
        cabinClass:          booking.returnFlight.cabinClass      || booking.cabinClass
    } : null;

    // ── Passenger cards (dynamic, supports 1–9 passengers) ──────────
    const passengerCount = parseInt(booking.passengers) || 1;
    const passengersData = booking.passengers_data || [];

    // Build per-passenger seat lookup: index → {seatCode, cabinClass}
    const seatByPassenger = {};
    const selectedSeats   = booking.selectedSeats || [];
    selectedSeats.forEach((s, i) => {
        seatByPassenger[i] = typeof s === "object"
            ? { seatCode: s.seatCode, cabinClass: s.cabinClass || booking.cabinClass || "" }
            : { seatCode: s, cabinClass: booking.cabinClass || "" };
    });

    // Build per-passenger extras lookup: index → {baggage[], meal, assistance}
    // Use confirmed booking data when available (authoritative backend response)
    const extrasByPassenger = {};
    const extrasSource = confirmedBooking?.passengerExtras || booking.passengerExtras;
    
    console.log('[Passenger Extras Source]', confirmedBooking ? 'Using confirmedBooking.passengerExtras' : 'Using booking.passengerExtras');
    
    if (Array.isArray(extrasSource)) {
        extrasSource.forEach(pax => {
            const idx = pax.passengerIndex ?? 0;
            console.log(`[Passenger ${idx} Extras]`, {
                baggage: pax.baggage,
                baggageLength: Array.isArray(pax.baggage) ? pax.baggage.length : 'not array',
                meal: pax.meal,
                assistance: pax.assistance
            });
            
            extrasByPassenger[idx] = {
                baggage: Array.isArray(pax.baggage)
                    ? pax.baggage
                    : pax.baggage ? [pax.baggage] : [],
                meal:       pax.meal       || null,
                assistance: pax.assistance || null
            };
        });
    }

    const passengerCardsHTML = Array.from({ length: passengerCount }, (_, i) => {
        const pd         = passengersData[i] || {};
        const firstName  = pd.firstName  || "";
        const lastName   = pd.lastName   || "";
        const fullName   = [firstName, lastName].filter(Boolean).join(" ") || "—";
        const seatInfo   = seatByPassenger[i];
        const seatText   = seatInfo?.seatCode || "—";
        const cabinText  = seatInfo?.cabinClass
            ? getCabinLabel(seatInfo.cabinClass)
            : "";
        const ex         = extrasByPassenger[i] || { baggage: [], meal: null, assistance: null };

        console.log(`[Passenger ${i + 1} Card] ex.baggage:`, ex.baggage);
        
        // Group baggage by ID to show quantity
        const baggageMap = new Map();
        ex.baggage.forEach(b => {
            console.log(`[Passenger ${i + 1}] Processing baggage item:`, { id: b.id, title: b.title });
            const key = `${b.id}-${b.title}`;
            if (baggageMap.has(key)) {
                const existing = baggageMap.get(key);
                existing.qty++;
                console.log(`[Passenger ${i + 1}] Incremented quantity for "${b.title}" to ${existing.qty}`);
            } else {
                baggageMap.set(key, { ...b, qty: 1 });
                console.log(`[Passenger ${i + 1}] Added new baggage "${b.title}" with qty=1`);
            }
        });
        
        console.log(`[Passenger ${i + 1}] Final baggageMap:`, Array.from(baggageMap.values()));
        
        const baggageRows = Array.from(baggageMap.values()).map(b => {
            const title = resolveExtraTitle(b) || b?.title;
            const qtyStr = b.qty > 1 ? ` ×${b.qty}` : "";
            console.log(`[Passenger ${i + 1}] Rendering baggage: "${title}${qtyStr}"`);
            return title ? `<div class="success-pax-extra-item">
                <span class="success-extra-type">${t?.check_out_success_baggage_label || "Baggage"}:</span>
                <span>${title}${qtyStr}</span>
            </div>` : "";
        }).join("");

        const mealRow = (() => {
            if (!ex.meal) return "";
            const title = resolveExtraTitle(ex.meal) || ex.meal?.title;
            return title ? `<div class="success-pax-extra-item">
                <span class="success-extra-type">${t?.check_out_success_meal_label || "Meal"}:</span>
                <span>${title}</span>
            </div>` : "";
        })();

        const assistanceRow = (() => {
            if (!ex.assistance) return "";
            const title = resolveExtraTitle(ex.assistance) || ex.assistance?.title;
            return title ? `<div class="success-pax-extra-item">
                <span class="success-extra-type">${t?.check_out_success_assistance_label || "Assistance"}:</span>
                <span>${title}</span>
            </div>` : "";
        })();

        const extrasBlock = [baggageRows, mealRow, assistanceRow].filter(Boolean).join("");

        return `<div class="success-passenger-card">
            <div class="success-pax-header">
                <span class="success-pax-number">${t?.check_out_success_passenger_label || "Passenger"} ${i + 1}</span>
                <span class="success-pax-name">${fullName}</span>
            </div>
            <div class="success-pax-detail">
                <span class="success-pax-label">${t?.check_out_success_seat_label || "Seat"}:</span>
                <span class="success-pax-value">${seatText}${cabinText ? ` (${cabinText})` : ""}</span>
            </div>
            ${extrasBlock ? `<div class="success-pax-extras">${extrasBlock}</div>` : ""}
        </div>`;
    }).join("");

    // ── Prices: Use backend confirmed booking data if available ───────
    //
    // When confirmedBooking is loaded from the backend, use its stored totals.
    // These are the authoritative values that match what was stored in the database.
    // Otherwise, fall back to localStorage booking.payment for backward compatibility.
    //
    const flightUsd = confirmedBooking 
        ? Number(confirmedBooking.ticketPrice ?? 0)
        : (Number(booking.payment?.flightUsd ?? 0) || (Number(booking.basePrice || 0) * passengerCount));
    
    const seatUsd = confirmedBooking
        ? Number(confirmedBooking.seatExtraTotal ?? 0)
        : Number(booking.payment?.seatUsd ?? booking.seatExtraTotal ?? 0);
    
    const extrasUsd = confirmedBooking
        ? Number(confirmedBooking.extrasTotal ?? 0)
        : Number(booking.payment?.extrasUsd ?? booking.extrasBaseTotal ?? 0);
    
    const totalUsd = confirmedBooking
        ? Number(confirmedBooking.grandTotal ?? 0)
        : (Number(booking.payment?.totalUsd ?? 0) || (flightUsd + seatUsd + extrasUsd));

    // ── Per-seat rows ────────────────────────────────────────────────
    // selectedSeats[i] = { seatId, seatCode, cabinClass }.
    // The seat surcharge total is in seatUsd.
    // Display: distribute seatUsd evenly across all selected seats so that
    // each row shows a real price and the rows sum to the authoritative seatUsd.
    // When only one seat is selected the row shows seatUsd exactly.
    const seatCount       = selectedSeats.length || 1;
    const perSeatUsd      = seatUsd > 0 ? Math.round((seatUsd / seatCount) * 100) / 100 : 0;
    const seatRowsHTML = selectedSeats.map((s, idx) => {
        const code  = typeof s === "object" ? s.seatCode   : s;
        const cabin = typeof s === "object" ? s.cabinClass : booking.cabinClass || "";
        // Last seat absorbs any rounding remainder so rows always sum to seatUsd
        const rowPrice = (idx === selectedSeats.length - 1)
            ? Math.round((seatUsd - perSeatUsd * (seatCount - 1)) * 100) / 100
            : perSeatUsd;
        return `<div class="success-breakdown-item">
            <span>${code}${cabin ? ` (${getCabinLabel(cabin)})` : ""}</span>
            <span data-success-price data-usd="${rowPrice}">${fmt(rowPrice)}</span>
        </div>`;
    }).join("");

    // ── Per-extra rows: Aggregate identical extras across all passengers ──────
    // Group identical extras by their ID+title to show combined quantities
    const extrasMap = new Map();
    
    if (confirmedBooking && Array.isArray(confirmedBooking.passengerExtras)) {
        // Use backend data (authoritative)
        confirmedBooking.passengerExtras.forEach(pax => {
            // Baggage: array of items (each with id, title, price)
            if (Array.isArray(pax.baggage)) {
                pax.baggage.forEach(bag => {
                    const title = resolveExtraTitle(bag) || bag.title;
                    const price = Number(bag.price ?? 0);
                    if (title && price > 0) {
                        const key = `baggage-${bag.id}-${title}`;
                        if (extrasMap.has(key)) {
                            const existing = extrasMap.get(key);
                            existing.qty++;
                            existing.lineTotal = existing.unitPrice * existing.qty;
                        } else {
                            extrasMap.set(key, {
                                id: bag.id,
                                title,
                                qty: 1,
                                unitPrice: price,
                                lineTotal: price,
                                type: t?.check_out_success_baggage_label || "Baggage"
                            });
                        }
                    }
                });
            }
            // Meal: single object
            if (pax.meal) {
                const title = resolveExtraTitle(pax.meal) || pax.meal.title;
                const price = Number(pax.meal.price ?? 0);
                if (title && price > 0) {
                    const key = `meal-${pax.meal.id}-${title}`;
                    if (extrasMap.has(key)) {
                        const existing = extrasMap.get(key);
                        existing.qty++;
                        existing.lineTotal = existing.unitPrice * existing.qty;
                    } else {
                        extrasMap.set(key, {
                            id: pax.meal.id,
                            title,
                            qty: 1,
                            unitPrice: price,
                            lineTotal: price,
                            type: t?.check_out_success_meal_label || "Meal"
                        });
                    }
                }
            }
            // Assistance: single object
            if (pax.assistance) {
                const title = resolveExtraTitle(pax.assistance) || pax.assistance.title;
                const price = Number(pax.assistance.price ?? 0);
                if (title && price > 0) {
                    const key = `assistance-${pax.assistance.id}-${title}`;
                    if (extrasMap.has(key)) {
                        const existing = extrasMap.get(key);
                        existing.qty++;
                        existing.lineTotal = existing.unitPrice * existing.qty;
                    } else {
                        extrasMap.set(key, {
                            id: pax.assistance.id,
                            title,
                            qty: 1,
                            unitPrice: price,
                            lineTotal: price,
                            type: t?.check_out_success_assistance_label || "Assistance"
                        });
                    }
                }
            }
        });
    } else if (Array.isArray(booking.passengerExtras)) {
        // Fallback: use local state (before payment confirmation)
        booking.passengerExtras.forEach(pax => {
            // Baggage: can be array or single object with quantity
            const bags = Array.isArray(pax.baggage) ? pax.baggage : (pax.baggage ? [pax.baggage] : []);
            bags.forEach(bag => {
                const title = resolveExtraTitle(bag) || bag.title;
                const unitPrice = Number(bag.price ?? 0);
                const itemQty = Number(bag.quantity ?? 1);
                
                if (title && unitPrice > 0) {
                    const key = `baggage-${bag.id}-${title}`;
                    if (extrasMap.has(key)) {
                        const existing = extrasMap.get(key);
                        existing.qty += itemQty;
                        existing.lineTotal = existing.unitPrice * existing.qty;
                    } else {
                        extrasMap.set(key, {
                            id: bag.id,
                            title,
                            qty: itemQty,
                            unitPrice,
                            lineTotal: unitPrice * itemQty,
                            type: t?.check_out_success_baggage_label || "Baggage"
                        });
                    }
                }
            });
            
            // Meal: no quantity
            if (pax.meal && Number(pax.meal.price ?? 0) > 0) {
                const title = resolveExtraTitle(pax.meal) || pax.meal.title;
                const price = Number(pax.meal.price ?? 0);
                if (title) {
                    const key = `meal-${pax.meal.id}-${title}`;
                    if (extrasMap.has(key)) {
                        const existing = extrasMap.get(key);
                        existing.qty++;
                        existing.lineTotal = existing.unitPrice * existing.qty;
                    } else {
                        extrasMap.set(key, {
                            id: pax.meal.id,
                            title,
                            qty: 1,
                            unitPrice: price,
                            lineTotal: price,
                            type: t?.check_out_success_meal_label || "Meal"
                        });
                    }
                }
            }
            
            // Assistance: no quantity
            if (pax.assistance && Number(pax.assistance.price ?? 0) > 0) {
                const title = resolveExtraTitle(pax.assistance) || pax.assistance.title;
                const price = Number(pax.assistance.price ?? 0);
                if (title) {
                    const key = `assistance-${pax.assistance.id}-${title}`;
                    if (extrasMap.has(key)) {
                        const existing = extrasMap.get(key);
                        existing.qty++;
                        existing.lineTotal = existing.unitPrice * existing.qty;
                    } else {
                        extrasMap.set(key, {
                            id: pax.assistance.id,
                            title,
                            qty: 1,
                            unitPrice: price,
                            lineTotal: price,
                            type: t?.check_out_success_assistance_label || "Assistance"
                        });
                    }
                }
            }
        });
    }
    
    // Convert map to array
    const extraRows = Array.from(extrasMap.values());

    // Sum from rows — used only for the consistency check
    const extrasFromRows = extraRows.reduce((s, r) => s + r.lineTotal, 0);

    const extraRowsHTML = extraRows.map(r => {
        const qtyStr = r.qty > 1 ? ` ×${r.qty}` : "";
        return `<div class="success-breakdown-item">
            <span><em class="success-extra-kind">${r.type}</em> — ${r.title}${qtyStr}</span>
            <span data-success-price data-usd="${r.lineTotal}">${fmt(r.lineTotal)}</span>
        </div>`;
    }).join("");

    // ── Debug log (required) ─────────────────────────────────────────
    console.log("[SuccessCard DATA]", {
        ticketPrice:    flightUsd,
        selectedSeats:  selectedSeats.map(s => (typeof s === "object" ? s.seatCode : s)),
        passengerExtras: booking.passengerExtras,
        baggage:         booking.passengerExtras?.map(p => p.baggage),
        meal:            booking.passengerExtras?.map(p => p.meal),
        assistance:      booking.passengerExtras?.map(p => p.assistance),
        extrasTotal:     extrasUsd,
        grandTotal:      totalUsd
    });

    // ── Consistency check ────────────────────────────────────────────
    const rowsSum = flightUsd + seatUsd + extrasFromRows;
    if (Math.abs(rowsSum - totalUsd) > 0.01) {
        console.warn("[SuccessCard] price mismatch", {
            flightSubtotal: flightUsd,
            seatSubtotal:   seatUsd,
            extrasSubtotal: extrasUsd,
            extrasFromRows,
            grandTotal:     totalUsd,
            note: "extrasSubtotal is the authoritative value; extrasFromRows is display-only"
        });
    }

    // ── Build HTML (all values dynamic) ───────────────────────────────
    const overlay = document.createElement("div");
    overlay.className = "booking-success-overlay";
    overlay.id        = "bookingSuccessOverlay";

    overlay.innerHTML = `
        <div class="booking-success-card">

            <img
                class="success-image"
                src="../../assets/images/icons/booking-success.png"
                alt="success"
                onerror="this.style.display='none'">

            <h2 class="success-title">
                ${t?.check_out_success_title || "Payment completed successfully ✅"}
            </h2>

            <div class="success-details">

                <div class="success-row reservation">
                    <span>${t?.check_out_success_reservation_label || "Reservation Number"}</span>
                    <div class="reservation-value">
                        <strong>${ref}</strong>
                        <button class="success-copy-btn" id="copyRefBtn">
                            ${t?.check_out_success_copy || "Copy"}
                        </button>
                    </div>
                </div>

                <div class="success-divider"></div>

                <!-- Dynamic passenger cards (1–9 passengers) -->
                <div class="success-passengers-section">
                    <div class="success-section-title">${t?.check_out_success_passengers_section || "Passengers"}</div>
                    ${passengerCardsHTML}
                </div>

                <div class="success-divider"></div>

                <!-- Outbound flight (all dynamic) -->
                ${buildFlightSection(
                    t,
                    t?.check_out_success_outbound_label || "Departure Flight",
                    outbound,
                    getCabinLabel
                )}

                <!-- Return flight — only for round-trip -->
                ${ret ? `
                    <div class="success-divider success-roundtrip-divider">
                        <span class="success-roundtrip-arrow">↔</span>
                    </div>
                    ${buildFlightSection(
                        t,
                        t?.check_out_success_return_label || "Return Flight",
                        ret,
                        getCabinLabel
                    )}
                ` : ""}

                <div class="success-divider"></div>

                <!-- Detailed price breakdown -->
                <div class="success-price-breakdown">

                    <!-- Flight ticket subtotal -->
                    <div class="success-breakdown-section">
                        <div class="success-breakdown-header">${t?.check_out_success_flight_price_label || "Flight Ticket"}</div>
                        <div class="success-breakdown-item">
                            <span>${booking.flightNumber || "—"} × ${passengerCount}</span>
                            <span data-success-price data-usd="${flightUsd}">${fmt(flightUsd)}</span>
                        </div>
                    </div>

                    <!-- Seat selection subtotal — shown only when there is a seat surcharge -->
                    ${selectedSeats.length > 0 && seatUsd > 0 ? `
                    <div class="success-breakdown-section">
                        <div class="success-breakdown-header">${t?.check_out_success_seat_price_label || "Seat Selection"}</div>
                        ${seatRowsHTML}
                        <div class="success-breakdown-subtotal">
                            <span>${t?.check_out_success_seat_subtotal || "Seat subtotal"}</span>
                            <span data-success-price data-usd="${seatUsd}">${fmt(seatUsd)}</span>
                        </div>
                    </div>
                    ` : ""}

                    <!-- Extras subtotal -->
                    ${extraRowsHTML ? `
                    <div class="success-breakdown-section">
                        <div class="success-breakdown-header">${t?.check_out_success_extras_label || "Extras"}</div>
                        ${extraRowsHTML}
                        <div class="success-breakdown-subtotal">
                            <span>${t?.check_out_success_extras_subtotal || "Extras subtotal"}</span>
                            <span data-success-price data-usd="${extrasUsd}">${fmt(extrasUsd)}</span>
                        </div>
                    </div>
                    ` : ""}

                    <!-- Grand total -->
                    <div class="success-price-divider"></div>
                    <div class="success-row total-row">
                        <span>${t?.check_out_success_total_label || "Total Paid"}</span>
                        <strong data-success-price data-usd="${totalUsd}">${fmt(totalUsd)}</strong>
                    </div>

                </div>

            </div>

            <div class="success-actions">
                <button class="success-btn-primary" id="successCheckIn">
                    ${t?.check_out_success_check_in || "Check-In"}
                </button>
                <button class="success-btn-primary"  id="successViewBookings">
                    ${t?.check_out_success_view_bookings || "View My Bookings"}
                </button>
                <button class="success-btn-secondary" id="successReturnHome">
                    ${t?.check_out_success_return_home || "Return to Home"}
                </button>
            </div>

        </div>
    `;

    document.body.appendChild(overlay);

    // Copy button functionality
    const copyBtn = document.getElementById("copyRefBtn");
    if (copyBtn) {
        copyBtn.addEventListener("click", async () => {
            try {
                await navigator.clipboard.writeText(ref);
                const originalText = copyBtn.textContent;
                copyBtn.textContent = t?.check_out_success_copied || "Copied!";
                copyBtn.classList.add("copied");
                setTimeout(() => {
                    copyBtn.textContent = originalText;
                    copyBtn.classList.remove("copied");
                }, 2000);
            } catch (e) {
                console.warn("Copy failed:", e);
            }
        });
    }

    // Button actions
    document.getElementById("successCheckIn")?.addEventListener("click", () => {
        // Pass the booking reference so check_in.js auto-fills the field as read-only.
        // ref is guaranteed to be set by this point (either from confirmData.bookingReference
        // or the locally generated fallback).
        const encodedRef = encodeURIComponent(ref);
        window.location.href = `../../pages/services/check_in.html?ref=${encodedRef}`;
    });
    document.getElementById("successViewBookings")?.addEventListener("click", () => {
        window.location.href = "../../pages/my_account/my_account.html?section=bookings";
    });
    document.getElementById("successReturnHome")?.addEventListener("click", () => {
        window.location.href = "../../pages/home/home.html";
    });

    // Persist confirmed state
    booking.status         = "confirmed";
    booking.reservationRef = ref;
    localStorage.setItem("selectedBooking", JSON.stringify(booking));
}


/* =========================
   PASSENGER FORMS
   ─────────────────────────────────────────────────────────────────────
   Single source of validation: every rule mirrors register.js exactly.
   Country-specific document logic (AZ FIN / serial subtypes, TR national
   ID, etc.) is driven by the same document_rules.json + doc_input_rules.json
   that register.js uses — no separate implementation.

   buildPassengerForms()    — called from initCheckout() and languageChanged
   applyUserToForm()        — "This is me" checkbox: fill all profile fields
   validatePassengerForms() — pay button: returns array or null
   validatePassengerCard()  — per-card validation, register-identical rules

   State management:
   • savePassengerFormData() → booking.passengers_data in localStorage
   • buildSinglePassengerCard() prefills from merged live+persisted state
   • lockedPassengers Set tracks "This is me" read-only state
========================= */

/** Tracks which passenger indices have their form locked ("This is me"). */
const lockedPassengers = new Set();

/**
 * Persist current form state to booking.passengers_data in localStorage.
 * Called on every input/change event and after applyUserToForm().
 */
function savePassengerFormData() {
    const data = collectPassengerFormData();
    booking.passengers_data = data;
    localStorage.setItem("selectedBooking", JSON.stringify(booking));
}

/**
 * Return every field ID that belongs to passenger paxIndex.
 * Includes the dynamic subtype/FIN/serial fields and phone fields so lock/unlock is complete.
 */
function getPaxFieldIds(paxIndex) {
    return [
        `pax_firstName_${paxIndex}`,     `pax_lastName_${paxIndex}`,
        `pax_dob_${paxIndex}`,           `pax_gender_${paxIndex}`,
        `pax_nationality_${paxIndex}`,   `pax_docType_${paxIndex}`,
        `pax_idCardSubtype_${paxIndex}`,
        `pax_fin_${paxIndex}`,           `pax_serial_${paxIndex}`,
        `pax_docNumber_${paxIndex}`,     `pax_docExpiry_${paxIndex}`,
        `pax_phoneCountry_${paxIndex}`,  `pax_phonePrefix_${paxIndex}`,
        `pax_phone_${paxIndex}`
    ];
}

/**
 * Lock all editable fields for passenger i (inputs → readonly, selects → disabled).
 * Covers the core fields plus the AZ-subtype FIN / serial / idCardSubtype fields.
 */
function lockPassengerForm(paxIndex) {
    lockedPassengers.add(paxIndex);
    getPaxFieldIds(paxIndex).forEach(id => {
        const el = document.getElementById(id);
        if (!el) return;
        if (el.tagName === "SELECT") {
            el.disabled = true;
        } else {
            el.setAttribute("readonly", "");
        }
    });
}

/**
 * Unlock all editable fields for passenger i.
 */
function unlockPassengerForm(paxIndex) {
    lockedPassengers.delete(paxIndex);
    getPaxFieldIds(paxIndex).forEach(id => {
        const el = document.getElementById(id);
        if (!el) return;
        if (el.tagName === "SELECT") {
            el.disabled = false;
        } else {
            el.removeAttribute("readonly");
        }
    });
}

/* ──────────────────────────────────────────────────────────────────────
   CONFIG LOADERS
   Both JSON files are the same ones used by register.js — single source.
   ────────────────────────────────────────────────────────────────────── */

let DOC_RULES_CHECKOUT        = null;
let DOC_INPUT_RULES_CHECKOUT  = null;
let PHONE_VALIDATION_CHECKOUT = null;

async function loadDocRulesForCheckout() {
    if (DOC_RULES_CHECKOUT) return DOC_RULES_CHECKOUT;
    try {
        const res  = await fetch("../../data/config/document_rules.json");
        const json = await res.json();
        DOC_RULES_CHECKOUT = json.rules;
        return DOC_RULES_CHECKOUT;
    } catch {
        DOC_RULES_CHECKOUT = {};
        return {};
    }
}

async function loadDocInputRulesForCheckout() {
    if (DOC_INPUT_RULES_CHECKOUT) return DOC_INPUT_RULES_CHECKOUT;
    try {
        const res = await fetch("../../data/config/doc_input_rules.json");
        DOC_INPUT_RULES_CHECKOUT = await res.json();
        return DOC_INPUT_RULES_CHECKOUT;
    } catch {
        DOC_INPUT_RULES_CHECKOUT = {};
        return {};
    }
}

async function loadPhoneValidationForCheckout() {
    if (PHONE_VALIDATION_CHECKOUT) return PHONE_VALIDATION_CHECKOUT;
    try {
        const res  = await fetch("../../data/config/phone_validation.json");
        const data = await res.json();
        PHONE_VALIDATION_CHECKOUT = data.rules;
        return PHONE_VALIDATION_CHECKOUT;
    } catch {
        PHONE_VALIDATION_CHECKOUT = { DEFAULT: { minLength: 5, maxLength: 15, format: null, prefixes: null, prefixRequired: false } };
        return PHONE_VALIDATION_CHECKOUT;
    }
}

/**
 * Return the doc_input_rules entry for a given nationality + docType.
 * Resolution order mirrors register.js getDocInputRule():
 *   1. countries[nat][docType]
 *   2. universal passport rule (when docType=passport)
 *   3. universal identityCard fallback
 * AZ id_card is handled separately via FIN/serial so we return null for it.
 */
function getPaxDocInputRule(natCode, docType) {
    if (!DOC_INPUT_RULES_CHECKOUT) return null;
    const nat = (natCode || "").toUpperCase();
    const isPassport = docType === "passport";
    if (nat === "AZ" && !isPassport) return null;
    const countryRules = DOC_INPUT_RULES_CHECKOUT.countries?.[nat];
    if (countryRules?.[docType]) return countryRules[docType];
    if (isPassport && countryRules?.passport) return countryRules.passport;
    if (isPassport) return DOC_INPUT_RULES_CHECKOUT.passport ?? null;
    return DOC_INPUT_RULES_CHECKOUT.identityCard ?? null;
}

/* ──────────────────────────────────────────────────────────────────────
   PHONE HELPERS — mirrors register.js exactly, keyed by passenger index
   ────────────────────────────────────────────────────────────────────── */

/**
 * Return the phone_validation rule for passenger i.
 * The phone country select stores the ISO-3166 code (e.g. "AZ") as its value.
 */
function paxGetPhoneRule(isoCode) {
    if (!PHONE_VALIDATION_CHECKOUT) return { minLength: 5, maxLength: 15, format: null, prefixes: null, prefixRequired: false };
    const code = (isoCode || "").toUpperCase();
    return PHONE_VALIDATION_CHECKOUT[code] ?? PHONE_VALIDATION_CHECKOUT.DEFAULT;
}

/**
 * Apply the format mask to the phone input while typing — identical to
 * register.js formatPhoneNumber().
 */
function paxFormatPhone(isoCode, phoneEl) {
    const rule = paxGetPhoneRule(isoCode);
    const useSubscriber = rule.prefixRequired && rule.subscriberLength;
    const fmt    = useSubscriber ? rule.subscriberFormat : rule.format;
    const maxLen = useSubscriber ? rule.subscriberLength : (rule.maxLength ?? 15);

    const digits = phoneEl.value.replace(/\D/g, "").slice(0, maxLen);
    if (!digits) { phoneEl.value = ""; return; }
    if (!fmt)    { phoneEl.value = digits; return; }

    let result = "", digitIndex = 0;
    for (let k = 0; k < fmt.length && digitIndex < digits.length; k++) {
        const ch = fmt[k];
        if (ch === "X") {
            result += digits[digitIndex++];
        } else if (digitIndex < digits.length) {
            result += ch;
        }
    }
    phoneEl.value = result;
}

/**
 * Validate the phone input value — identical to register.js validatePhoneValue().
 * Returns a translation error key string, or null when valid.
 */
function paxValidatePhone(isoCode, value, prefixValue) {
    const rule   = paxGetPhoneRule(isoCode);
    const digits = value.replace(/\D/g, "");

    if (rule.prefixRequired) {
        const expected = rule.subscriberLength ?? (rule.maxLength - (rule.prefixLength ?? 0));
        if (digits.length < expected) return "error_phone_too_short";
        if (digits.length > expected) return "error_phone_too_long";
    } else {
        if (digits.length < (rule.minLength ?? 1))  return "error_phone_too_short";
        if (digits.length > (rule.maxLength ?? 15)) return "error_phone_too_long";
        if (rule.prefixes?.length && rule.prefixLength) {
            const typed = digits.slice(0, rule.prefixLength);
            if (digits.length >= rule.prefixLength && !rule.prefixes.includes(typed)) {
                return rule.errorPrefixKey ?? "error_phone_invalid_prefix";
            }
        }
    }
    return null;
}

/**
 * Update the phone number input placeholder and maxlength based on country
 * and prefix state — identical to register.js updatePhonePlaceholder().
 */
function paxUpdatePhonePlaceholder(isoCode, phoneEl, prefixValue) {
    if (!phoneEl) return;
    const rule           = paxGetPhoneRule(isoCode);
    const useSubscriber  = rule.prefixRequired && rule.subscriberLength;
    const fmt            = useSubscriber ? rule.subscriberFormat : rule.format;
    const maxLen         = useSubscriber ? rule.subscriberLength : (rule.maxLength ?? 15);
    const tr             = window.translations || {};

    if (rule.placeholder) {
        phoneEl.placeholder = rule.placeholder;
    } else {
        phoneEl.placeholder = fmt ? fmt.replace(/X/g, "0") : (tr.phone || "Phone number");
    }
    phoneEl.setAttribute("maxlength", fmt ? String(fmt.length) : String(maxLen));
}

/* ──────────────────────────────────────────────────────────────────────
   REGISTER-STYLE VALIDATORS
   Single implementation for all passengers (0 unlocked, 1, 2, 3 …).
   Rules are identical to register.js — any future change there must be
   mirrored here.
   ────────────────────────────────────────────────────────────────────── */

/** Unicode letters and the existing whitespace behaviour (spaces between name parts). */
const PAX_NAME_RE       = /^[\p{L}\s]+$/u;
const PAX_NAME_STRIP_RE = /[^\p{L}\s]/gu;

const PAX_AGE_STATE = Object.freeze({ INVALID: "invalid", YOUNG_MINOR: "young-minor", OLDER_MINOR: "older-minor", ADULT: "adult" });

function paxLocalDate(value) {
    const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value || "");
    if (!match) return null;
    const [year, month, day] = match.slice(1).map(Number);
    const date = new Date(year, month - 1, day);
    return date.getFullYear() === year && date.getMonth() === month - 1 && date.getDate() === day ? date : null;
}

function paxAddCalendarYears(date, years) {
    const target = new Date(date.getFullYear() + years, date.getMonth(), date.getDate());
    // A leap-day anniversary is the last day of February in a non-leap year.
    if (target.getMonth() !== date.getMonth()) return new Date(date.getFullYear() + years, date.getMonth() + 1, 0);
    return target;
}

/** Calendar-precise age classification using local calendar dates. */
function getPassengerAgeState(dobValue, today = new Date()) {
    const dob = paxLocalDate(dobValue);
    const localToday = new Date(today.getFullYear(), today.getMonth(), today.getDate());
    if (!dob || dob > localToday || localToday < new Date(dob.getFullYear(), dob.getMonth(), dob.getDate() + 7)) return PAX_AGE_STATE.INVALID;
    if (localToday < paxAddCalendarYears(dob, 10)) return PAX_AGE_STATE.YOUNG_MINOR;
    if (localToday < paxAddCalendarYears(dob, 18)) return PAX_AGE_STATE.OLDER_MINOR;
    return PAX_AGE_STATE.ADULT;
}

function paxSetFieldHidden(id, hidden) {
    document.getElementById(id)?.closest(".pax-field")?.classList.toggle("pax-field-hidden", hidden);
}

/** Keep the one card's DOB state, visible fields, and minor checkbox synchronized. */
function syncPassengerAgeState(i, { autoCheckMinor = false, showDobError = false } = {}) {
    const dobEl = document.getElementById(`pax_dob_${i}`);
    const state = getPassengerAgeState(dobEl?.value || "");
    const card = dobEl?.closest(".pax-form-card");
    if (!card) return state;
    card.dataset.ageState = state;

    const minorCb = document.getElementById(`paxMinor_${i}`);
    const minorRow = minorCb?.closest(".pax-this-is-me-row");
    const isMinor = state === PAX_AGE_STATE.YOUNG_MINOR || state === PAX_AGE_STATE.OLDER_MINOR;
    if (minorCb && (autoCheckMinor || !isMinor)) minorCb.checked = isMinor;
    if (minorRow) minorRow.style.display = document.getElementById(`paxThisIsMe_${i}`)?.checked ? "none" : "";

    const young = state === PAX_AGE_STATE.YOUNG_MINOR;
    const hidePhone = young || state === PAX_AGE_STATE.OLDER_MINOR;
    [`pax_docType_${i}`, `pax_idCardSubtype_${i}`, `pax_fin_${i}`, `pax_serial_${i}`, `pax_docNumber_${i}`, `pax_docExpiry_${i}`]
        .forEach(id => paxSetFieldHidden(id, young));
    [`pax_phoneCountry_${i}`, `pax_phonePrefix_${i}`, `pax_phone_${i}`]
        .forEach(id => paxSetFieldHidden(id, hidePhone));

    if (showDobError && dobEl) dobEl.classList.toggle("field-error", state === PAX_AGE_STATE.INVALID);
    return state;
}

/**
 * FIN pattern (AZ new id_card): exactly 7 uppercase alphanumeric chars
 * with at least one letter AND one digit — same regex as register.js.
 */
const PAX_FIN_RE = /^(?=.*[A-Z])(?=.*[0-9])[A-Z0-9]{7}$/;

/**
 * Serial pattern (AZ old id_card): 2 uppercase letters + 7 digits.
 */
const PAX_SERIAL_RE = /^[A-Z]{2}\d{7}$/;

/**
 * Validate a single passenger card.
 * Called for ALL passengers when not locked (i=0 without "This is me",
 * and i >= 1 always).
 *
 * Rules are register-identical:
 *   firstName / lastName  — required + letters-only (PAX_NAME_RE)
 *   dob                   — required, past, >= 2 years old
 *   gender                — required, "male" | "female"
 *   nationality           — required
 *   docType               — required
 *   AZ id_card new        — idCardSubtype required, fin required + PAX_FIN_RE
 *   AZ id_card old        — idCardSubtype required, serial required + PAX_SERIAL_RE
 *   all other docTypes    — docNumber required; exactPattern from doc_input_rules
 *   docExpiry             — required, future date (where the rule includes expiryGroup)
 */
function validatePassengerCard(i) {
    let valid = true;
    const get     = id => (document.getElementById(id)?.value || "").trim();
    const markErr = (id, show) => document.getElementById(id)?.classList.toggle("field-error", show);

    // ── First name ─────────────────────────────────────────────────────
    const fn    = get(`pax_firstName_${i}`);
    const fnErr = !fn || !PAX_NAME_RE.test(fn);
    markErr(`pax_firstName_${i}`, fnErr);
    if (fnErr) valid = false;

    // ── Last name ──────────────────────────────────────────────────────
    const ln    = get(`pax_lastName_${i}`);
    const lnErr = !ln || !PAX_NAME_RE.test(ln);
    markErr(`pax_lastName_${i}`, lnErr);
    if (lnErr) valid = false;

    const dobVal = get(`pax_dob_${i}`);
    const ageState = getPassengerAgeState(dobVal);
    const dobErr = ageState === PAX_AGE_STATE.INVALID;
    markErr(`pax_dob_${i}`, dobErr);
    if (dobErr) valid = false;

    // ── Gender ─────────────────────────────────────────────────────────
    const gv   = get(`pax_gender_${i}`);
    const gErr = gv !== "male" && gv !== "female";
    markErr(`pax_gender_${i}`, gErr);
    if (gErr) valid = false;

    // ── Nationality ────────────────────────────────────────────────────
    const natv   = get(`pax_nationality_${i}`);
    const natErr = !natv;
    markErr(`pax_nationality_${i}`, natErr);
    if (natErr) valid = false;

    // Young minors provide only identity basics; document and phone fields are not applicable.
    if (ageState === PAX_AGE_STATE.YOUNG_MINOR) return valid;

    // ── Document type ──────────────────────────────────────────────────
    const dtv   = get(`pax_docType_${i}`);
    const dtErr = !dtv;
    markErr(`pax_docType_${i}`, dtErr);
    if (dtErr) valid = false;

    // ── Document fields (subtype-aware, register-identical) ────────────
    const nat        = natv.toUpperCase();
    const isAzIdCard = nat === "AZ" && dtv === "id_card";

    if (isAzIdCard) {
        // AZ id_card: idCardSubtype (new/old) is required first
        const sub    = get(`pax_idCardSubtype_${i}`);
        const subErr = !sub;
        markErr(`pax_idCardSubtype_${i}`, subErr);
        if (subErr) valid = false;

        if (sub === "new") {
            // FIN: 7 uppercase alphanumeric, at least 1 letter + 1 digit
            const fin    = get(`pax_fin_${i}`);
            const finErr = !fin || !PAX_FIN_RE.test(fin);
            markErr(`pax_fin_${i}`, finErr);
            if (finErr) valid = false;
        } else if (sub === "old") {
            // Serial: AA1234567
            const ser    = get(`pax_serial_${i}`);
            const serErr = !ser || !PAX_SERIAL_RE.test(ser);
            markErr(`pax_serial_${i}`, serErr);
            if (serErr) valid = false;
        }

        // Expiry is always required for AZ id_card (owner uses their own id_card rules)
        // Passport expiry for all others: must be valid ≥ 6 months from today (local date)
        const expVal = get(`pax_docExpiry_${i}`);
        let   expErr = !expVal;
        if (!expErr) {
            const [ey, em, ed] = expVal.split("-").map(Number);
            const expDate = new Date(ey, em - 1, ed);
            const now     = new Date();
            const today   = new Date(now.getFullYear(), now.getMonth(), now.getDate());
            // 6-month minimum validity from today (local)
            const minValid = new Date(now.getFullYear(), now.getMonth() + 6, now.getDate());
            if (expDate <= today || expDate < minValid) expErr = true;
        }
        markErr(`pax_docExpiry_${i}`, expErr);
        if (expErr) valid = false;

    } else if (dtv) {
        // All other doc types: plain docNumber field
        const dnv = get(`pax_docNumber_${i}`);
        if (!dnv) {
            markErr(`pax_docNumber_${i}`, true);
            valid = false;
        } else {
            // Apply exactPattern from doc_input_rules when available
            const inputRule = getPaxDocInputRule(natv, dtv);
            if (inputRule?.exactPattern && !new RegExp(inputRule.exactPattern).test(dnv)) {
                markErr(`pax_docNumber_${i}`, true);
                valid = false;
            } else {
                markErr(`pax_docNumber_${i}`, false);
            }
        }

        // Expiry — required; passport must be valid ≥ 6 months from today (local date).
        const expiryEl = document.getElementById(`pax_docExpiry_${i}`);
        if (expiryEl && !expiryEl.closest(".pax-field-hidden")) {
            const expVal = get(`pax_docExpiry_${i}`);
            let   expErr = !expVal;
            if (!expErr) {
                const [ey, em, ed] = expVal.split("-").map(Number);
                const expDate  = new Date(ey, em - 1, ed);
                const now      = new Date();
                const today    = new Date(now.getFullYear(), now.getMonth(), now.getDate());
                const minValid = new Date(now.getFullYear(), now.getMonth() + 6, now.getDate());
                if (expDate <= today || expDate < minValid) expErr = true;
            }
            markErr(`pax_docExpiry_${i}`, expErr);
            if (expErr) valid = false;
        }
    }

    // Adults retain the normal phone requirements. Older minors intentionally skip this block.
    if (ageState === PAX_AGE_STATE.ADULT) {
        const country = get(`pax_phoneCountry_${i}`);
        const prefix = get(`pax_phonePrefix_${i}`);
        const phone = get(`pax_phone_${i}`);
        const countryErr = !country;
        markErr(`pax_phoneCountry_${i}`, countryErr);
        if (countryErr) valid = false;
        const rule = paxGetPhoneRule(country);
        const prefixErr = !!country && !!rule.prefixRequired && !prefix;
        markErr(`pax_phonePrefix_${i}`, prefixErr);
        if (prefixErr) valid = false;
        const phoneErr = !phone || (!!country && !!paxValidatePhone(country, phone, prefix));
        markErr(`pax_phone_${i}`, phoneErr);
        if (phoneErr) valid = false;
    }

    return valid;
}

/** Return the array of doc-type options for a given nationality code.
 * Label resolution order (mirrors register.js t() lookup):
 *   1. window.translations[tp.labelKey]          — key exists in any loaded JSON
 *   2. window.translations[check_out_pax_${value}] — checkout-specific key
 *   3. tp.labelKey raw string (never shown; indicates missing translation)
 * All labelKey values from document_rules.json exist in auth.json which is
 * merged into window.translations, so step 1 covers all cases. */
function getDocTypesForNationality(nationalityCode, rules) {
    const code  = (nationalityCode || "").toUpperCase();
    const entry = rules[code] || rules["DEFAULT"];
    if (!entry) return [{ value: "passport", label: window.translations?.passport || "Passport" }];
    return entry.types.map(tp => ({
        value: tp.value,
        label: window.translations?.[tp.labelKey]
            || window.translations?.[`check_out_pax_${tp.value}`]
            || window.translations?.[tp.value]
            || tp.labelKey
    }));
}

/**
 * Apply a doc_input_rules sanitizer to a text input.
 * Mirrors register.js documentNumber input handler:
 *   1. auto-uppercase
 *   2. keepPattern filter
 *   3. maxLength cap
 *   4. progressive prefixPattern check
 * Real-time only — validation (exactPattern) happens on submit.
 */
function applyDocInputSanitizer(inputEl, rule) {
    if (!rule || !inputEl) return;
    inputEl.addEventListener("input", () => {
        const cursor = inputEl.selectionStart;
        let val = inputEl.value;

        if (rule.autoUppercase) val = val.toUpperCase();

        const keepRe = new RegExp(rule.keepPattern);
        let filtered = val.split("").filter(ch => keepRe.test(ch)).join("");
        let capped   = filtered.slice(0, rule.maxLength);

        if (rule.prefixPattern && capped.length > 0) {
            const prefixRe = new RegExp(rule.prefixPattern);
            while (capped.length > 0 && !prefixRe.test(capped)) {
                capped = capped.slice(0, -1);
            }
        }

        if (inputEl.value !== capped) {
            inputEl.value = capped;
            const newPos = Math.min(cursor, capped.length);
            inputEl.setSelectionRange(newPos, newPos);
        }
    });
}

/**
 * Handle "This is me" toggle for any passenger.
 * Only one passenger can be marked at a time.
 * When selected, that card moves to the top of the passenger list.
 * When deselected, cards return to original order.
 * 
 * After selection, the checkbox is hidden on other passenger cards,
 * and only the selected passenger shows "✓ Bu mənəm" indicator.
 */
function handleThisIsMeToggle(passengerIndex, isChecked) {
    const count = parseInt(booking.passengers) || 1;

    if (isChecked) {
        // Uncheck all other passengers
        for (let j = 0; j < count; j++) {
            if (j !== passengerIndex) {
                const otherCb = document.getElementById(`paxThisIsMe_${j}`);
                if (otherCb) otherCb.checked = false;
                // Clear profile data for other passengers
                clearPassengerForm(j);
            }
        }
        // Apply user profile to selected passenger
        applyUserToForm(passengerIndex);
        // Store selection in booking
        booking.thisIsMePassenger = passengerIndex;
        localStorage.setItem("selectedBooking", JSON.stringify(booking));
        // Hide checkbox from all other passenger cards
        updateThisIsMeVisibility(passengerIndex);
        // Reorder cards: move selected to top
        reorderPassengerCards(passengerIndex);
    } else {
        // Deselected — clear the form and remove selection
        clearPassengerForm(passengerIndex);
        booking.thisIsMePassenger = null;
        localStorage.setItem("selectedBooking", JSON.stringify(booking));
        // Show checkbox on all passenger cards again
        updateThisIsMeVisibility(null);
        // Return to original order
        reorderPassengerCards(null);
    }
}

/**
 * Update visibility of "This is me" checkbox across all passenger cards.
 * When selectedIndex is not null, hide the checkbox on all cards except the selected one.
 * When selectedIndex is null, show the checkbox on all cards.
 */
function updateThisIsMeVisibility(selectedIndex) {
    const count = parseInt(booking.passengers) || 1;
    for (let i = 0; i < count; i++) {
        const toggleRow = document.querySelector(`#paxThisIsMe_${i}`)?.closest('.pax-this-is-me-row');
        if (!toggleRow) continue;
        
        if (selectedIndex !== null && i !== selectedIndex) {
            // Hide checkbox from non-selected passengers
            toggleRow.style.display = 'none';
        } else {
            // Show checkbox (either no selection, or this is the selected one)
            toggleRow.style.display = '';
        }
        // "This is me" only hides this same passenger's minor control.
        const minorRow = document.querySelector(`#paxMinor_${i}`)?.closest('.pax-this-is-me-row');
        if (minorRow) minorRow.style.display = i === selectedIndex ? 'none' : '';
    }
}

/**
 * Reorder passenger cards to move the selected passenger to the top.
 * When selectedIndex is null, restore original order (0, 1, 2, ...).
 * Cards are reordered visually; data indexes remain unchanged.
 */
function reorderPassengerCards(selectedIndex) {
    const section = document.getElementById("passengerFormsSection");
    if (!section) return;

    const cards = Array.from(section.querySelectorAll(".pax-form-card"));
    const errEl = document.getElementById("paxSectionError");

    // Extract cards (preserve error element)
    const cardElements = cards.map(card => {
        const index = parseInt(card.dataset.index);
        return { index, element: card };
    });

    // Sort: selected first, then original order
    if (selectedIndex !== null) {
        cardElements.sort((a, b) => {
            if (a.index === selectedIndex) return -1;
            if (b.index === selectedIndex) return 1;
            return a.index - b.index;
        });
    } else {
        // Restore original order
        cardElements.sort((a, b) => a.index - b.index);
    }

    // Clear section
    section.innerHTML = "";

    // Re-add error element
    if (errEl) section.appendChild(errEl);

    // Re-add cards with smooth transition
    cardElements.forEach(({ element }) => {
        element.style.transition = "all 0.3s ease";
        section.appendChild(element);
    });
}

/* =========================
   AUTO-SAVE PASSENGER FORM DATA
========================= */
/**
 * Persist current passenger form data to localStorage.
 * Called automatically on any form input change.
 */
function savePassengerFormData() {
    const formData = collectPassengerFormData();
    if (formData && formData.length > 0) {
        booking.passengers_data = formData;
        localStorage.setItem("selectedBooking", JSON.stringify(booking));
    }
}

/**
 * Attach auto-save listeners to all passenger form inputs.
 * Called after forms are built/rebuilt.
 */
function attachPassengerFormAutoSave() {
    const section = document.getElementById("passengerFormsSection");
    if (!section) return;

    // Listen for all input, select, and checkbox changes
    section.addEventListener("input", (e) => {
        if (e.target.matches('input, select, textarea')) {
            savePassengerFormData();
        }
    });

    section.addEventListener("change", (e) => {
        if (e.target.matches('input, select, textarea')) {
            savePassengerFormData();
        }
    });
}

/**
 * Build or rebuild all passenger form cards inside #passengerFormsSection.
 * Safe to call on every languageChanged event — replaces the inner HTML.
 *
 * Prefill priority:
 *   1. Live DOM values (covers mid-page language switch).
 *   2. booking.passengers_data in localStorage (covers back/forward navigation).
 */
async function buildPassengerForms() {
    const section = document.getElementById("passengerFormsSection");
    if (!section) return;

    const t     = window.translations || {};
    const count = parseInt(booking.passengers) || 1;
    const rules = await loadDocRulesForCheckout();
    await loadDocInputRulesForCheckout();   // pre-load so sanitizers are ready
    await loadPhoneValidationForCheckout(); // pre-load so phone helpers are ready

    const liveSaved = collectPassengerFormData();
    const persisted = booking.passengers_data || [];

    const merged = [];
    for (let i = 0; i < count; i++) {
        const live = liveSaved[i] || {};
        const pers = persisted[i] || {};
        const fieldIds = [
            `pax_firstName_${i}`, `pax_lastName_${i}`, `pax_dob_${i}`,
            `pax_gender_${i}`,    `pax_nationality_${i}`, `pax_docType_${i}`,
            `pax_idCardSubtype_${i}`,
            `pax_fin_${i}`,       `pax_serial_${i}`,
            `pax_docNumber_${i}`, `pax_docExpiry_${i}`,
            `pax_phoneCountry_${i}`, `pax_phonePrefix_${i}`, `pax_phone_${i}`
        ];
    const combined = { _thisIsMe: live._thisIsMe || pers._thisIsMe || false };
        combined._minorChecked = live._minorChecked || pers._minorChecked || false;
        fieldIds.forEach(id => { combined[id] = live[id] || pers[id] || ""; });
        merged.push(combined);
    }

    lockedPassengers.clear();
    section.innerHTML = "";

    const errEl = document.createElement("p");
    errEl.id        = "paxSectionError";
    errEl.className = "pax-section-error";
    section.appendChild(errEl);

    for (let i = 0; i < count; i++) {
        section.appendChild(buildSinglePassengerCard(i, t, rules, merged[i] || null));
        syncPassengerAgeState(i);
    }

    // Attach auto-save listeners after forms are built
    attachPassengerFormAutoSave();

    // Restore card order if a passenger is marked as "This is me"
    if (booking.thisIsMePassenger !== null && booking.thisIsMePassenger !== undefined) {
        setTimeout(() => {
            reorderPassengerCards(booking.thisIsMePassenger);
            updateThisIsMeVisibility(booking.thisIsMePassenger);
        }, 0);
    }
}

/* ──────────────────────────────────────────────────────────────────────
   DOC SECTION HELPERS
   ────────────────────────────────────────────────────────────────────── */

/** Show a .pax-field wrapper by its contained input id. */
function paxShowField(id) {
    document.getElementById(id)?.closest(".pax-field")?.classList.remove("pax-field-hidden");
}
/** Hide a .pax-field wrapper by its contained input id. */
function paxHideField(id) {
    document.getElementById(id)?.closest(".pax-field")?.classList.add("pax-field-hidden");
}

/**
 * Update which document input fields are visible for passenger i.
 * Mirrors register.js updateDocumentFields() exactly:
 *   subtypes (AZ id_card) → show idCardSubtype select
 *     "new" → FIN + expiry
 *     "old" → serial + expiry
 *   plain type → docNumber + expiry (unless rule omits expiryGroup)
 */
function updatePaxDocFields(paxIndex, natCode, docTypeVal, rules, subTypeVal) {
    const nat      = (natCode || "").toUpperCase();
    const typeRule = rules[nat]?.[docTypeVal] || rules["DEFAULT"]?.[docTypeVal];

    paxHideField(`pax_idCardSubtype_${paxIndex}`);
    paxHideField(`pax_fin_${paxIndex}`);
    paxHideField(`pax_serial_${paxIndex}`);
    paxHideField(`pax_docNumber_${paxIndex}`);
    paxHideField(`pax_docExpiry_${paxIndex}`);

    if (!docTypeVal || !typeRule) return;

    if (typeRule.subtypes) {
        paxShowField(`pax_idCardSubtype_${paxIndex}`);
        // Rebuild subtype options
        const subSel = document.getElementById(`pax_idCardSubtype_${paxIndex}`);
        if (subSel) {
            const tr = window.translations || {};
            subSel.innerHTML = "";
            const ph = document.createElement("option");
            ph.value = ""; ph.disabled = true; ph.selected = !subTypeVal;
            ph.textContent = tr.check_out_pax_id_card_subtype || tr.id_card_type || "ID card type";
            subSel.appendChild(ph);
            typeRule.subtypes.forEach(({ value, labelKey }) => {
                const o = document.createElement("option");
                o.value = value;
                o.textContent = window.translations?.[labelKey] || labelKey;
                if (value === subTypeVal) o.selected = true;
                subSel.appendChild(o);
            });
        }
        if (subTypeVal === "new") {
            paxShowField(`pax_fin_${paxIndex}`);
            paxShowField(`pax_docExpiry_${paxIndex}`);
        } else if (subTypeVal === "old") {
            paxShowField(`pax_serial_${paxIndex}`);
            paxShowField(`pax_docExpiry_${paxIndex}`);
        }
    } else {
        paxShowField(`pax_docNumber_${paxIndex}`);
        const hasExpiry = !typeRule.fields || typeRule.fields.includes("expiryGroup");
        if (hasExpiry) paxShowField(`pax_docExpiry_${paxIndex}`);
    }
}

/** Build a country <select> populated from the localized countries file. */
function buildCountrySelect(id, t, selectedValue) {
    const sel = document.createElement("select");
    sel.id    = id;
    const ph = document.createElement("option");
    ph.value = ""; ph.disabled = true; ph.selected = !selectedValue;
    ph.textContent = t.check_out_pax_nationality || "Nationality";
    sel.appendChild(ph);
    const lang  = localStorage.getItem("lang") || "en";
    const files = { az: "countries_az.json", en: "countries_en.json", ru: "countries_ru.json" };
    fetch(`../../data/config/${files[lang]}`)
        .then(r => r.json())
        .then(names => {
            Object.entries(names)
                .sort((a, b) => a[1].localeCompare(b[1], lang))
                .forEach(([code, name]) => {
                    const o = document.createElement("option");
                    o.value = code; o.textContent = name;
                    if (code === selectedValue) o.selected = true;
                    sel.appendChild(o);
                });
        })
        .catch(() => {});
    return sel;
}

/** Build a doc-type <select> for the given nationality from document_rules.
 *  When nationalityCode is empty the select is rendered disabled with a
 *  "select nationality first" placeholder — identical to register.js. */
function buildDocTypeSelect(id, nationalityCode, rules, t, selectedValue) {
    const sel = document.createElement("select");
    sel.id    = id;
    sel.dataset.docTypeSelect = "1";
    const ph = document.createElement("option");
    ph.value = ""; ph.disabled = true; ph.selected = !selectedValue;

    const hasNat = !!nationalityCode;
    if (!hasNat) {
        // No nationality yet — disabled, show register-style placeholder
        sel.disabled = true;
        ph.textContent = t.select_citizenship_first_placeholder || t.check_out_pax_doc_type || "Document type";
        sel.appendChild(ph);
        return sel;
    }

    ph.textContent = t.check_out_pax_doc_type || "Document type";
    sel.appendChild(ph);
    getDocTypesForNationality(nationalityCode, rules).forEach(tp => {
        const o = document.createElement("option");
        o.value = tp.value; o.textContent = tp.label;
        if (tp.value === selectedValue) o.selected = true;
        sel.appendChild(o);
    });
    return sel;
}

/**
 * Replace the doc-type select for passenger i when nationality changes.
 * Also resets all downstream document fields.
 */
function rebuildDocTypeSelect(paxIndex, nationalityCode, rules, t) {
    const existing = document.getElementById(`pax_docType_${paxIndex}`);
    if (!existing) return;
    const fresh = buildDocTypeSelect(`pax_docType_${paxIndex}`, nationalityCode, rules, t, "");
    fresh.addEventListener("change", () => {
        const nat = (document.getElementById(`pax_nationality_${paxIndex}`)?.value || "").toUpperCase();
        updatePaxDocFields(paxIndex, nat, fresh.value, rules, "");
        ["pax_docNumber_","pax_fin_","pax_serial_"].forEach(p => {
            const el = document.getElementById(p + paxIndex);
            if (el) el.value = "";
        });
    });
    existing.replaceWith(fresh);
    updatePaxDocFields(paxIndex, nationalityCode, "", rules, "");
}

/* ──────────────────────────────────────────────────────────────────────
   MODULE-LEVEL OWNER PROFILE CACHE
   Shared by all passenger cards so only one network request is ever made.
   Uses a shared-Promise pattern: if a fetch is in-flight every caller
   awaits the same Promise — no skipping, no duplicate requests.
   ────────────────────────────────────────────────────────────────────── */
let _ownerProfileCache  = null;   // resolved profile object after first fetch
let _ownerProfileFetch  = null;   // shared in-flight Promise

/**
 * Return the authenticated user's profile.
 *   • Returns the cached object immediately (wrapped in a resolved Promise) if available.
 *   • If a fetch is already in-flight, returns that same Promise — all callers share it.
 *   • Otherwise starts a new fetch, stores the Promise, caches the result, and returns.
 */
function _getOwnerProfile() {
    if (_ownerProfileCache) return Promise.resolve(_ownerProfileCache);
    if (_ownerProfileFetch) return _ownerProfileFetch;
    _ownerProfileFetch = AuthAPI.getMe()
        .then(result => {
            if (result.ok && result.data) _ownerProfileCache = result.data;
            return _ownerProfileCache;
        })
        .catch(() => null)
        .finally(() => { _ownerProfileFetch = null; }); // allow retry on network error
    return _ownerProfileFetch;
}

/**
 * Build one passenger card DOM element.
 * Document section is register-identical:
 *   nationality → docType → [idCardSubtype →] fin | serial | docNumber + expiry
 * Phone section is register-identical:
 *   country code → [prefix if required] → subscriber number
 * Error messages appear under each field immediately on interaction.
 */
function buildSinglePassengerCard(i, t, rules, prefill) {
    const card = document.createElement("div");
    card.className    = "pax-form-card";
    card.dataset.index = String(i);

    const title = document.createElement("h3");
    title.textContent = `${t.check_out_pax_number || "Passenger"} ${i + 1}`;
    card.appendChild(title);

    // "This is me" checkbox — available for ALL passengers (not just passenger 0)
    // Only one passenger can be marked at a time.
    // When selected, that card moves to the top of the list.
    const toggleRow = document.createElement("div");
    toggleRow.className = "pax-this-is-me-row";
    const cb = document.createElement("input");
    cb.type = "checkbox"; cb.id = `paxThisIsMe_${i}`; cb.dataset.index = String(i);
    if (prefill?._thisIsMe) cb.checked = true;
    const lbl = document.createElement("label");
    lbl.htmlFor = cb.id;
    lbl.textContent = t.check_out_pax_this_is_me || "This is me";
    toggleRow.appendChild(cb); toggleRow.appendChild(lbl);
    cb.addEventListener("change", () => handleThisIsMeToggle(i, cb.checked));
    card.appendChild(toggleRow);

    // Use the exact same row class as "This is me" so all checkbox visual and hit-area
    // behaviour comes from one existing style.  Binding directly to the input avoids the
    // label's native toggle fighting a container click handler on the first interaction.
    const minorRow = document.createElement("div");
    minorRow.className = "pax-this-is-me-row";
    const minorCb = document.createElement("input");
    minorCb.type = "checkbox"; minorCb.id = `paxMinor_${i}`; minorCb.dataset.index = String(i);
    minorCb.checked = !!prefill?._minorChecked;
    // Prevent manual clicking - checkbox controlled only by age detection logic
    minorCb.addEventListener("click", (e) => {
        e.preventDefault();
        return false;
    });
    const minorLabel = document.createElement("label");
    minorLabel.htmlFor = minorCb.id;
    minorLabel.textContent = t.check_out_pax_minor || "";
    // Prevent label click from toggling checkbox
    minorLabel.addEventListener("click", (e) => {
        e.preventDefault();
        return false;
    });
    minorRow.append(minorCb, minorLabel);
    card.appendChild(minorRow);

    // ── Per-passenger seat + extras summary (read-only) ───────────────
    // Read from booking.passengerSeatAssignments[i].seatNumber and
    // booking.passengerExtras[i].{baggage, meal, assistance}.
    // Display ABOVE the passenger form — provides verification before data entry.
    const summaryDiv = document.createElement("div");
    summaryDiv.className = "pax-summary-section";
    summaryDiv.id = `paxSummary_${i}`;

    const summaryTitle = document.createElement("h4");
    summaryTitle.className = "pax-summary-title";
    summaryTitle.textContent = t.check_out_pax_summary_title || "Assigned Seat & Extras";
    summaryDiv.appendChild(summaryTitle);

    const summaryGrid = document.createElement("div");
    summaryGrid.className = "pax-summary-grid";

    // Helper: create one summary row (label + value)
    const mkSummaryRow = (labelKey, valueHTML) => {
        const row = document.createElement("div");
        row.className = "pax-summary-row";
        const lbl = document.createElement("span");
        lbl.className = "pax-summary-label";
        lbl.textContent = t[labelKey] || labelKey;
        const val = document.createElement("strong");
        val.className = "pax-summary-value";
        val.innerHTML = valueHTML;
        row.appendChild(lbl);
        row.appendChild(val);
        return row;
    };

    // Seat — read from booking.passengerSeatAssignments[i].seatNumber
    let seatVal = "—";
    if (Array.isArray(booking.passengerSeatAssignments) && booking.passengerSeatAssignments[i]) {
        seatVal = booking.passengerSeatAssignments[i].seatNumber || "—";
    }
    summaryGrid.appendChild(mkSummaryRow("check_out_seat_label", seatVal));

    // Baggage — read from booking.passengerExtras[i].baggage (single object, not array)
    let baggageVal = "—";
    if (Array.isArray(booking.passengerExtras) && booking.passengerExtras[i]?.baggage) {
        const bag = booking.passengerExtras[i].baggage;
        // baggage is stored as a single object: { id, title, price, quantity }
        if (bag && typeof bag === 'object' && Number(bag.price) > 0) {
            const title = resolveExtraTitle(bag) || bag.title || "—";
            const qty   = bag.quantity && bag.quantity > 1 ? ` ×${bag.quantity}` : "";
            baggageVal = title + qty;
        }
    }
    summaryGrid.appendChild(mkSummaryRow("check_out_baggage_label", baggageVal));

    // Meal — read from booking.passengerExtras[i].meal
    let mealVal = "—";
    if (Array.isArray(booking.passengerExtras) && booking.passengerExtras[i]?.meal) {
        const m = booking.passengerExtras[i].meal;
        if (m && typeof m === 'object') {
            mealVal = resolveExtraTitle(m) || m.title || "—";
        }
    }
    summaryGrid.appendChild(mkSummaryRow("check_out_meal_label", mealVal));

    // Assistance — read from booking.passengerExtras[i].assistance
    let assistVal = "—";
    if (Array.isArray(booking.passengerExtras) && booking.passengerExtras[i]?.assistance) {
        const a = booking.passengerExtras[i].assistance;
        if (a && typeof a === 'object') {
            assistVal = resolveExtraTitle(a) || a.title || "—";
        }
    }
    summaryGrid.appendChild(mkSummaryRow("check_out_assistance_label", assistVal));

    summaryDiv.appendChild(summaryGrid);
    card.appendChild(summaryDiv);

    const grid = document.createElement("div");
    grid.className = "pax-fields-grid";

    // mkField creates the wrapper, label, and an error <p>.
    // setPaxErr/clearPaxErr write to the <p> — identical to register.js setFieldError.
    const mkField = (id, labelKey, hidden) => {
        const wrap = document.createElement("div");
        wrap.className = "pax-field" + (hidden ? " pax-field-hidden" : "");
        const lbl = document.createElement("label");
        lbl.htmlFor = id; lbl.textContent = t[labelKey] || labelKey;
        wrap.appendChild(lbl);
        const errP = document.createElement("p");
        errP.id = `pax_err_${id}`; errP.className = "";
        wrap.appendChild(errP);
        grid.appendChild(wrap);
        return wrap;
    };
    const setPaxErr = (id, msg) => {
        const p = card.querySelector(`#pax_err_${id}`);
        if (p) { p.textContent = msg; p.className = msg ? "pax-inline-error" : ""; }
        document.getElementById(id)?.classList.toggle("field-error", !!msg);
    };
    const clearPaxErr = (id) => setPaxErr(id, "");
    const tr = () => window.translations || {};

    // firstName — letters only (register-identical)
    { const w = mkField(`pax_firstName_${i}`,"check_out_pax_first_name");
      const el = document.createElement("input"); el.type="text"; el.id=`pax_firstName_${i}`;
      if (prefill?.[`pax_firstName_${i}`]) el.value=prefill[`pax_firstName_${i}`];
      el.addEventListener("input",()=>{
          const val=el.value;
          const cleaned=val.replace(PAX_NAME_STRIP_RE,"");
          if(val!==cleaned) el.value=cleaned;
          if(!cleaned.trim()||!PAX_NAME_RE.test(cleaned.trim()))
              setPaxErr(`pax_firstName_${i}`, tr().error_name_letters_only||"Only letters are allowed.");
          else clearPaxErr(`pax_firstName_${i}`);
      });
      w.appendChild(el); }

    // lastName — letters only (register-identical)
    { const w = mkField(`pax_lastName_${i}`,"check_out_pax_last_name");
      const el = document.createElement("input"); el.type="text"; el.id=`pax_lastName_${i}`;
      if (prefill?.[`pax_lastName_${i}`]) el.value=prefill[`pax_lastName_${i}`];
      el.addEventListener("input",()=>{
          const val=el.value;
          const cleaned=val.replace(PAX_NAME_STRIP_RE,"");
          if(val!==cleaned) el.value=cleaned;
          if(!cleaned.trim()||!PAX_NAME_RE.test(cleaned.trim()))
              setPaxErr(`pax_lastName_${i}`, tr().error_name_letters_only||"Only letters are allowed.");
          else clearPaxErr(`pax_lastName_${i}`);
      });
      w.appendChild(el); }

    // DOB is the source of truth for this card's age state and applicable fields.
    { const w = mkField(`pax_dob_${i}`,"check_out_pax_dob");
      const el = document.createElement("input"); el.type="date"; el.id=`pax_dob_${i}`;
      if (prefill?.[`pax_dob_${i}`]) el.value=prefill[`pax_dob_${i}`];
      el.addEventListener("change",()=>{
          const state = syncPassengerAgeState(i, { autoCheckMinor: true, showDobError: !!el.value });
          if (state === PAX_AGE_STATE.INVALID && el.value) setPaxErr(`pax_dob_${i}`,tr().error_age_minimum||"");
          else clearPaxErr(`pax_dob_${i}`);
      });
      w.appendChild(el); }

    // gender
    { const w = mkField(`pax_gender_${i}`,"check_out_pax_gender");
      const sel = document.createElement("select"); sel.id=`pax_gender_${i}`;
      const ph = document.createElement("option"); ph.value=""; ph.disabled=true; ph.selected=true;
      ph.textContent = t.check_out_pax_gender||"—"; sel.appendChild(ph);
      [["male","check_out_pax_gender_male"],["female","check_out_pax_gender_female"]].forEach(([v,k])=>{
          const o=document.createElement("option"); o.value=v; o.textContent=t[k]||v;
          if (prefill?.[`pax_gender_${i}`]===v) o.selected=true; sel.appendChild(o);
      });
      sel.addEventListener("change",()=>{ if(sel.value) clearPaxErr(`pax_gender_${i}`); });
      w.appendChild(sel); }

    // nationality — gate: docType disabled until nationality chosen
    { const w   = mkField(`pax_nationality_${i}`,"check_out_pax_nationality");
      const sel = buildCountrySelect(`pax_nationality_${i}`, t, prefill?.[`pax_nationality_${i}`]||"");
      sel.addEventListener("change", () => {
          clearPaxErr(`pax_nationality_${i}`);
          // Enable and rebuild docType once nationality is known
          const docTypeSel = document.getElementById(`pax_docType_${i}`);
          if (docTypeSel) {
              docTypeSel.disabled = false;
          }
          rebuildDocTypeSelect(i, sel.value, rules, t);
          updatePaxDocFields(i, sel.value, "", rules, "");
          syncPassengerAgeState(i);
      });
      w.appendChild(sel); }

    // docType — disabled until nationality chosen (register-identical guard)
    { const w   = mkField(`pax_docType_${i}`,"check_out_pax_doc_type");
      const sel = buildDocTypeSelect(`pax_docType_${i}`, prefill?.[`pax_nationality_${i}`]||"", rules, t, prefill?.[`pax_docType_${i}`]||"");
      // If prefill has no nationality, ensure disabled; nationality listener enables it
      if (!prefill?.[`pax_nationality_${i}`]) sel.disabled = true;
      // Guard: if user somehow clicks before selecting nationality
      sel.addEventListener("mousedown", (e) => {
          if (!document.getElementById(`pax_nationality_${i}`)?.value) {
              e.preventDefault();
              setPaxErr(`pax_docType_${i}`, tr().error_select_citizenship_first||"Please select your nationality first.");
              document.getElementById(`pax_nationality_${i}`)?.focus();
              setTimeout(() => clearPaxErr(`pax_docType_${i}`), 3000);
          }
      });
      sel.addEventListener("change", () => {
          clearPaxErr(`pax_docType_${i}`);
          const nat=(document.getElementById(`pax_nationality_${i}`)?.value||"").toUpperCase();
          updatePaxDocFields(i, nat, sel.value, rules, "");
          syncPassengerAgeState(i);
          ["pax_docNumber_","pax_fin_","pax_serial_"].forEach(p=>{
              const el=document.getElementById(p+i); if(el) el.value="";
          });
          // Update docNumber placeholder from doc_input_rules for this nationality+docType
          const docNumEl=document.getElementById(`pax_docNumber_${i}`);
          if(docNumEl){
              const natCode=document.getElementById(`pax_nationality_${i}`)?.value||"";
              const rule=getPaxDocInputRule(natCode, sel.value);
              if(rule?.placeholder) docNumEl.placeholder=rule.placeholder;
              else docNumEl.placeholder="";
          }
      });
      w.appendChild(sel); }

    // idCardSubtype (AZ new/old) — hidden by default
    { const w   = mkField(`pax_idCardSubtype_${i}`,"check_out_pax_id_card_subtype",true);
      const sel = document.createElement("select"); sel.id=`pax_idCardSubtype_${i}`;
      const ph  = document.createElement("option"); ph.value=""; ph.disabled=true; ph.selected=true;
      ph.textContent = t.check_out_pax_id_card_subtype||t.id_card_type||"ID card type";
      sel.appendChild(ph);
      sel.addEventListener("change", () => {
          clearPaxErr(`pax_idCardSubtype_${i}`);
          const nat=(document.getElementById(`pax_nationality_${i}`)?.value||"").toUpperCase();
          const dt=document.getElementById(`pax_docType_${i}`)?.value||"";
          const finEl=document.getElementById(`pax_fin_${i}`);
          const serEl=document.getElementById(`pax_serial_${i}`);
          if(finEl) finEl.value=""; if(serEl) serEl.value="";
          updatePaxDocFields(i, nat, dt, rules, sel.value);
      });
      w.appendChild(sel); }

    // fin (AZ new id_card) — hidden by default
    { const w  = mkField(`pax_fin_${i}`,"check_out_pax_fin",true);
      const el = document.createElement("input"); el.type="text"; el.id=`pax_fin_${i}`;
      // Localized placeholder: try fin_code (auth.json) then check_out_pax_fin, then English fallback
      el.placeholder = tr().fin_code || tr().check_out_pax_fin || "FIN Code"; el.maxLength=7;
      if (prefill?.[`pax_fin_${i}`]) el.value=prefill[`pax_fin_${i}`];
      el.addEventListener("input",()=>{
          const cursor=el.selectionStart;
          const cleaned=el.value.toUpperCase().replace(/[^A-Z0-9]/g,"").slice(0,7);
          if(el.value!==cleaned){el.value=cleaned;el.setSelectionRange(Math.min(cursor,cleaned.length),Math.min(cursor,cleaned.length));}
          if(cleaned.length===7){
              if(!PAX_FIN_RE.test(cleaned)) setPaxErr(`pax_fin_${i}`,tr().error_fin_format||"FIN must be 7 uppercase letters/numbers.");
              else clearPaxErr(`pax_fin_${i}`);
          } else { clearPaxErr(`pax_fin_${i}`); }
      });
      w.appendChild(el); }

    // serial (AZ old id_card) — hidden by default (single combined field AA1234567)
    // The first two characters are ALWAYS "AA" — mandatory, enforced on every keystroke.
    { const w  = mkField(`pax_serial_${i}`,"check_out_pax_serial",true);
      const el = document.createElement("input"); el.type="text"; el.id=`pax_serial_${i}`;
      el.placeholder=tr().serial_number||"AA1234567"; el.maxLength=9;
      if (prefill?.[`pax_serial_${i}`]) el.value=prefill[`pax_serial_${i}`];
      el.addEventListener("input",()=>{
          const cursor=el.selectionStart;
          // Step 1: force uppercase
          let raw=el.value.toUpperCase();
          // Step 2: enforce AA prefix — first two chars must always be "A"
          // Build allowed: "AA" + up to 7 digits
          let cleaned="AA";
          for(let k=0;k<raw.length&&cleaned.length<9;k++){
              const ch=raw[k];
              if(cleaned.length<2) continue; // skip (already forced "AA")
              if(/[0-9]/.test(ch)) cleaned+=ch;
          }
          // Preserve the "AA" prefix even if user types letters or tries to delete it
          if(!raw.startsWith("AA")) cleaned="AA"+cleaned.slice(2);
          // Cap at 9
          cleaned=cleaned.slice(0,9);
          if(el.value!==cleaned){
              el.value=cleaned;
              // Keep cursor after the AA prefix at minimum
              const pos=Math.max(2,Math.min(cursor,cleaned.length));
              el.setSelectionRange(pos,pos);
          }
          if(cleaned.length===9){
              if(!PAX_SERIAL_RE.test(cleaned)) setPaxErr(`pax_serial_${i}`,tr().error_serial_format||"Format: AA1234567 (2 letters + 7 digits).");
              else clearPaxErr(`pax_serial_${i}`);
          } else { clearPaxErr(`pax_serial_${i}`); }
      });
      // On focus: place cursor after "AA" if it's at position 0 or 1
      el.addEventListener("focus",()=>{
          if(!el.value) el.value="AA";
          if(el.selectionStart<2) el.setSelectionRange(2,2);
      });
      // Prevent backspace/delete from removing the mandatory "AA" prefix
      el.addEventListener("keydown",(e)=>{
          if((e.key==="Backspace"||e.key==="Delete")&&el.selectionStart<=2&&el.selectionEnd<=2){
              e.preventDefault();
          }
      });
      w.appendChild(el); }

    // docNumber (all other types) — hidden by default; sanitized + validated live
    // Placeholder is set from doc_input_rules at build time and updated when docType changes.
    { const w  = mkField(`pax_docNumber_${i}`,"check_out_pax_doc_number",true);
      const el = document.createElement("input"); el.type="text"; el.id=`pax_docNumber_${i}`;
      if (prefill?.[`pax_docNumber_${i}`]) el.value=prefill[`pax_docNumber_${i}`];
      // Set placeholder from rule at build time (e.g. AZ passport → P12345678)
      const initRule=getPaxDocInputRule(prefill?.[`pax_nationality_${i}`]||"", prefill?.[`pax_docType_${i}`]||"");
      if(initRule?.placeholder) el.placeholder=initRule.placeholder;
      el.addEventListener("input",()=>{
          const natCode=document.getElementById(`pax_nationality_${i}`)?.value||"";
          const dtCode=document.getElementById(`pax_docType_${i}`)?.value||"";
          const rule=getPaxDocInputRule(natCode,dtCode);
          // Update placeholder from rule on first keystroke (covers late docType selection)
          if(rule?.placeholder) el.placeholder=rule.placeholder;
          if(!rule){
              if(!el.value.trim()) setPaxErr(`pax_docNumber_${i}`,tr().error_docnum_required||"Document number is required.");
              else clearPaxErr(`pax_docNumber_${i}`);
              return;
          }
          const cursor=el.selectionStart;
          let val=rule.autoUppercase?el.value.toUpperCase():el.value;
          const keepRe=new RegExp(rule.keepPattern);
          let filtered=val.split("").filter(ch=>keepRe.test(ch)).join("").slice(0,rule.maxLength);
          if(rule.prefixPattern&&filtered.length>0){
              const prefixRe=new RegExp(rule.prefixPattern);
              while(filtered.length>0&&!prefixRe.test(filtered))filtered=filtered.slice(0,-1);
          }
          if(el.value!==filtered){el.value=filtered;el.setSelectionRange(Math.min(cursor,filtered.length),Math.min(cursor,filtered.length));}
          if(filtered.length>=(rule.minLength||1)&&rule.exactPattern){
              if(!new RegExp(rule.exactPattern).test(filtered)){
                  const errKey=rule.errorExactKey||"error_docnum_format";
                  setPaxErr(`pax_docNumber_${i}`,tr()[errKey]||"Invalid document number format.");
              } else { clearPaxErr(`pax_docNumber_${i}`); }
          } else { clearPaxErr(`pax_docNumber_${i}`); }
      });
      w.appendChild(el); }

    // docExpiry — hidden by default; 6-month validation (register-identical)
    { const w  = mkField(`pax_docExpiry_${i}`,"check_out_pax_doc_expiry",true);
      const el = document.createElement("input"); el.type="date"; el.id=`pax_docExpiry_${i}`;
      if (prefill?.[`pax_docExpiry_${i}`]) el.value=prefill[`pax_docExpiry_${i}`];
      el.addEventListener("change",()=>{
          if(!el.value){setPaxErr(`pax_docExpiry_${i}`,tr().error_expiry_required||"Expiry date is required.");return;}
          const [ey,em,ed]=el.value.split("-").map(Number);
          const expDate=new Date(ey,em-1,ed);
          const now=new Date();
          const today=new Date(now.getFullYear(),now.getMonth(),now.getDate());
          const minValid=new Date(now.getFullYear(),now.getMonth()+6,now.getDate());
          if(expDate<=today||expDate<minValid)
              setPaxErr(`pax_docExpiry_${i}`,tr().error_expiry_6months||"The document must be valid for at least 6 months.");
          else clearPaxErr(`pax_docExpiry_${i}`);
      });
      w.appendChild(el); }


    // ── Phone: 3-step chain exactly like register.js ──────────────────
    // Step 1: Country code select (stores ISO code, shows "+NNN - Country")
    { const wCode = mkField(`pax_phoneCountry_${i}`,"check_out_pax_phone_country");
      const codeEl = document.createElement("select");
      codeEl.id = `pax_phoneCountry_${i}`;
      const codePh = document.createElement("option");
      codePh.value=""; codePh.disabled=true; codePh.selected=true;
      codePh.textContent = t.check_out_pax_phone_country_placeholder||"Country code";
      codeEl.appendChild(codePh);
      // Populate from countries.json exactly like register.js loadPhoneCountryCodes()
      // Option value = ISO code; display = "+NNN - CountryName"
      fetch("../../data/config/countries.json")
          .then(r=>r.json())
          .then(codes=>{
              const lang=localStorage.getItem("lang")||"en";
              const files={az:"countries_az.json",en:"countries_en.json",ru:"countries_ru.json"};
              fetch(`../../data/config/${files[lang]}`)
                  .then(r2=>r2.json())
                  .then(names=>{
                      const sorted=Object.entries(names)
                          .map(([iso,name])=>{
                              const entry=codes.find(c=>c.code===iso);
                              return entry?{iso,name,phone:entry.phone_code}:null;
                          })
                          .filter(Boolean)
                          .sort((a,b)=>a.name.localeCompare(b.name,lang));
                      sorted.forEach(({iso,name,phone})=>{
                          const o=document.createElement("option");
                          o.value=iso; o.dataset.callingCode=phone;
                          o.textContent=`${phone} - ${name}`;
                          // Match prefill by ISO code
                          if(prefill?.[`pax_phoneCountry_${i}`]===iso)o.selected=true;
                          codeEl.appendChild(o);
                      });
                  });
          })
          .catch(()=>{});
      codeEl.addEventListener("change",()=>{
          clearPaxErr(`pax_phoneCountry_${i}`);
          const rule=paxGetPhoneRule(codeEl.value);
          // Reset downstream fields
          const prefixEl=document.getElementById(`pax_phonePrefix_${i}`);
          const phoneEl=document.getElementById(`pax_phone_${i}`);
          if(prefixEl) prefixEl.value="";
          if(phoneEl)  { phoneEl.value=""; clearPaxErr(`pax_phone_${i}`); }
          // Step 2: show/hide prefix selector (register.js updatePrefixSelector)
          const prefixWrap=prefixEl?.closest(".pax-field");
          if(rule.prefixRequired&&rule.prefixes?.length){
              if(prefixEl){
                  prefixEl.innerHTML="";
                  const ph=document.createElement("option"); ph.value=""; ph.disabled=true; ph.selected=true;
                  ph.textContent=tr().phone_prefix||"Phone prefix"; prefixEl.appendChild(ph);
                  rule.prefixes.forEach(p=>{
                      const o=document.createElement("option"); o.value=p; o.textContent=p;
                      prefixEl.appendChild(o);
                  });
              }
              if(prefixWrap) prefixWrap.classList.remove("pax-field-hidden");
              // Phone input stays hidden until prefix chosen
              phoneEl?.closest(".pax-field")?.classList.add("pax-field-hidden");
          } else {
              if(prefixWrap) prefixWrap.classList.add("pax-field-hidden");
              // No prefix required — show phone input directly
              const phoneWrap=phoneEl?.closest(".pax-field");
              if(phoneWrap) phoneWrap.classList.toggle("pax-field-hidden",!codeEl.value);
              paxUpdatePhonePlaceholder(codeEl.value, phoneEl, "");
          }
      });
      wCode.appendChild(codeEl); }

    // Step 2: Prefix selector (hidden by default; shown when country requires it)
    { const hasPrefillCountry=!!prefill?.[`pax_phoneCountry_${i}`];
      const prefillRule=hasPrefillCountry?paxGetPhoneRule(prefill[`pax_phoneCountry_${i}`]):{prefixRequired:false};
      const wPrefix=mkField(`pax_phonePrefix_${i}`,"check_out_pax_phone_prefix",
          !(hasPrefillCountry&&prefillRule.prefixRequired));
      const prefixEl=document.createElement("select"); prefixEl.id=`pax_phonePrefix_${i}`;
      const prefixPh=document.createElement("option"); prefixPh.value=""; prefixPh.disabled=true; prefixPh.selected=true;
      prefixPh.textContent=t.check_out_pax_phone_prefix||tr().phone_prefix||"Phone prefix";
      prefixEl.appendChild(prefixPh);
      if(hasPrefillCountry&&prefillRule.prefixRequired&&prefillRule.prefixes){
          prefillRule.prefixes.forEach(p=>{
              const o=document.createElement("option"); o.value=p; o.textContent=p;
              if(prefill?.[`pax_phonePrefix_${i}`]===p) o.selected=true;
              prefixEl.appendChild(o);
          });
      }
      prefixEl.addEventListener("change",()=>{
          clearPaxErr(`pax_phonePrefix_${i}`);
          const phoneEl=document.getElementById(`pax_phone_${i}`);
          if(phoneEl) phoneEl.value="";
          clearPaxErr(`pax_phone_${i}`);
          const phoneWrap=phoneEl?.closest(".pax-field");
          if(phoneWrap) phoneWrap.classList.toggle("pax-field-hidden",!prefixEl.value);
          const iso=document.getElementById(`pax_phoneCountry_${i}`)?.value||"";
          paxUpdatePhonePlaceholder(iso,phoneEl,prefixEl.value);
      });
      wPrefix.appendChild(prefixEl); }

    // Step 3: Phone number input (hidden until country or prefix chosen)
    { const hasPrefillPhone=!!prefill?.[`pax_phoneCountry_${i}`];
      const wPhone=mkField(`pax_phone_${i}`,"check_out_pax_phone",!hasPrefillPhone);
      const phoneEl=document.createElement("input");
      phoneEl.type="tel"; phoneEl.id=`pax_phone_${i}`;
      phoneEl.placeholder=t.check_out_pax_phone_placeholder||"Phone number";
      if(prefill?.[`pax_phone_${i}`]) phoneEl.value=prefill[`pax_phone_${i}`];
      phoneEl.addEventListener("input",()=>{
          const iso=document.getElementById(`pax_phoneCountry_${i}`)?.value||"";
          paxFormatPhone(iso,phoneEl);
          const prefixVal=document.getElementById(`pax_phonePrefix_${i}`)?.value||"";
          const errKey=paxValidatePhone(iso,phoneEl.value,prefixVal);
          if(errKey) setPaxErr(`pax_phone_${i}`,tr()[errKey]||tr().error_phone_format||"Invalid phone number.");
          else clearPaxErr(`pax_phone_${i}`);
      });
      phoneEl.addEventListener("blur",()=>{
          const iso=document.getElementById(`pax_phoneCountry_${i}`)?.value||"";
          const prefixVal=document.getElementById(`pax_phonePrefix_${i}`)?.value||"";
          if(!phoneEl.value.trim()) return;
          const errKey=paxValidatePhone(iso,phoneEl.value,prefixVal);
          if(errKey) setPaxErr(`pax_phone_${i}`,tr()[errKey]||tr().error_phone_format||"Invalid phone number.");
          else clearPaxErr(`pax_phone_${i}`);
      });
      // Guard: phone requires country code — identical to register.js
      ["focus","mousedown","click"].forEach(evt=>phoneEl.addEventListener(evt,(e)=>{
          const iso=document.getElementById(`pax_phoneCountry_${i}`)?.value||"";
          if(!iso){
              e.preventDefault&&e.preventDefault();
              setPaxErr(`pax_phone_${i}`,tr().error_select_phone_code_first||"Please select a country calling code first.");
              document.getElementById(`pax_phoneCountry_${i}`)?.focus();
              setTimeout(()=>clearPaxErr(`pax_phone_${i}`),3000);
              return;
          }
          const rule=paxGetPhoneRule(iso);
          const prefixVal=document.getElementById(`pax_phonePrefix_${i}`)?.value||"";
          if(rule.prefixRequired&&!prefixVal){
              e.preventDefault&&e.preventDefault();
              setPaxErr(`pax_phonePrefix_${i}`,tr().error_phone_prefix_required||"Please select a phone prefix.");
              document.getElementById(`pax_phonePrefix_${i}`)?.focus();
          }
      }));
      wPhone.appendChild(phoneEl); }

    card.appendChild(grid);

    // Restore doc section visibility from prefill (all passengers use full chain)
    if (prefill?.[`pax_docType_${i}`]) {
        updatePaxDocFields(i, prefill[`pax_nationality_${i}`]||"",
            prefill[`pax_docType_${i}`], rules, prefill[`pax_idCardSubtype_${i}`]||"");
    }
    // Restore phone placeholder from prefill
    if (prefill?.[`pax_phoneCountry_${i}`]) {
        const pEl = document.getElementById(`pax_phone_${i}`);
        paxUpdatePhonePlaceholder(prefill[`pax_phoneCountry_${i}`], pEl, prefill[`pax_phonePrefix_${i}`]||"");
    }

    // Re-apply lock when "This is me" was active for any passenger
    if (prefill?._thisIsMe) { setTimeout(() => lockPassengerForm(i), 0); }

    // ── Owner auto-detection (ALL passengers) ────────────────────────
    // Runs for every passenger card (i = 0, 1, 2, …).
    // The moment any unique identity field matches the authenticated
    // user's profile, "This Passenger Is Me" is enabled, the profile
    // is loaded into Passenger 0, and this card is cleared (so the
    // owner always ends up as Passenger 1).
    //
    // Profile fetch uses a module-level shared Promise so all cards
    // share one network request regardless of how many are open.
    {
        let _detectTimer = null;

        /**
         * Normalise any phone representation to a pure digit string:
         *   calling-code-digits + subscriber-digits
         *
         * Uses paxGetPhoneRule(isoCode) — the same function that drives all
         * phone formatting and validation in the passenger form — as the single
         * source of truth.  When phone_validation.json is updated, both the
         * form-side and profile-side normalisations automatically inherit the
         * new rules with no additional changes required.
         *
         * @param {string} isoCode       ISO-3166 country code (e.g. "AZ")
         * @param {string} callingCode   E.164 calling code (e.g. "+994")
         * @param {string} nationalNumber  Full national number digits already
         *                               assembled (prefix + subscriber for
         *                               prefixRequired countries, or just
         *                               subscriber for others).
         */
        const normalizePhoneDigits = (isoCode, callingCode, nationalNumber) => {
            if (!callingCode || !nationalNumber) return "";
            // paxGetPhoneRule is the single source of truth (phone_validation.json).
            // Called for consistency — rule-based length gating is intentionally
            // omitted here; it is handled by paxValidatePhone in the input handler.
            if (isoCode) paxGetPhoneRule(isoCode);
            const ccDigits  = callingCode.replace(/\D/g, "");
            const natDigits = nationalNumber.replace(/\D/g, "");
            if (!ccDigits || !natDigits) return "";
            return ccDigits + natDigits;
        };

        /**
         * Build the normalised phone string from the current passenger card fields.
         * Reads: phone country select (ISO code + data-callingCode),
         *        phone prefix select, phone number input.
         */
        const buildFormPhone = (cardIndex) => {
            const isoEl = document.getElementById(`pax_phoneCountry_${cardIndex}`);
            const iso   = isoEl?.value || "";
            if (!iso) return "";
            const callingCode = isoEl?.selectedOptions?.[0]?.dataset?.callingCode || "";
            if (!callingCode) return "";
            const pfx = document.getElementById(`pax_phonePrefix_${cardIndex}`)?.value || "";
            const ph  = (document.getElementById(`pax_phone_${cardIndex}`)?.value || "").replace(/\D/g, "");
            if (!ph) return "";
            // Assemble national number exactly as Register does via buildFullPhoneNumber():
            // prefix + subscriber (empty prefix for non-prefixRequired countries).
            const national = pfx + ph;
            return normalizePhoneDigits(iso, callingCode, national);
        };

        /**
         * Build the normalised phone string from the authenticated profile.
         * profile.callingCode is "+NNN" (always set by GetCurrentUserAsync);
         * profile.subscriberPhone is the full national number (prefix+subscriber).
         * profile.phoneCountryCode is the ISO code — may be empty for legacy users,
         * so we treat it as optional rather than a hard gate.
         */
        const buildProfilePhone = (profile) => {
            const callingCode = profile.callingCode   || "";
            const national    = profile.subscriberPhone || "";
            if (!callingCode || !national) return "";
            const iso = profile.phoneCountryCode || "";   // optional — used only for rule lookup
            return normalizePhoneDigits(iso, callingCode, national);
        };

        const runOwnerDetect = async () => {
            // Check if any passenger already has "This is me" selected
            const count = parseInt(booking.passengers) || 1;
            for (let j = 0; j < count; j++) {
                const cbJ = document.getElementById(`paxThisIsMe_${j}`);
                if (cbJ?.checked) return; // Owner already assigned, don't override
            }

            const profile = await _getOwnerProfile();
            if (!profile) return;

            // ── Stored identity (FIN, serial, or passport number) ─────
            const storedDoc  = (profile.documentNumber || "").trim().toUpperCase();

            // ── Read the active doc fields for this card ──────────────
            // Use the `i`-indexed IDs (not hardcoded 0) to read from the
            // correct card regardless of which passenger is being edited.
            const finVal    = (document.getElementById(`pax_fin_${i}`)?.value    || "").trim().toUpperCase();
            const serialVal = (document.getElementById(`pax_serial_${i}`)?.value || "").trim().toUpperCase();
            const docNumVal = (document.getElementById(`pax_docNumber_${i}`)?.value || "").trim().toUpperCase();

            // ── Phone comparison ──────────────────────────────────────
            const formPhone    = buildFormPhone(i);
            const profilePhone = buildProfilePhone(profile);

            // ── Match on ANY single unique value ──────────────────────
            const matched =
                (storedDoc && finVal    && finVal    === storedDoc) ||
                (storedDoc && serialVal && serialVal === storedDoc) ||
                (storedDoc && docNumVal && docNumVal === storedDoc) ||
                (formPhone && profilePhone && formPhone.length > 3 && formPhone === profilePhone);

            if (!matched) return;

            // ── Activate owner on the DETECTED passenger (i) ──────────
            // Use the unified owner assignment function - same as manual selection
            const cbI = document.getElementById(`paxThisIsMe_${i}`);
            if (cbI) {
                cbI.checked = true;
                // Use the same handler as manual checkbox click
                // This ensures identical behavior: card moves to top, others hide, etc.
                handleThisIsMeToggle(i, true);
            }
        };

        const scheduleOwnerDetect = () => {
            clearTimeout(_detectTimer);
            _detectTimer = setTimeout(runOwnerDetect, 30);
        };

        // Use card.querySelector — card is not yet in the document at this
        // point so document.getElementById would return null.
        [`pax_fin_${i}`, `pax_serial_${i}`, `pax_docNumber_${i}`].forEach(fid => {
            const el = card.querySelector(`#${fid}`);
            if (el) {
                el.addEventListener("input", scheduleOwnerDetect);
                el.addEventListener("blur",  runOwnerDetect);
            }
        });
        const phoneElI = card.querySelector(`#pax_phone_${i}`);
        if (phoneElI) {
            phoneElI.addEventListener("input", scheduleOwnerDetect);
            phoneElI.addEventListener("blur",  runOwnerDetect);
        }
    }

    // ── Duplicate identity detection (all passengers) ─────────────────
    // When a passenger enters a document number or phone, check that no
    // other passenger in the same booking already holds the same value.
    // Fires live on input AND on blur — instantly, without waiting for submit.
    // Uses card.querySelector so listeners attach correctly before the card
    // is appended to the document.
    const attachDuplicateCheck = (fieldId, getComparableValue) => {
        const el = card.querySelector(`#${fieldId}`);
        if (!el) return;
        const check = () => {
            const myVal = getComparableValue();
            if (!myVal) return;
            const count = parseInt(booking.passengers) || 1;
            for (let j = 0; j < count; j++) {
                if (j === i) continue;
                const otherVal = getComparableValue(j);
                if (otherVal && myVal === otherVal) {
                    setPaxErr(fieldId, tr().error_doc_duplicate || "This identity information is already used by another passenger.");
                    return;
                }
            }
            clearPaxErr(fieldId);
        };
        el.addEventListener("input", check);
        el.addEventListener("blur",  check);
    };

    const getDocVal = (idx = i) => {
        const nat = (document.getElementById(`pax_nationality_${idx}`)?.value || "").toUpperCase();
        const dt  = document.getElementById(`pax_docType_${idx}`)?.value || "";
        const sub = document.getElementById(`pax_idCardSubtype_${idx}`)?.value || "";
        if (nat === "AZ" && dt === "id_card") {
            if (sub === "new") return (document.getElementById(`pax_fin_${idx}`)?.value || "").trim().toUpperCase();
            if (sub === "old") return (document.getElementById(`pax_serial_${idx}`)?.value || "").trim().toUpperCase();
        }
        return (document.getElementById(`pax_docNumber_${idx}`)?.value || "").trim().toUpperCase();
    };

    const getPhoneVal = (idx = i) => {
        const iso = document.getElementById(`pax_phoneCountry_${idx}`)?.value || "";
        const pfx = document.getElementById(`pax_phonePrefix_${idx}`)?.value || "";
        const ph  = (document.getElementById(`pax_phone_${idx}`)?.value || "").replace(/\D/g,"");
        return iso + pfx + ph;
    };

    // Attach duplicate check on document number fields
    ["pax_fin_", "pax_serial_", "pax_docNumber_"].forEach(prefix => {
        attachDuplicateCheck(`${prefix}${i}`, (idx) => getDocVal(idx ?? i));
    });
    // Attach duplicate check on phone
    attachDuplicateCheck(`pax_phone_${i}`, (idx) => getPhoneVal(idx ?? i));

    return card;
}

/**
 * Fill ALL profile fields for passenger paxIndex from the authenticated user.
 * Called when "This passenger is me" is checked, or when the auto-detect
 * logic recognises the entered document number as belonging to this account.
 *
 * Fills: firstName, lastName, DOB, gender, nationality, docType, doc fields
 *        (AZ id_card → FIN or serial; all others → docNumber), docExpiry,
 *        phone country code, phone number.
 *
 * After filling, every field is locked read-only and the state is persisted.
 */
async function applyUserToForm(paxIndex) {
    const result = await AuthAPI.getMe();
    if (!result.ok || !result.data) return;

    const p = result.data;

    // Helper: set a field value only when the value is non-empty.
    const set = (id, val) => {
        const el = document.getElementById(id);
        if (el && val !== null && val !== undefined && val !== "") el.value = val;
    };

    // ── Personal fields ───────────────────────────────────────────────
    set(`pax_firstName_${paxIndex}`, p.firstName);
    set(`pax_lastName_${paxIndex}`,  p.lastName);
    set(`pax_dob_${paxIndex}`,       p.birthDate);      // yyyy-MM-dd from backend
    set(`pax_gender_${paxIndex}`,    p.gender);          // "male" | "female" (lowercase)

    // ── Nationality → rebuild doc-type select ─────────────────────────
    const natEl = document.getElementById(`pax_nationality_${paxIndex}`);
    if (natEl && p.citizenshipCountryCode) {
        natEl.value = p.citizenshipCountryCode;
        const rules = await loadDocRulesForCheckout();
        rebuildDocTypeSelect(paxIndex, p.citizenshipCountryCode, rules, window.translations || {});
    }

    // ── Document type + document fields ───────────────────────────────
    const docTypeMap = { Passport: "passport", IdCard: "id_card" };
    const docTypeVal = docTypeMap[p.documentType] || "passport";
    set(`pax_docType_${paxIndex}`, docTypeVal);

    const rules      = await loadDocRulesForCheckout();
    const natCode    = p.citizenshipCountryCode || "";
    const isAzIdCard = natCode.toUpperCase() === "AZ" && docTypeVal === "id_card";

    if (isAzIdCard && p.documentNumber) {
        // Detect AZ id_card sub-type from the document number format:
        //   FIN  → 7 uppercase alphanumeric chars with ≥1 letter + ≥1 digit
        //   Serial → AA1234567 (2 letters + 7 digits)
        const num     = p.documentNumber.trim().toUpperCase();
        const isNew   = PAX_FIN_RE.test(num);
        const subType = isNew ? "new" : "old";
        updatePaxDocFields(paxIndex, natCode, docTypeVal, rules, subType);
        set(isNew ? `pax_fin_${paxIndex}` : `pax_serial_${paxIndex}`, num);
        // Also set the idCardSubtype selector
        const subSel = document.getElementById(`pax_idCardSubtype_${paxIndex}`);
        if (subSel) subSel.value = subType;
    } else {
        updatePaxDocFields(paxIndex, natCode, docTypeVal, rules, "");
        set(`pax_docNumber_${paxIndex}`, p.documentNumber);
    }

    set(`pax_docExpiry_${paxIndex}`, p.expiryDate);     // yyyy-MM-dd from backend

    // ── Phone country code + subscriber number ────────────────────────
    // p.phoneCountryCode: ISO-3166 code (e.g. "AZ") — stored in AppUser.PhoneCountryCode
    // p.callingCode: "+994" fallback for legacy rows where PhoneCountryCode is empty
    // The phone country <select> stores option values as ISO codes.
    const phoneIsoCode = p.phoneCountryCode || "";
    const phoneFallbackCode = p.callingCode || "";

    if (phoneIsoCode || phoneFallbackCode) {
        const codeEl = document.getElementById(`pax_phoneCountry_${paxIndex}`);
        if (codeEl) {
            const trySet = (attempt) => {
                // Match by ISO code first (accurate); fallback to calling code (data-calling-code attr)
                let matched = false;
                if (phoneIsoCode) {
                    matched = Array.from(codeEl.options).some(o => o.value === phoneIsoCode);
                }
                if (!matched && phoneFallbackCode) {
                    // Find option whose data-callingCode matches "+994"
                    matched = Array.from(codeEl.options).some(o => o.dataset.callingCode === phoneFallbackCode);
                    if (matched) {
                        const opt = Array.from(codeEl.options).find(o => o.dataset.callingCode === phoneFallbackCode);
                        if (opt) {
                            codeEl.value = opt.value;
                            matched = true;
                        }
                    }
                }

                if (matched && phoneIsoCode) {
                    codeEl.value = phoneIsoCode;
                }

                if (codeEl.value) {
                    // Fire change event to rebuild prefix + phone visibility
                    codeEl.dispatchEvent(new Event("change", { bubbles: true }));

                    const isoForRule = codeEl.value;
                    const rule = paxGetPhoneRule(isoForRule);

                    if (rule.prefixRequired && rule.prefixLength && p.subscriberPhone) {
                        const prefix     = p.subscriberPhone.slice(0, rule.prefixLength);
                        const subscriber = p.subscriberPhone.slice(rule.prefixLength);
                        setTimeout(() => {
                            const prefixEl = document.getElementById(`pax_phonePrefix_${paxIndex}`);
                            if (prefixEl && rule.prefixes?.includes(prefix)) {
                                prefixEl.value = prefix;
                                prefixEl.dispatchEvent(new Event("change", { bubbles: true }));
                                setTimeout(() => {
                                    const phoneEl = document.getElementById(`pax_phone_${paxIndex}`);
                                    if (phoneEl) {
                                        phoneEl.value = subscriber;
                                        paxFormatPhone(isoForRule, phoneEl);
                                    }
                                }, 30);
                            } else {
                                // Prefix not in list — put full subscriber in phone field
                                const phoneEl = document.getElementById(`pax_phone_${paxIndex}`);
                                if (phoneEl) {
                                    const phoneWrap = phoneEl.closest(".pax-field");
                                    if (phoneWrap) phoneWrap.classList.remove("pax-field-hidden");
                                    phoneEl.value = p.subscriberPhone;
                                    paxFormatPhone(isoForRule, phoneEl);
                                }
                            }
                        }, 50);
                    } else if (p.subscriberPhone) {
                        setTimeout(() => {
                            const phoneWrap = document.getElementById(`pax_phone_${paxIndex}`)?.closest(".pax-field");
                            if (phoneWrap) phoneWrap.classList.remove("pax-field-hidden");
                            const phoneEl = document.getElementById(`pax_phone_${paxIndex}`);
                            if (phoneEl) {
                                phoneEl.value = p.subscriberPhone;
                                paxFormatPhone(isoForRule, phoneEl);
                            }
                        }, 50);
                    }
                } else if (attempt < 25) {
                    setTimeout(() => trySet(attempt + 1), 150);
                }
            };
            trySet(0);
        }
    }

    syncPassengerAgeState(paxIndex, { autoCheckMinor: true });
    // Lock all fields — every profile field must be read-only while checked
    lockPassengerForm(paxIndex);
    // Persist the filled + locked state so it survives navigation
    savePassengerFormData();
}

/** Clear all fields for one passenger card and remove the read-only lock. */
function clearPassengerForm(paxIndex) {
    getPaxFieldIds(paxIndex).forEach(id => {
        const el = document.getElementById(id);
        if (el) el.value = "";
    });
    // Hide all doc section fields (reset to blank state)
    updatePaxDocFields(paxIndex, "", "", DOC_RULES_CHECKOUT || {}, "");
    unlockPassengerForm(paxIndex);
    syncPassengerAgeState(paxIndex, { autoCheckMinor: true });
    savePassengerFormData();
}

/** Collect current form values into a plain array (one object per passenger). */
function collectPassengerFormData() {
    const count   = parseInt(booking.passengers) || 1;
    const results = [];
    for (let i = 0; i < count; i++) {
        const get = id => document.getElementById(id)?.value || "";
        const cb  = document.getElementById(`paxThisIsMe_${i}`);
        const minorCb = document.getElementById(`paxMinor_${i}`);
        results.push({
            _thisIsMe:                      cb?.checked || false,
            _minorChecked:                  minorCb?.checked || false,
            [`pax_firstName_${i}`]:         get(`pax_firstName_${i}`),
            [`pax_lastName_${i}`]:          get(`pax_lastName_${i}`),
            [`pax_dob_${i}`]:               get(`pax_dob_${i}`),
            [`pax_gender_${i}`]:            get(`pax_gender_${i}`),
            [`pax_nationality_${i}`]:       get(`pax_nationality_${i}`),
            [`pax_docType_${i}`]:           get(`pax_docType_${i}`),
            [`pax_idCardSubtype_${i}`]:     get(`pax_idCardSubtype_${i}`),
            [`pax_fin_${i}`]:               get(`pax_fin_${i}`),
            [`pax_serial_${i}`]:            get(`pax_serial_${i}`),
            [`pax_docNumber_${i}`]:         get(`pax_docNumber_${i}`),
            [`pax_docExpiry_${i}`]:         get(`pax_docExpiry_${i}`),
            [`pax_phoneCountry_${i}`]:      get(`pax_phoneCountry_${i}`),
            [`pax_phonePrefix_${i}`]:       get(`pax_phonePrefix_${i}`),
            [`pax_phone_${i}`]:             get(`pax_phone_${i}`)
        });
    }
    return results;
}

/**
 * Validate all passenger forms.
 * Returns an array of passenger data objects when valid, or null when invalid.
 * Also validates seats count == passenger count.
 */
function validatePassengerForms() {
    const t        = window.translations || {};
    const count    = parseInt(booking.passengers) || 1;
    const errEl    = document.getElementById("paxSectionError");
    let   allValid = true;

    const seatCount = booking.selectedSeats?.length ?? 0;
    if (seatCount !== count) {
        if (errEl) {
            errEl.textContent = t.check_out_pax_error_seats ||
                "Number of selected seats must match passenger count.";
            errEl.classList.add("visible");
        }
        return null;
    }

    const passengerResults = [];

    for (let i = 0; i < count; i++) {
        const get = id => (document.getElementById(id)?.value || "").trim();
        const minorCb = document.getElementById(`paxMinor_${i}`);

        if (lockedPassengers.has(i)) {
            // Locked — data from auth profile, guaranteed valid.
            // Only check non-empty presence for every field that could be set.
            const required = [
                `pax_firstName_${i}`, `pax_lastName_${i}`,
                `pax_dob_${i}`,       `pax_gender_${i}`,
                `pax_nationality_${i}`, `pax_docType_${i}`,
                `pax_docExpiry_${i}`
            ];
            // Also check the doc number field that is currently visible
            const natI = get(`pax_nationality_${i}`).toUpperCase();
            const dtI  = get(`pax_docType_${i}`);
            if (natI === "AZ" && dtI === "id_card") {
                const subI = get(`pax_idCardSubtype_${i}`);
                required.push(`pax_idCardSubtype_${i}`);
                if (subI === "new")       required.push(`pax_fin_${i}`);
                else if (subI === "old")  required.push(`pax_serial_${i}`);
            } else {
                required.push(`pax_docNumber_${i}`);
            }
            let cardValid = true;
            required.forEach(id => {
                const el  = document.getElementById(id);
                const val = (el?.value || "").trim();
                if (!val) { el?.classList.add("field-error"); cardValid = false; }
                else       { el?.classList.remove("field-error"); }
            });
            if (!cardValid) allValid = false;
        } else {
            if (!validatePassengerCard(i)) allValid = false;
        }

        // Resolve document fields based on document type and subtype
        const natCode    = get(`pax_nationality_${i}`).toUpperCase();
        const dtCode     = get(`pax_docType_${i}`);
        const subCode    = get(`pax_idCardSubtype_${i}`);
        const isAzIdCard = natCode === "AZ" && dtCode === "id_card";
        
        // Determine which document fields apply based on document type/subtype
        let documentNumber = null;
        let documentSubtype = null;
        let finCode = null;
        let serialNumber = null;

        if (isAzIdCard && subCode === "new") {
            // New generation ID card: uses FIN
            documentSubtype = "new";
            finCode = get(`pax_fin_${i}`);
        } else if (isAzIdCard && subCode === "old") {
            // Old generation ID card: uses Serial Number
            documentSubtype = "old";
            serialNumber = get(`pax_serial_${i}`);
        } else {
            // Passport or other documents: uses Document Number
            documentNumber = get(`pax_docNumber_${i}`);
        }

        passengerResults.push({
            passengerIndex:   i,
            firstName:        get(`pax_firstName_${i}`),
            lastName:         get(`pax_lastName_${i}`),
            dateOfBirth:      get(`pax_dob_${i}`),
            gender:           get(`pax_gender_${i}`),
            nationality:      get(`pax_nationality_${i}`),
            documentType:     dtCode,
            documentSubtype:  documentSubtype,
            finCode:          finCode,
            serialNumber:     serialNumber,
            documentNumber:   documentNumber,
            documentExpiryDate: get(`pax_docExpiry_${i}`),
            phoneCountryCode: get(`pax_phoneCountry_${i}`),
            phonePrefix:      get(`pax_phonePrefix_${i}`),
            phoneNumber:      get(`pax_phone_${i}`),
            isMinor:          minorCb?.checked || false,
            seatCode:         (() => {
                const s = booking.selectedSeats?.[i];
                return s ? (typeof s === "object" ? s.seatCode : s) : null;
            })()
        });
    }

    if (!allValid) {
        if (errEl) {
            errEl.textContent = t.check_out_pax_error_required ||
                "Please complete all passenger fields.";
            errEl.classList.add("visible");
        }
        document.querySelector(".pax-field input.field-error, .pax-field select.field-error")
            ?.scrollIntoView({ behavior: "smooth", block: "center" });
        return null;
    }

    if (errEl) errEl.classList.remove("visible");
    return passengerResults;
}


/* =========================
   SEAT RESERVATION AFTER PAYMENT
========================= */
/**
 * Reserve all selected seats using an already-created booking ID.
 * The booking must be created by the pay button BEFORE this is called.
 * This function must NEVER call createBooking() — doing so would create a
 * second duplicate booking.
 *
 * @param {number} bookingId - The ID returned by createBooking() in the pay button.
 * @returns {Promise<boolean>} true when all seats reserved successfully.
 */
async function reserveAllSeats(bookingId) {
    const selectedSeats = booking.selectedSeats || [];
    if (selectedSeats.length === 0) {
        console.warn("No seats to reserve");
        return true; // No seats selected — not an error
    }

    const flightId = booking.flightId;
    if (!flightId) {
        console.error("No flightId in booking");
        return false;
    }

    if (!bookingId) {
        console.error("[reserveAllSeats] bookingId is required — cannot reserve without a booking");
        return false;
    }

    try {
        // Reserve all seats using the already-created bookingId.
        // selectedSeats is [{seatId, seatCode, cabinClass}].
        // Handles legacy plain-string entries too.
        const passengers = booking.passengers_data || [];
        const reservationPromises = selectedSeats.map((seatEntry, index) => {
            const seatId   = (typeof seatEntry === "object") ? seatEntry.seatId   : null;
            const seatCode = (typeof seatEntry === "object") ? seatEntry.seatCode : seatEntry;
            const passengerName = passengers[index]
                ? `${passengers[index].firstName} ${passengers[index].lastName}`.trim()
                : "Unknown Passenger";

            return reserveSingleSeat(flightId, bookingId, seatId, seatCode, passengerName);
        });

        const results    = await Promise.all(reservationPromises);
        const allSuccess = results.every(result => result === true);

        if (allSuccess) {
            console.log(`[reserveAllSeats] Successfully reserved ${selectedSeats.length} seat(s)`);
            booking.status = "confirmed";
            localStorage.setItem("selectedBooking", JSON.stringify(booking));
        }
        
        return allSuccess;
    } catch (error) {
        console.error("Seat reservation error:", error);
        return false;
    }
}

/**
 * Create a booking in the backend and return the booking ID.
 * @returns {Promise<number|null>} Booking ID or null if failed
 */
async function createBooking() {
    try {
        const token = localStorage.getItem('access_token');
        if (!token) {
            console.error("No access token available");
            return null;
        }

        // Build the booking request
        const bookingRequest = {
            flightId: booking.flightId,
            cabinClass: booking.cabinClass || "Economy",
            tripType: booking.tripType || "one-way",
            passengerCount: booking.passengers || 1,
            departureDate: booking.flightDate,
            returnDate: booking.returnDate || null,
            // selectedSeats is [{seatId,seatCode,cabinClass}]; backend wants comma-separated codes.
            selectedSeat: (booking.selectedSeats || [])
                .map(s => (typeof s === "object" ? s.seatCode : s))
                .filter(Boolean)
                .join(", "),
            selectedSeatType: booking.seatType || null,
            // Seat-type surcharge total — stored on the booking so My Reservations
            // can display the correct seat price from the backend (not derived).
            seatExtraTotal: Number(booking.seatExtraTotal || 0),
            passengerExtras: booking.passengerExtrasPayload || [],
            passengers: booking.passengers_data || []
        };
        
        console.log('[Booking Creation Request] Full payload:', JSON.stringify(bookingRequest, null, 2));
        console.log('[Booking Creation Request] Passenger extras:', bookingRequest.passengerExtras);

        const response = await fetch(`${window.API_BASE_URL}/bookings`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'Authorization': `Bearer ${token}`
            },
            body: JSON.stringify(bookingRequest)
        });

        if (!response.ok) {
            const errorData = await response.json().catch(() => ({}));
            console.error("Failed to create booking:", errorData);
            return null;
        }

        const bookingResponse = await response.json();
        console.log("Booking created successfully:", bookingResponse);
        
        // Return the booking ID
        return bookingResponse.id || bookingResponse.bookingId || null;
    } catch (error) {
        console.error("Error creating booking:", error);
        return null;
    }
}

/**
 * Reserve a single seat via backend API.
 * @param {number} flightId - Flight ID
 * @param {number} bookingId - Booking ID
 * @param {number|null} seatId - DB seat ID (from stored seat object — no lookup needed)
 * @param {string} seatCode - Seat code for logging (e.g. "28A")
 * @param {string} passengerName - Passenger full name
 * @returns {Promise<boolean>} true if successful
 */
async function reserveSingleSeat(flightId, bookingId, seatId, seatCode, passengerName) {
    try {
        if (!seatId) {
            console.error(`[reserveSingleSeat] No seatId for seat ${seatCode} — cannot reserve`);
            return false;
        }

        const response = await fetch(`${window.API_BASE_URL}/seats/reserve`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'Authorization': `Bearer ${localStorage.getItem('access_token') || ''}`
            },
            body: JSON.stringify({
                flightId:      flightId,
                bookingId:     bookingId,
                seatId:        seatId,
                passengerName: passengerName
            })
        });

        if (!response.ok) {
            const errorData = await response.json().catch(() => ({}));
            console.error(`Failed to reserve seat ${seatCode} (id=${seatId}):`, errorData);
            return false;
        }

        const result = await response.json();
        console.log(`Seat ${seatCode} (id=${seatId}) reserved successfully:`, result);
        return true;
    } catch (error) {
        console.error(`Error reserving seat ${seatCode}:`, error);
        return false;
    }
}


/* =========================
   PAYMENT BUTTON
   ─────────────────────────────────────────────────────────────────────
   Fake payment gateway flow:

     1. Validate all forms (passenger + card fields)
     2. Create booking → get bookingId
     3. POST /api/payments/create-intent  (sends cardNumber to backend)
        → backend returns { paymentIntentId, requires3ds }
     4a. requires3ds = false → go straight to step 5
     4b. requires3ds = true  → show fake 3DS modal
          Approve → continue to step 5
          Cancel  → show "Authentication cancelled" error, stop
     5. POST /api/payments/confirm
        → backend resolves scenario from paymentIntentId|cardDigits
        → returns { succeeded, errorCode }
     6. succeeded = true  → reserve seats → show success card
        succeeded = false → show localized decline error
========================= */
payButton.addEventListener("click", async () => {
    const t = window.translations || {};

    // ── Step 0: Validate ──────────────────────────────────────────────
    const passengersValidated = validatePassengerForms();
    if (!passengersValidated) return;
    if (!validatePaymentFields()) return;

    clearPaymentError();
    if (window.BookingSession) BookingSession.resetActivity();

    // ── Build per-passenger extras payload ────────────────────────────
    const passengerExtrasPayload = Array.isArray(booking.passengerExtras)
        ? booking.passengerExtras.map(pax => {
              let baggageIds = [];
              if (pax.baggage) {
                  if (Array.isArray(pax.baggage)) {
                      baggageIds = pax.baggage.map(o => o.id);
                  } else if (typeof pax.baggage === "object" && pax.baggage.id) {
                      // Single baggage item with quantity
                      const qty = Number(pax.baggage.quantity) || 1;
                      console.log(`[Extras Quantity] Passenger ${pax.passengerIndex}:`);
                      console.log(`[Extras Quantity]   - Baggage type: ${pax.baggage.title}`);
                      console.log(`[Extras Quantity]   - Baggage ID: ${pax.baggage.id}`);
                      console.log(`[Extras Quantity]   - Unit price: $${pax.baggage.price}`);
                      console.log(`[Extras Quantity]   - Selected quantity: ${qty}`);
                      console.log(`[Extras Quantity]   - Sending ID repeated ${qty} times: [${Array(qty).fill(pax.baggage.id).join(', ')}]`);
                      
                      // Repeat the ID based on quantity to preserve quantity through backend
                      // Backend creates one BookingExtra per ID with Quantity=1
                      baggageIds = Array(qty).fill(pax.baggage.id);
                  }
              }
              
              const payload = {
                  passengerIndex:     pax.passengerIndex,
                  baggageOptionIds:   baggageIds,
                  mealOptionId:       pax.meal?.id        ?? null,
                  assistanceOptionId: pax.assistance?.id  ?? null
              };
              
              console.log(`[Checkout Extras Payload] Passenger ${pax.passengerIndex}:`, JSON.stringify(payload, null, 2));
              return payload;
          })
        : [];

    booking.passengers_data        = passengersValidated;
    booking.passengerExtrasPayload = passengerExtrasPayload;
    localStorage.setItem("selectedBooking", JSON.stringify(booking));

    payButton.disabled    = true;
    payButton.textContent = t.check_out_processing || "Processing…";

    try {
        // ── Step 1: Create booking ────────────────────────────────────
        const bookingId = await createBooking();
        if (!bookingId) {
            showPaymentError(t.check_out_booking_error || "Could not create booking. Please try again.");
            return;
        }
        booking.bookingId = bookingId;
        localStorage.setItem("selectedBooking", JSON.stringify(booking));

        // ── Step 2: Create payment intent ─────────────────────────────
        const cardDigits  = (document.getElementById("cardNumber")?.value || "").replace(/\s/g, "");
        const token       = localStorage.getItem("access_token") || "";
        const intentRes   = await fetch(`${window.API_BASE_URL}/payments/create-intent`, {
            method: "POST",
            headers: { "Content-Type": "application/json", "Authorization": `Bearer ${token}` },
            body: JSON.stringify({ bookingId, currency: "usd", cardNumber: cardDigits })
        });

        if (!intentRes.ok) {
            const err = await intentRes.json().catch(() => ({}));
            showPaymentError(t.check_out_payment_error || "Payment setup failed. Please try again.", err);
            return;
        }

        const { paymentIntentId, requires3ds } = await intentRes.json();

        // ── Step 3: 3DS authentication if required ────────────────────
        if (requires3ds) {
            const authResult = await showFake3dsModal();
            if (!authResult) {
                // User cancelled authentication
                showPaymentError(
                    t.check_out_3ds_cancelled || "Authentication cancelled. Payment was not processed."
                );
                return;
            }
        }

        // ── Step 4: Confirm payment ───────────────────────────────────
        const confirmRes  = await fetch(`${window.API_BASE_URL}/payments/confirm`, {
            method: "POST",
            headers: { "Content-Type": "application/json", "Authorization": `Bearer ${token}` },
            body: JSON.stringify({ paymentIntentId, bookingId })
        });

        const confirmData = await confirmRes.json().catch(() => ({}));

        if (!confirmRes.ok || !confirmData.succeeded) {
            const msg = localizePaymentError(confirmData.errorCode || "");
            showPaymentError(msg, confirmData);
            return;
        }

        if (confirmData.bookingReference) {
            booking.reservationRef = confirmData.bookingReference;
            localStorage.setItem("selectedBooking", JSON.stringify(booking));
        }

        // ── Step 5: Reserve seats ─────────────────────────────────────
        const reservationSuccess = await reserveAllSeats(bookingId);
        if (!reservationSuccess) {
            showPaymentError(
                t.check_out_reservation_error
                    || "Seat reservation failed. Please contact support with your booking reference."
            );
            return;
        }

        // ── Step 6: Success ───────────────────────────────────────────
        if (window.BookingSession) BookingSession.stop();
        
        // Fetch confirmed booking from backend to display accurate prices
        await showSuccessCard(confirmData.bookingReference);

    } catch (err) {
        console.error("[Payment] Unexpected error:", err);
        showPaymentError(
            (window.translations || {}).check_out_payment_error
                || "An unexpected error occurred. Please try again.",
            err
        );
    }
});

/**
 * Show the fake 3DS OTP modal and wait for the user's action.
 *
 * The user must enter the code "123456" to succeed.
 * Any other value shows an error. Cancel resolves false immediately.
 *
 * @returns {Promise<boolean>} true = authenticated, false = cancelled/failed
 */
function showFake3dsModal() {
    return new Promise(resolve => {
        const overlay   = document.getElementById("fake3dsOverlay");
        if (!overlay) { resolve(true); return; }   // no modal in DOM — pass through

        const codeInput  = document.getElementById("fake3dsCode");
        const submitBtn  = document.getElementById("fake3dsSubmit");
        const cancelBtn  = document.getElementById("fake3dsCancel");
        const errEl      = document.getElementById("fake3dsError");

        // Reset state
        if (codeInput) codeInput.value = "";
        if (errEl)     { errEl.textContent = ""; errEl.style.display = "none"; }
        overlay.style.display = "flex";
        setTimeout(() => codeInput?.focus(), 50);

        function cleanup(result) {
            overlay.style.display = "none";
            if (codeInput) codeInput.value = "";
            if (errEl)     { errEl.textContent = ""; errEl.style.display = "none"; }
            submitBtn?.removeEventListener("click", onSubmit);
            cancelBtn?.removeEventListener("click", onCancel);
            codeInput?.removeEventListener("keydown", onKeydown);
            resolve(result);
        }

        function onSubmit() {
            const entered = (codeInput?.value || "").trim();
            if (entered === "123456") {
                cleanup(true);
            } else {
                const t = window.translations || {};
                if (errEl) {
                    errEl.textContent   = t.check_out_3ds_wrong_code || "Incorrect code. Please try again.";
                    errEl.style.display = "block";
                }
                if (codeInput) { codeInput.value = ""; codeInput.focus(); }
            }
        }

        function onCancel()  { cleanup(false); }

        function onKeydown(e) {
            if (e.key === "Enter") onSubmit();
            if (e.key === "Escape") onCancel();
        }

        submitBtn?.addEventListener("click",   onSubmit);
        cancelBtn?.addEventListener("click",   onCancel);
        codeInput?.addEventListener("keydown", onKeydown);
    });
}


/* =========================
   CURRENCY CHANGE
   Re-render prices when the user changes currency on this page.
   If the success overlay is visible, update its price elements in-place
   using the raw USD values stored in data-usd attributes.
========================= */
window.addEventListener("currencyChanged", () => {
    loadPrices();

    // Re-format success card prices if the overlay is currently visible
    const overlay = document.getElementById("bookingSuccessOverlay");
    if (!overlay) return;
    overlay.querySelectorAll("[data-success-price]").forEach(el => {
        const usd = parseFloat(el.dataset.usd);
        if (!isNaN(usd)) el.textContent = fmt(usd);
    });
});


/* =========================
   LANGUAGE CHANGE
   Re-render all dynamic text on language switch.
   If the success overlay is visible, rebuild it in the new language.
========================= */
window.updateBookingSummary = () => {
    loadFlight();
    loadPrices();
};

document.addEventListener("languageChanged", () => {
    loadFlight();
    loadPrices();
    buildPassengerForms();   // rebuilds forms with new translation strings

    // Re-apply locale-aware uppercase to the flight subheadings after the
    // language system has set their textContent via data-lang.
    // CSS text-transform:uppercase was removed from these elements because it
    // cannot produce locale-correct casing (e.g. AZ: i → İ, not I).
    document.querySelectorAll(".checkout-flight-subheading").forEach(el => {
        if (el.textContent) el.textContent = localeUpperCase(el.textContent);
    });

    // Rebuild success card if it is currently showing
    const existing = document.getElementById("bookingSuccessOverlay");
    if (existing) {
        existing.remove();
        // Pass booking reference if available
        const bookingRef = booking.reservationRef || null;
        showSuccessCard(bookingRef);
    }
});


/* =========================
   INIT
========================= */
async function initCheckout() {
    await loadPassenger();   // async — fetches profile from /api/auth/me
    loadFlight();
    loadPrices();
    await buildPassengerForms();  // async — loads document_rules.json

    // Delegated listener on the section covers all dynamically built fields.
    const formsSection = document.getElementById("passengerFormsSection");
    if (formsSection) {
        // ── Fix 1: Persist form state on every change ─────────────────
        // savePassengerFormData writes to booking.passengers_data in localStorage
        // so state survives back/forward navigation without touching any other
        // booking fields (session, seats, extras, pricing are untouched).
        formsSection.addEventListener("input",  savePassengerFormData);
        formsSection.addEventListener("change", savePassengerFormData);

        // ── Reset inactivity timer on any passenger form interaction ──
        if (window.BookingSession) {
            formsSection.addEventListener("input",  () => BookingSession.resetActivity());
            formsSection.addEventListener("change", () => BookingSession.resetActivity());
        }
    }
}

initCheckout();


/* =========================
   BFCACHE RESTORATION
   ─────────────────────────────────────────────────────────────────────
   When the user navigates back via browser Back button, Chrome may
   restore this page from Back-Forward Cache (BFCache). The booking
   object loaded at script initialization time becomes stale — it
   doesn't reflect changes made on the extras page.

   The pageshow event fires every time the page becomes visible,
   including BFCache restoration. event.persisted === true indicates
   the page was restored from cache.

   On BFCache restore:
   1. Reload booking from localStorage (may have been updated by extras)
   2. Reload translations (language may have changed)
   3. Rebuild passenger forms with fresh data
========================= */
window.addEventListener("pageshow", async (event) => {
    if (event.persisted) {
        // Page restored from BFCache — refresh booking data
        console.log("[Checkout] Page restored from BFCache, reloading booking data");
        
        // Reload booking from localStorage
        const freshBooking = JSON.parse(localStorage.getItem("selectedBooking"));
        if (freshBooking && freshBooking.flightId) {
            // Update the booking object with fresh data
            Object.keys(freshBooking).forEach(key => {
                booking[key] = freshBooking[key];
            });
            
            // Reload translations in case language changed
            if (window.loadTranslations) {
                await window.loadTranslations();
            }
            
            // Rebuild flight info display
            loadFlight();
            
            // Rebuild prices display
            loadPrices();
            
            // Rebuild passenger forms with restored data
            await buildPassengerForms();
        }
    }
});
