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

const baggage       = document.getElementById("baggage");
const meal          = document.getElementById("meal");
const assistance    = document.getElementById("assistance");

const ticketPrice   = document.getElementById("ticketPrice");
const extrasPrice   = document.getElementById("extrasPrice");
const grandTotal    = document.getElementById("grandTotal");

const payButton     = document.getElementById("payButton");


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


/* =========================
   CURRENCY FORMAT HELPER
   Always converts from USD base.
========================= */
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

    if (airline) {
        airline.textContent = booking.airline || "Eiphorus Airlines";
    }

    if (flightNumber) {
        flightNumber.textContent = booking.flightNumber || "—";
    }

    if (route) {
        const from = booking.departureAirport || "—";
        const to   = booking.arrivalAirport   || "—";
        route.textContent = `${from} → ${to}`;
    }

    if (aircraft) {
        aircraft.textContent = booking.aircraftName || "—";
    }

    if (cabinClass) {
        // Map backend cabin class value through localization.
        // Keys defined in check_out.json and flight_booking.json.
        const cabinMap = {
            "Economy":         t?.check_out_economy         || t?.flight_booking_economy         || "Economy",
            "Premium Economy": t?.check_out_premium_economy || t?.flight_booking_premium_economy || "Premium Economy",
            "Business":        t?.check_out_business        || t?.flight_booking_business        || "Business",
            "First":           t?.check_out_first           || t?.flight_booking_first_class     || "First Class"
        };
        cabinClass.textContent = cabinMap[booking.cabinClass] || booking.cabinClass || "—";
    }

    if (seat) {
        const seats = booking.selectedSeats;
        seat.textContent = (seats && seats.length > 0)
            ? seats.join(", ")
            : (t?.check_out_not_selected || "—");
    }
}


/* =========================
   EXTRAS
   booking.extras contains the full ExtraOption objects saved by extras.js.
   The .title field is the display name (may be EN from backend seed).
========================= */
function loadExtras() {
    const t      = window.translations;
    const extras = booking.extras || {};
    const none   = t?.check_out_none || "—";

    // resolveExtraTitle() looks up the translation key via EXTRA_KEY_MAP
    // using the option's backend Id, then falls back to option.title.
    if (baggage)    baggage.textContent    = resolveExtraTitle(extras.baggage)    || none;
    if (meal)       meal.textContent        = resolveExtraTitle(extras.meal)       || none;
    if (assistance) assistance.textContent  = resolveExtraTitle(extras.assistance) || none;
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

/** Format a date string for the active locale. */
function formatDateDisplay(rawDate) {
    if (!rawDate) return "—";
    try {
        const lang = localStorage.getItem("lang") || "en";
        const locale = lang === "az" ? "az-Latn-AZ"
                     : lang === "ru" ? "ru-RU"
                     : "en-GB";
        const options = { day: "2-digit", month: "2-digit", year: "numeric" };
        return new Date(rawDate).toLocaleDateString(locale, options);
    } catch { return rawDate; }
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

    const row = (lbl, val) => val
        ? `<div class="success-row">
               <span>${lbl}</span>
               <strong>${val}</strong>
           </div>`
        : "";

    return `
        <div class="success-section-title">${label}</div>
        ${row(t?.check_out_success_flight_label  || "Flight",          f.flightNumber)}
        ${row(t?.check_out_success_route_label   || "Route",           f.route)}
        ${row(t?.check_out_success_date_label    || "Date",            formatDateDisplay(f.flightDate))}
        ${row(t?.check_out_success_departure_time_label || "Departure",f.departureTime)}
        ${row(t?.check_out_success_arrival_time_label   || "Arrival",  f.arrivalTime)}
        ${row(t?.check_out_success_duration_label       || "Duration", duration)}
        ${row(t?.check_out_success_aircraft_label       || "Aircraft", f.aircraft)}
        ${row(t?.check_out_success_stops_label          || "Stops",    stops)}
        ${row(t?.check_out_success_cabin_label          || "Cabin",    cabin)}
    `.trim();
}

function showSuccessCard() {
    const t = window.translations;

    // Reservation reference - generate if not exists
    const ref = booking.reservationRef
        || `EA${Math.random().toString(36).slice(2, 8).toUpperCase()}`;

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
            "Premium Economy": t?.check_out_premium_economy || "Premium Economy",
            "Business":        t?.check_out_business        || "Business",
            "First":           t?.check_out_first           || "First Class"
        };
        return cabinMap[cabinClass] || cabinClass || "—";
    };
    
    // ── Outbound flight data (all dynamic) ────────────────────────────
    const outbound = {
        flightNumber:    booking.flightNumber    || "—",
        route:           `${booking.departureAirport || "—"} → ${booking.arrivalAirport || "—"}`,
        flightDate:      booking.flightDate      || "",
        departureTime:   booking.departureTime   || "—",
        arrivalTime:     booking.arrivalTime     || "—",
        durationMinutes: booking.durationMinutes || 0,
        aircraft:        booking.aircraftName    || "—",
        stops:           booking.stops           ?? 0,
        cabinClass:      booking.cabinClass      || ""
    };

    // ── Return flight data (round-trip only) ──────────────────────────
    const isRoundTrip = booking.tripType === "round-trip"
                      && booking.returnFlight;
    const ret = isRoundTrip ? {
        flightNumber:    booking.returnFlight.flightNumber    || "—",
        route:           `${booking.returnFlight.departureAirport || "—"} → ${booking.returnFlight.arrivalAirport || "—"}`,
        flightDate:      booking.returnFlight.flightDate      || "",
        departureTime:   booking.returnFlight.departureTime   || "—",
        arrivalTime:     booking.returnFlight.arrivalTime     || "—",
        durationMinutes: booking.returnFlight.durationMinutes || 0,
        aircraft:        booking.returnFlight.aircraftName    || "—",
        stops:           booking.returnFlight.stops           ?? 0,
        cabinClass:      booking.returnFlight.cabinClass      || booking.cabinClass
    } : null;

    // ── Seats (dynamic from booking) ──────────────────────────────────
    const seats = (booking.selectedSeats?.length > 0)
        ? booking.selectedSeats.join(", ")
        : (t?.check_out_not_selected || "—");

    // ── Extras (dynamic with localization) ────────────────────────────
    const extrasLines = [];
    const ex = booking.extras || {};
    if (ex.baggage)    extrasLines.push(resolveExtraTitle(ex.baggage)    || ex.baggage.title);
    if (ex.meal)       extrasLines.push(resolveExtraTitle(ex.meal)       || ex.meal.title);
    if (ex.assistance) extrasLines.push(resolveExtraTitle(ex.assistance) || ex.assistance.title);
    
    const extrasHTML = extrasLines.length > 0
        ? `<div class="success-extras-list">
            ${extrasLines.map(extra => `<div class="success-extras-item">${extra}</div>`).join("")}
           </div>`
        : `<strong>${t?.check_out_none || "—"}</strong>`;

    // ── Prices (dynamic from booking.payment) ─────────────────────────
    const flightUsd  = booking.payment?.flightUsd  || 0;
    const seatUsd    = booking.payment?.seatUsd || Number(booking.seatExtraTotal) || 0;
    const extrasUsd  = booking.payment?.extrasUsd  || 0;
    const totalUsd   = booking.payment?.totalUsd   || 0;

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

                <!-- Passenger information (dynamic) -->
                <div class="success-row">
                    <span>${t?.check_out_passenger_label || "Passenger"}</span>
                    <strong>${passengerFullName}</strong>
                </div>
                <div class="success-row">
                    <span>${t?.check_out_success_passengers_label || "Passenger Count"}</span>
                    <strong>${booking.passengers || "1"}</strong>
                </div>

                <div class="success-divider"></div>

                <!-- Outbound flight (all dynamic) -->
                ${buildFlightSection(
                    t,
                    t?.check_out_success_outbound_label || "Outbound Flight",
                    outbound,
                    getCabinLabel
                )}

                <!-- Return flight — only for round-trip -->
                ${ret ? `
                    <div class="success-divider"></div>
                    ${buildFlightSection(
                        t,
                        t?.check_out_success_return_label || "Return Flight",
                        ret,
                        getCabinLabel
                    )}
                ` : ""}

                <div class="success-divider"></div>

                <!-- Seat (dynamic) -->
                <div class="success-row">
                    <span>${t?.check_out_success_seat_label || "Seat(s)"}</span>
                    <strong>${seats}</strong>
                </div>

                <!-- Extras with list styling (dynamic) -->
                <div class="success-row" style="flex-direction: column; align-items: flex-start;">
                    <span style="margin-bottom: 8px;">${t?.check_out_success_extras_label || "Extras"}</span>
                    ${extrasHTML}
                </div>

                <div class="success-divider"></div>

                <!-- Payment breakdown (dynamic with currency conversion) -->
                <div class="success-price-breakdown">
                    <div class="success-row">
                        <span>${t?.check_out_success_flight_price_label || "Flight Price"}</span>
                        <strong>${fmt(flightUsd)}</strong>
                    </div>
                    ${seatUsd > 0 ? `
                        <div class="success-row">
                            <span>${t?.check_out_success_seat_price_label || "Seat Price"}</span>
                            <strong>${fmt(seatUsd)}</strong>
                        </div>
                    ` : ""}
                    ${extrasUsd > 0 ? `
                        <div class="success-row">
                            <span>${t?.check_out_success_extras_price_label || "Extras Price"}</span>
                            <strong>${fmt(extrasUsd)}</strong>
                        </div>
                    ` : ""}
                    <div class="success-price-divider"></div>
                    <div class="success-row total-row">
                        <span>${t?.check_out_success_total_label || "Total Paid"}</span>
                        <strong>${fmt(totalUsd)}</strong>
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
        window.location.href = "../../pages/services/check_in.html";
    });
    document.getElementById("successViewBookings")?.addEventListener("click", () => {
        window.location.href = "../../pages/services/my_bookings.html";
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
   PAYMENT BUTTON
========================= */
payButton.addEventListener("click", () => {
    showSuccessCard();
});


/* =========================
   CURRENCY CHANGE
   Re-render prices when the user changes currency on this page.
========================= */
window.addEventListener("currencyChanged", () => {
    loadPrices();
});


/* =========================
   LANGUAGE CHANGE
   Re-render all dynamic text on language switch.
   If the success overlay is visible, rebuild it in the new language.
========================= */
window.updateBookingSummary = () => {
    loadFlight();
    loadExtras();
    loadPrices();
};

document.addEventListener("languageChanged", () => {
    loadFlight();
    loadExtras();
    loadPrices();
    // Rebuild success card if it is currently showing
    const existing = document.getElementById("bookingSuccessOverlay");
    if (existing) {
        existing.remove();
        showSuccessCard();
    }
});


/* =========================
   INIT
========================= */
async function initCheckout() {
    await loadPassenger();   // async — fetches profile from /api/auth/me
    loadFlight();
    loadExtras();
    loadPrices();
}

initCheckout();
