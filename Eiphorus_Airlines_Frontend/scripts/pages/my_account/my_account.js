/* =========================
   MY ACCOUNT PAGE
   ─────────────────────────────────────────────────────────────────────
   User dashboard for managing account settings and reservations.
   
   Features:
   - Rezervasiyalarım (My Bookings) - Opens reservations modal
   - Profil məlumatları (Profile Information) - Coming soon modal
   - Şifrə və təhlükəsizlik (Password & Security) - Coming soon modal
   - Hesabımı sil (Delete Account) - Coming soon modal
========================= */

/* =========================
   AUTHENTICATION CHECK
========================= */
// Redirect to login if not authenticated
function checkAuthentication() {
    // Use the same authentication check as header.js
    if (window.Auth) {
        const isValid = window.Auth.isLoggedIn() && !window.Auth.isTokenExpired();
        if (!isValid) {
            window.location.href = "../auth/login.html";
            return false;
        }
        return true;
    }
    
    // Fallback: inline check using correct localStorage keys
    const token = localStorage.getItem("access_token");
    const user = localStorage.getItem("current_user");
    
    if (!token || !user) {
        // Not authenticated - redirect to login
        window.location.href = "../auth/login.html";
        return false;
    }
    
    // Check token expiration
    const exp = localStorage.getItem("token_expires");
    if (exp && new Date(exp) <= new Date()) {
        // Token expired - redirect to login
        window.location.href = "../auth/login.html";
        return false;
    }
    
    return true;
}

/* =========================
   MODAL SYSTEM
========================= */

const modalOverlay = document.getElementById("modalOverlay");
const reservationsModal = document.getElementById("reservationsModal");
const profileModal = document.getElementById("profileModal");
const securityModal = document.getElementById("securityModal");
const deleteModal = document.getElementById("deleteModal");

/**
 * Open a specific modal
 * @param {HTMLElement} modal - The modal element to open
 */
function openModal(modal) {
    if (!modal || !modalOverlay) return;
    
    // Show overlay
    modalOverlay.classList.add("active");
    
    // Show specific modal
    modal.classList.add("active");
    
    // Prevent body scroll
    document.body.style.overflow = "hidden";
}

/**
 * Close all modals.
 * Does NOT close if the confirm dialog is currently open —
 * that dialog has its own resolve flow and must not be interrupted.
 */
function closeModal() {
    // If the confirm overlay is open, let it resolve first — don't close reservations
    const confirmOv = document.getElementById("confirmOverlay");
    if (confirmOv && confirmOv.style.display === "flex") return;

    // Hide overlay
    modalOverlay?.classList.remove("active");
    
    // Hide all modals
    document.querySelectorAll(".modal-card").forEach(modal => {
        modal.classList.remove("active");
    });
    
    // Restore body scroll
    document.body.style.overflow = "";
}

/* =========================
   CONFIRM DIALOG
   ─────────────────────────────────────────────────────────────────────
   Replaces browser confirm() and alert() with a styled in-page dialog.
   Returns a Promise<boolean> — resolves true on Yes, false on No.
   showNotice() shows a non-blocking message that auto-dismisses.
========================= */

/**
 * Show a custom confirmation dialog.
 * @param {string} message  — Question text (already localised)
 * @param {string} [yesLabel] — Confirm button label (default from translations)
 * @param {string} [noLabel]  — Cancel button label
 * @returns {Promise<boolean>}
 */
function showConfirm(message, yesLabel, noLabel) {
    return new Promise(resolve => {
        const t        = window.translations || {};
        const overlay  = document.getElementById("confirmOverlay");
        const msgEl    = document.getElementById("confirmMessage");
        const yesBtn   = document.getElementById("confirmYes");
        const noBtn    = document.getElementById("confirmNo");
        if (!overlay || !msgEl || !yesBtn || !noBtn) {
            // Elements not in DOM — resolve false (no action taken)
            resolve(false);
            return;
        }

        msgEl.textContent  = message;
        yesBtn.textContent = yesLabel || t.my_account_confirm_yes || "Yes";
        noBtn.textContent  = noLabel  || t.my_account_confirm_no  || "No";

        // Show the full-screen confirm overlay above everything
        overlay.style.display = "flex";
        document.body.style.overflow = "hidden";

        function finish(result) {
            overlay.style.display = "none";
            document.body.style.overflow = "";
            yesBtn.removeEventListener("click",   onYes);
            noBtn.removeEventListener("click",    onNo);
            document.removeEventListener("keydown", onKey);
            resolve(result);
        }
        function onYes() { finish(true);  }
        function onNo()  { finish(false); }
        function onKey(e) {
            if (e.key === "Enter")  { finish(true);  }
            if (e.key === "Escape") { finish(false); }
        }

        yesBtn.addEventListener("click",   onYes);
        noBtn.addEventListener("click",    onNo);
        document.addEventListener("keydown", onKey);
    });
}

/**
 * Show a brief non-blocking notice banner inside the reservations modal.
 * Auto-dismisses after 3 seconds.
 * @param {string} message
 * @param {"error"|"success"} [type]
 */
function showNotice(message, type = "error") {
    const existing = document.getElementById("reservationNotice");
    if (existing) existing.remove();

    const banner       = document.createElement("div");
    banner.id          = "reservationNotice";
    banner.className   = `reservation-notice reservation-notice--${type}`;
    banner.textContent = message;

    // Insert at the top of the modal body
    const body = document.querySelector("#reservationsModal .modal-body");
    if (body) body.prepend(banner);

    setTimeout(() => banner.remove(), 3500);
}

/**
 * Show a page-level notification that slides down from the top.
 * Displays for 3 seconds with white text on green background, then slides back up.
 * Used for success messages like password updates.
 * @param {string} message - Localized message text
 */
function showPageNotification(message) {
    const notification = document.getElementById("pageNotification");
    if (!notification) return;

    // Set message and show element
    notification.textContent = message;
    notification.style.display = "block";

    // Force reflow to ensure initial state is applied
    notification.offsetHeight;

    // Slide down
    notification.classList.add("show");

    // After 3 seconds, slide back up and remove
    setTimeout(() => {
        notification.classList.remove("show");
        notification.classList.add("hide");

        // After animation completes, hide element completely
        setTimeout(() => {
            notification.style.display = "none";
            notification.classList.remove("hide");
            notification.textContent = "";
        }, 400); // Match transition duration in CSS
    }, 3000);
}



// Card action button handlers
const openBookingsBtn = document.getElementById("openBookingsBtn");
const openProfileBtn  = document.getElementById("openProfileBtn");
const openSecurityBtn = document.getElementById("openSecurityBtn");
const openDeleteBtn   = document.getElementById("openDeleteBtn");

// Rezervasiyalarım
if (openBookingsBtn) {
    openBookingsBtn.addEventListener("click", () => {
        openModal(reservationsModal);
        loadReservations();
    });
}

// Profil məlumatları — load profile data when opened
if (openProfileBtn) {
    openProfileBtn.addEventListener("click", () => {
        openModal(profileModal);
        loadProfileData();
    });
}

// Şifrə və təhlükəsizlik
if (openSecurityBtn) {
    openSecurityBtn.addEventListener("click", () => {
        openModal(securityModal);
    });
}

// Hesabımı sil
if (openDeleteBtn) {
    openDeleteBtn.addEventListener("click", () => {
        openModal(deleteModal);
    });
}

/* =========================
   CLOSE BUTTON HANDLERS
========================= */

const closeReservations = document.getElementById("closeReservations");
const closeProfile = document.getElementById("closeProfile");
const closeSecurity = document.getElementById("closeSecurity");
const closeDelete = document.getElementById("closeDelete");

if (closeReservations) closeReservations.addEventListener("click", closeModal);
if (closeProfile) closeProfile.addEventListener("click", closeModal);
if (closeSecurity) closeSecurity.addEventListener("click", closeModal);
if (closeDelete) closeDelete.addEventListener("click", closeModal);

// Close modal when clicking overlay background
if (modalOverlay) {
    modalOverlay.addEventListener("click", (e) => {
        // Don't close if confirm overlay is open
        const confirmOv = document.getElementById("confirmOverlay");
        if (confirmOv && confirmOv.style.display === "flex") return;
        if (e.target === modalOverlay) {
            closeModal();
        }
    });
}

// Close modal on ESC key
document.addEventListener("keydown", (e) => {
    if (e.key === "Escape") {
        closeModal();
    }
});

/* =========================
   LOAD RESERVATIONS
========================= */

/** Reformat all [data-booking-price] spans when currency changes. */
window.addEventListener("currencyChanged", () => {
    document.querySelectorAll("[data-booking-price]").forEach(el => {
        const usd = parseFloat(el.dataset.usd);
        const bookingData = el.dataset.booking ? JSON.parse(el.dataset.booking) : null;
        
        if (!isNaN(usd)) {
            if (bookingData && window.CurrencyService && typeof CurrencyService.formatWithSnapshot === "function") {
                // Use immutable snapshot for historical bookings
                el.textContent = CurrencyService.formatWithSnapshot(usd, bookingData);
            } else if (window.CurrencyService) {
                // Fallback to current rates
                el.textContent = CurrencyService.format(usd);
            } else {
                el.textContent = `$${usd.toFixed(2)}`;
            }
        }
    });
});

// Re-render reservation cards on language change so labels and
// localized values (cabin class, extras titles) update immediately.
document.addEventListener("languageChanged", () => {
    const modal = document.getElementById("reservationsModal");
    if (modal?.classList.contains("active")) {
        loadReservations();
    }
});

// ── Tab state — persisted across re-renders (language switch keeps same tab) ──
let _activeTab = "waiting";

// ── Cached bookings — reused by tab switching and action bar without re-fetch ─
let _cachedGroups = null;

/**
 * Fetch bookings from GET /api/bookings/my and render the full-detail tab UI.
 * Single source of truth: backend API only — no localStorage, no mock data.
 *
 * Card actions per tab (spec):
 *   waiting   → [Online Check-in] [Cancel]
 *   checkedin → (no actions — cancellation blocked after check-in per backend rules)
 *   cancelled → [Delete]
 *
 * Bulk bar (between tabs and cards, per tab):
 *   waiting   → [Cancel All Reservations]
 *   checkedin → (hidden — cancellation not allowed)
 *   cancelled → [Delete All Reservations]
 */
async function loadReservations() {
    const list       = document.getElementById("reservationsList");
    const emptyState = document.querySelector(".reservations-empty");
    const tabBar     = document.getElementById("reservationTabBar");
    const actionBar  = document.getElementById("tabActionBar");
    if (!list) return;

    list.innerHTML = `<div class="reservations-loading">⏳</div>`;
    if (emptyState) emptyState.style.display = "none";
    if (tabBar)     tabBar.style.display     = "none";
    if (actionBar)  actionBar.style.display  = "none";

    let bookings = [];
    try {
        if (!window.BookingsAPI) throw new Error("BookingsAPI not loaded");
        const raw = await BookingsAPI.getMyBookings();
        bookings = Array.isArray(raw) ? raw : [];
    } catch (e) {
        console.error("[MyAccount] Failed to load bookings:", e);
        bookings = [];
    }

    list.innerHTML = "";

    if (bookings.length === 0) {
        if (emptyState) emptyState.style.display = "";
        if (tabBar)     tabBar.style.display     = "none";
        if (actionBar)  actionBar.style.display  = "none";
        _cachedGroups = null;
        return;
    }

    if (emptyState) emptyState.style.display = "none";
    if (tabBar)     tabBar.style.display     = "";

    const t = window.translations || {};

    // ── Currency formatter using booking's immutable snapshot ─────────
    // For historical bookings, always use the exchange rate that existed
    // when the booking was created, never the current exchange rate.
    const fmt = (usdAmount, booking) => {
        if (window.CurrencyService && typeof CurrencyService.formatWithSnapshot === "function") {
            return CurrencyService.formatWithSnapshot(usdAmount, booking);
        }
        // Fallback if CurrencyService not available
        return `$${Number(usdAmount).toFixed(2)}`;
    };

    // ── Cabin localisation ────────────────────────────────────────────
    // Uses check_out.json keys which are already loaded into window.translations
    const CABIN = {
        "Economy":         t.check_out_economy         || "Economy",
        "PremiumEconomy":  t.check_out_premium_economy || "Premium Economy",
        "Premium Economy": t.check_out_premium_economy || "Premium Economy",
        "Business":        t.check_out_business        || "Business",
        "First":           t.check_out_first           || "First Class",
    };
    const localizeCabin = (raw) => CABIN[raw] || raw || "—";

    // ── Extra-title key map (mirrors check_out.js exactly) ───────────
    const EXTRA_KEY_MAP = {
        1: "extras_bag_0_title",   2: "extras_bag_20_title",
        3: "extras_bag_32_title",  4: "extras_meal_standard_title",
        5: "extras_meal_vegetarian_title", 6: "extras_meal_premium_title",
        7: "extras_assist_none_title",     8: "extras_assist_wheelchair_title",
        9: "extras_assist_medical_title"
    };
    const resolveExtraTitle = (opt) => {
        if (!opt) return null;
        const k = EXTRA_KEY_MAP[opt.id];
        return (k && t[k]) || opt.title || null;
    };

    // ── Date formatter — always ISO YYYY-MM-DD ───────────────────────
    const fmtDate = (raw) => {
        if (!raw) return "—";
        // The backend sends dates as "yyyy-MM-dd" strings.
        // Return as-is if already in that format; otherwise extract the date part.
        try {
            const s = String(raw).trim();
            // Already ISO date-only
            if (/^\d{4}-\d{2}-\d{2}$/.test(s)) return s;
            // ISO datetime — take the date part
            return s.slice(0, 10);
        } catch { return String(raw); }
    };

    // ── Detail-row template ───────────────────────────────────────────
    const row = (label, value) => value
        ? `<div class="bk-row">
               <span class="bk-label">${label}</span>
               <strong class="bk-value">${value}</strong>
           </div>` : "";

    // ── Group bookings by backend status ──────────────────────────────
    const groups = { waiting: [], checkedin: [], cancelled: [] };
    bookings.forEach(b => {
        const s = (b.status || "").toLowerCase().replace(/[-_\s]/g, "");
        if      (s === "checkedin") groups.checkedin.push(b);
        else if (s === "cancelled") groups.cancelled.push(b);
        else                        groups.waiting.push(b);
    });
    _cachedGroups = groups;

    // ─────────────────────────────────────────────────────────────────
    // fmtUtc — formats "HH:mm (UTC+N • City Time)" from a TimeZoneId.
    // Mirrors the same helper in check_out.js exactly.
    // tzId is an IANA timezone string e.g. "Asia/Baku".
    // The city-time label is read from window.translations["tz_Asia/Baku"]
    // which is already present in check_out.json for all three languages.
    // ─────────────────────────────────────────────────────────────────
    function fmtUtc(tzId) {
        if (!tzId) return "";
        try {
            // Compute the current UTC offset for this timezone using Intl API
            const now = new Date();
            const tzDate = new Date(now.toLocaleString("en-US", { timeZone: tzId }));
            const utcDate = new Date(now.toLocaleString("en-US", { timeZone: "UTC" }));
            const offsetMs = tzDate - utcDate;
            const offsetH  = Math.floor(Math.abs(offsetMs) / 3600000);
            const offsetM  = Math.round((Math.abs(offsetMs) % 3600000) / 60000);
            const sign     = offsetMs >= 0 ? "+" : "-";
            const utcStr   = offsetM > 0
                ? `UTC${sign}${offsetH}:${String(offsetM).padStart(2, "0")}`
                : `UTC${sign}${offsetH}`;
            const cityLabel = t[`tz_${tzId}`] || null;
            return cityLabel ? ` (${utcStr} \u2022 ${cityLabel})` : ` (${utcStr})`;
        } catch { return ""; }
    }

    // ─────────────────────────────────────────────────────────────────
    // localCity — pick the right language variant of a city name.
    // BookingResponse now sends fromAz/fromEn/fromRu etc.
    // ─────────────────────────────────────────────────────────────────
    const lang = localStorage.getItem("lang") || "en";
    function pickCity(az, en, ru) {
        if (lang === "az") return az || en || "—";
        if (lang === "ru") return ru || en || "—";
        return en || "—";
    }

    // ─────────────────────────────────────────────────────────────────
    // buildFlightBlock — full flight section using all schedule fields.
    // Uses existing check_out.json keys for labels (already in translations).
    // ─────────────────────────────────────────────────────────────────
    function fmtDuration(mins) {
        if (!mins) return "—";
        const h = Math.floor(mins / 60);
        const m = mins % 60;
        const hU = t.check_out_duration_hours   || "h";
        const mU = t.check_out_duration_minutes || "m";
        return m > 0 ? `${h}${hU} ${m}${mU}` : `${h}${hU}`;
    }
    function fmtStops(n) {
        if (n === 0) return t.check_out_direct_flight || "Direct";
        const lbl = n === 1
            ? (t.check_out_stops_singular || "stop")
            : (t.check_out_stops_plural   || "stops");
        return `${n} ${lbl}`;
    }

    function buildFlightBlock(heading, f, cabin) {
        // Times with timezone suffix
        const depTimeStr = f.departureTime
            ? f.departureTime + fmtUtc(f.departureTimeZoneId)
            : null;
        const arrTimeStr = f.arrivalTime
            ? f.arrivalTime + fmtUtc(f.arrivalTimeZoneId)
            : null;

        // Route: use localized city names; fall back to IATA codes
        const fromCity = f.fromCity || f.from || "—";
        const toCity   = f.toCity   || f.to   || "—";

        return `
        <div class="bk-flight-section">
            <div class="bk-flight-heading">${heading}</div>
            ${row(t.check_out_success_flight_label    || "Flight",          f.flightNumber  || "—")}
            ${row(t.check_out_success_route_label     || "Route",           `${fromCity} → ${toCity}`)}
            ${row(t.check_out_success_date_label      || "Date",            fmtDate(f.departureDate))}
            ${depTimeStr ? row(t.check_out_success_departure_time_label || "Departure Time", depTimeStr) : ""}
            ${arrTimeStr ? row(t.check_out_success_arrival_time_label   || "Arrival Time",   arrTimeStr) : ""}
            ${f.arrivalDate ? row(t.check_out_success_arrival_date_label || "Arrival Date",  fmtDate(f.arrivalDate)) : ""}
            ${f.durationMinutes ? row(t.check_out_success_duration_label || "Duration",      fmtDuration(f.durationMinutes)) : ""}
            ${row(t.check_out_success_aircraft_label  || "Aircraft",        f.aircraft || "—")}
            ${f.stops !== undefined && f.stops !== null
                ? row(t.check_out_success_stops_label || "Stops",           fmtStops(f.stops)) : ""}
            ${row(t.check_out_success_cabin_label     || "Cabin Class",     cabin)}
        </div>`;
    }

    // ─────────────────────────────────────────────────────────────────
    // buildCard — single card component reused across all three tabs.
    //
    // tab "waiting"   → [Online Check-in] [Cancel]
    // tab "checkedin" → [Cancel]
    // tab "cancelled" → [Delete]
    //
    // All values come exclusively from the BookingResponse b.
    // ─────────────────────────────────────────────────────────────────
    function buildCard(b, tab) {
        const cabin     = localizeCabin(b.cabinClass);
        const isRound   = (b.tripType || "").toLowerCase().replace(/[-_\s]/g, "") === "roundtrip";
        const ticketUsd = Number(b.ticketPrice    || 0);
        const seatUsd   = Number(b.seatExtraTotal || 0);
        const extrasUsd = Number(b.extrasTotal    || 0);
        const totalUsd  = Number(b.grandTotal     || 0);
        const paxCount  = b.passengerCount || 1;

        // ── Seat codes from backend comma-separated string ────────────
        const seatCodes = (b.selectedSeat || "")
            .split(",").map(s => s.trim()).filter(Boolean);

        // ── Per-passenger cards ───────────────────────────────────────
        const paxHTML = Array.from({ length: paxCount }, (_, i) => {
            const pax  = (b.passengerExtras || []).find(p => p.passengerIndex === i) || {};
            const seat = seatCodes[i] || (t.my_account_booking_not_selected || "—");

            const bagHTML = (Array.isArray(pax.baggage) ? pax.baggage
                           : pax.baggage ? [pax.baggage] : [])
                .map(bag => {
                    const title = resolveExtraTitle(bag) || bag?.title;
                    if (!title) return "";
                    const qty  = Number(bag.quantity || 1);
                    const qStr = qty > 1 ? ` ×${qty}` : "";
                    return `<div class="bk-pax-extra-item">
                        <span class="bk-extra-type">${t.check_out_baggage_label || "Baggage"}:</span>
                        <span>${title}${qStr}</span>
                    </div>`;
                }).join("");

            const mealTitle = resolveExtraTitle(pax.meal) || pax.meal?.title;
            const mealHTML  = mealTitle ? `<div class="bk-pax-extra-item">
                <span class="bk-extra-type">${t.check_out_meal_label || "Meal"}:</span>
                <span>${mealTitle}</span></div>` : "";

            const asstTitle = resolveExtraTitle(pax.assistance) || pax.assistance?.title;
            const asstHTML  = asstTitle ? `<div class="bk-pax-extra-item">
                <span class="bk-extra-type">${t.check_out_assistance_label || "Assistance"}:</span>
                <span>${asstTitle}</span></div>` : "";

            const extrasBlock = [bagHTML, mealHTML, asstHTML].filter(Boolean).join("");
            // Passenger label: "Passenger N – Full Name"
            // PassengerName is now populated on every PassengerExtrasResponse entry
            // from SeatReservation.PassengerName (stored at checkout seat-reservation time).
            // Fall back to PassengerFullName for passenger 0 (ticket holder) when the
            // per-passenger name is not available, and to generic "Passenger N" otherwise.
            const perPaxName = pax.passengerName || null;
            const fallbackName = (i === 0 && b.passengerFullName) ? b.passengerFullName : null;
            const resolvedName = perPaxName || fallbackName;
            const nameLabel = resolvedName
                ? `${t.check_out_pax_number || "Passenger"} ${i + 1} – ${resolvedName}`
                : `${t.check_out_pax_number || "Passenger"} ${i + 1}`;

            return `
            <div class="bk-pax-card">
                <div class="bk-pax-header">
                    <span class="bk-pax-label">${nameLabel}</span>
                </div>
                <div class="bk-pax-detail">
                    <span class="bk-label">${t.check_out_seat_label || "Seat"}:</span>
                    <span class="bk-value">${seat}${cabin ? ` (${cabin})` : ""}</span>
                </div>
                ${extrasBlock ? `<div class="bk-pax-extras">${extrasBlock}</div>` : ""}
            </div>`;
        }).join("");

        // ── Flight section(s) ─────────────────────────────────────────
        const outLabel = isRound
            ? (t.check_out_success_outbound_label || t.my_account_detail_outbound || "Departure Flight")
            : (t.my_account_detail_flight_info || "Flight Information");
        const outBlock = buildFlightBlock(outLabel, {
            flightNumber:         b.flightNumber,
            from:                 b.from,
            to:                   b.to,
            fromCity:             pickCity(b.fromAz, b.fromEn, b.fromRu),
            toCity:               pickCity(b.toAz,   b.toEn,   b.toRu),
            departureDate:        b.departureDate,
            departureTime:        b.departureTime,
            departureTimeZoneId:  b.departureTimeZoneId,
            arrivalTime:          b.arrivalTime,
            arrivalTimeZoneId:    b.arrivalTimeZoneId,
            arrivalDate:          b.arrivalDate,
            durationMinutes:      b.durationMinutes,
            aircraft:             b.aircraft,
            stops:                b.stops,
        }, cabin);
        const retBlock = isRound
            ? `<div class="bk-roundtrip-divider"><span class="bk-rt-arrow">↔</span></div>
               ${buildFlightBlock(
                   t.check_out_success_return_label || t.my_account_detail_return || "Return Flight",
                   { flightNumber:         b.flightNumber,
                     from:                 b.returnFrom  || b.to,
                     to:                   b.returnTo    || b.from,
                     fromCity:             pickCity(b.returnFromAz, b.returnFromEn, b.returnFromRu),
                     toCity:               pickCity(b.returnToAz,   b.returnToEn,   b.returnToRu),
                     departureDate:        b.returnDate,
                     departureTime:        b.returnDepartureTime,
                     departureTimeZoneId:  b.returnDepartureTimeZoneId,
                     arrivalTime:          b.returnArrivalTime,
                     arrivalTimeZoneId:    b.returnArrivalTimeZoneId,
                     arrivalDate:          b.returnArrivalDate,
                     durationMinutes:      b.returnDurationMinutes,
                     aircraft:             b.aircraft,
                     stops:                b.stops },
                   cabin)}`
            : "";

        // ── Payment breakdown ─────────────────────────────────────────
        // Seat rows: always shown when seats are selected.
        // Distribute seatUsd evenly; if seatUsd=0 each row shows $0.00.
        const sc      = seatCodes.length || 1;
        const perSeat = seatUsd > 0 ? Math.round((seatUsd / sc) * 100) / 100 : 0;
        const seatRowsHTML = seatCodes.length > 0
            ? seatCodes.map((code, idx) => {
                const price = idx === seatCodes.length - 1
                    ? Math.round((seatUsd - perSeat * (sc - 1)) * 100) / 100
                    : perSeat;
                const bookingSnap = JSON.stringify({ exchangeRateAZN: b.exchangeRateAZN, exchangeRateEUR: b.exchangeRateEUR });
                return `<div class="bk-breakdown-item">
                    <span>${code}</span>
                    <span data-booking-price data-usd="${price}" data-booking='${bookingSnap}'>${fmt(price, b)}</span>
                </div>`;
            }).join("") : "";

        // Extra rows: aggregate identical extras across all passengers
        // e.g. "32 kg ×3" for pax0 + "32 kg ×2" for pax1 = "32 kg ×5"
        const extraAgg = new Map();
        (b.passengerExtras || []).forEach(pax => {
            const bags = Array.isArray(pax.baggage) ? pax.baggage
                       : pax.baggage ? [pax.baggage] : [];
            bags.forEach(bag => {
                const title = resolveExtraTitle(bag) || bag?.title;
                if (!title) return;
                const key = `bag-${bag.id}`;
                const qty = Number(bag.quantity || 1);
                if (extraAgg.has(key)) { extraAgg.get(key).qty += qty; }
                else extraAgg.set(key, {
                    type: t.my_account_detail_baggage || "Baggage",
                    title, qty, unitPrice: Number(bag.price || 0)
                });
            });
            if (pax.meal) {
                const title = resolveExtraTitle(pax.meal) || pax.meal?.title;
                if (title) {
                    const key = `meal-${pax.meal.id}`;
                    if (extraAgg.has(key)) extraAgg.get(key).qty += 1;
                    else extraAgg.set(key, {
                        type: t.my_account_detail_meal || "Meal",
                        title, qty: 1, unitPrice: Number(pax.meal.price || 0)
                    });
                }
            }
            if (pax.assistance) {
                const title = resolveExtraTitle(pax.assistance) || pax.assistance?.title;
                if (title) {
                    const key = `asst-${pax.assistance.id}`;
                    if (extraAgg.has(key)) extraAgg.get(key).qty += 1;
                    else extraAgg.set(key, {
                        type: t.my_account_detail_assistance || "Assistance",
                        title, qty: 1, unitPrice: Number(pax.assistance.price || 0)
                    });
                }
            }
        });
        // Legacy fallback when passengerExtras is absent
        if (extraAgg.size === 0) {
            [[b.baggage, t.my_account_detail_baggage || "Baggage"],
             [b.meal,    t.my_account_detail_meal    || "Meal"],
             [b.assistance, t.my_account_detail_assistance || "Assistance"]
            ].forEach(([opt, type]) => {
                if (!opt) return;
                const title = resolveExtraTitle(opt) || opt?.title;
                if (title) extraAgg.set(`legacy-${opt.id}`, {
                    type, title, qty: 1, unitPrice: Number(opt.price || 0)
                });
            });
        }
        const extraRowsHTML = [...extraAgg.values()].map(r => {
            const lineTotal = r.qty * r.unitPrice;
            const qStr      = r.qty > 1 ? ` ×${r.qty}` : "";
            const bookingSnap = JSON.stringify({ exchangeRateAZN: b.exchangeRateAZN, exchangeRateEUR: b.exchangeRateEUR });
            return `<div class="bk-breakdown-item">
                <span>${r.title}${qStr}</span>
                <span data-booking-price data-usd="${lineTotal}" data-booking='${bookingSnap}'>${fmt(lineTotal, b)}</span>
            </div>`;
        }).join("");

        // ── Action buttons (per spec, differ by tab) ─────────────────
        // waiting   → [Online Check-in] [Cancel]
        // checkedin → (no actions — cancellation blocked after check-in)
        // cancelled → [Delete]
        const checkinBtn = (tab === "waiting")
            ? `<button class="bk-btn-checkin" data-action="checkin">
                   ${t.check_out_success_check_in || t.my_account_booking_checkin || "Online Check-In"}</button>` : "";
        const cancelBtn = (tab === "waiting")
            ? `<button class="bk-btn-cancel" data-action="cancel">
                   ${t.my_account_action_cancel || "Cancel"}</button>` : "";
        const deleteBtn = (tab === "cancelled")
            ? `<button class="bk-btn-delete" data-action="delete">
                   ${t.my_account_action_delete || "Delete"}</button>` : "";

        // ── Assemble DOM ──────────────────────────────────────────────
        const card = document.createElement("div");
        card.className   = "booking-card";
        card.dataset.ref = b.bookingReference || "";
        card.dataset.tab = tab;

        card.innerHTML = `
        <div class="booking-card-header">
            <div class="booking-ref-block">
                <span class="booking-ref-label">${t.my_account_booking_ref || t.check_out_success_reservation_label || "Booking"}</span>
                <span class="booking-ref-value">${b.bookingReference || "—"}</span>
            </div>
        </div>
        <div class="booking-card-body">
            <div class="bk-passengers-section">
                <div class="bk-section-heading">${t.check_out_success_passengers_section || t.my_account_detail_passengers || "Passengers"}</div>
                ${paxHTML}
            </div>
            <div class="bk-divider"></div>
            ${outBlock}${retBlock}
        </div>
        <div class="booking-card-footer">
            <div class="bk-price-breakdown">
                <div class="bk-breakdown-section">
                    <div class="bk-breakdown-header">${t.check_out_success_flight_price_label || "Flight Price"}</div>
                    <div class="bk-breakdown-item">
                        <span>${b.flightNumber || "—"} × ${paxCount}</span>
                        <span data-booking-price data-usd="${ticketUsd}" data-booking='${JSON.stringify({ exchangeRateAZN: b.exchangeRateAZN, exchangeRateEUR: b.exchangeRateEUR })}'>${fmt(ticketUsd, b)}</span>
                    </div>
                </div>
                ${seatRowsHTML ? `
                <div class="bk-breakdown-section">
                    <div class="bk-breakdown-header">${t.check_out_success_seat_price_label || "Seat Selection"}</div>
                    ${seatRowsHTML}
                    <div class="bk-breakdown-subtotal">
                        <span>${t.check_out_success_seat_subtotal || "Seat Subtotal"}</span>
                        <span data-booking-price data-usd="${seatUsd}" data-booking='${JSON.stringify({ exchangeRateAZN: b.exchangeRateAZN, exchangeRateEUR: b.exchangeRateEUR })}'>${fmt(seatUsd, b)}</span>
                    </div>
                </div>` : ""}
                ${extraRowsHTML ? `
                <div class="bk-breakdown-section">
                    <div class="bk-breakdown-header">${t.check_out_success_extras_label || "Extra Services"}</div>
                    ${extraRowsHTML}
                    <div class="bk-breakdown-subtotal">
                        <span>${t.check_out_success_extras_subtotal || "Extras Subtotal"}</span>
                        <span data-booking-price data-usd="${extrasUsd}" data-booking='${JSON.stringify({ exchangeRateAZN: b.exchangeRateAZN, exchangeRateEUR: b.exchangeRateEUR })}'>${fmt(extrasUsd, b)}</span>
                    </div>
                </div>` : ""}
                <div class="bk-price-divider"></div>
                <div class="bk-total-row">
                    <span>${t.check_out_success_total_label || "Total Paid"}</span>
                    <strong data-booking-price data-usd="${totalUsd}" data-booking='${JSON.stringify({ exchangeRateAZN: b.exchangeRateAZN, exchangeRateEUR: b.exchangeRateEUR })}'>${fmt(totalUsd, b)}</strong>
                </div>
            </div>
            <div class="bk-card-actions">
                ${checkinBtn}${cancelBtn}${deleteBtn}
            </div>
        </div>`;

        // ── Listeners ─────────────────────────────────────────────────
        card.querySelector("[data-action='checkin']")?.addEventListener("click", () => {
            // Pass the booking reference so check_in.js can load it directly from backend
            const ref = encodeURIComponent(b.bookingReference || "");
            window.location.href = `../services/check_in.html?ref=${ref}`;
        });

        card.querySelector("[data-action='cancel']")?.addEventListener("click", async () => {
            const ref = b.bookingReference;
            const msg = (t.my_account_cancel_confirm || "Cancel booking {ref}?")
                .replace("{ref}", ref);
            const confirmed = await showConfirm(msg);
            if (!confirmed) return;
            const result = await BookingsAPI.cancel(ref);
            if (result?.ok === false) {
                showNotice(t.my_account_cancel_error || "Could not cancel booking. Please try again.");
                return;
            }
            // Move immediately to Cancelled panel
            const cancelPanel = list.querySelector(".res-tab-panel[data-tab='cancelled']");
            if (cancelPanel) {
                const newCard = buildCard({ ...b, status: "cancelled" }, "cancelled");
                const emptyMsg = cancelPanel.querySelector(".bk-empty-tab");
                if (emptyMsg) emptyMsg.remove();
                cancelPanel.appendChild(newCard);
            }
            card.remove();
            afterCardRemoved(tab);
        });

        card.querySelector("[data-action='delete']")?.addEventListener("click", async () => {
            const ref = b.bookingReference;
            const msg = (t.my_account_delete_confirm || "Permanently delete booking {ref}?")
                .replace("{ref}", ref);
            const confirmed = await showConfirm(msg);
            if (!confirmed) return;
            const result = await BookingsAPI.hardDelete(ref);
            if (result?.ok === false) {
                showNotice(t.my_account_delete_error || "Could not delete booking. Please try again.");
                return;
            }
            card.remove();
            afterCardRemoved("cancelled");
        });

        return card;
    } // end buildCard

    // ── afterCardRemoved: show empty-tab message / hide UI chrome ────
    function afterCardRemoved(tab) {
        const panel = list.querySelector(`.res-tab-panel[data-tab="${tab}"]`);
        if (panel && !panel.querySelector(".booking-card")) {
            panel.innerHTML =
                `<p class="bk-empty-tab">${t.my_account_tab_empty || "No reservations in this category."}</p>`;
        }
        renderActionBar(_activeTab);
        if (!list.querySelector(".booking-card")) {
            if (emptyState) emptyState.style.display = "";
            if (tabBar)     tabBar.style.display     = "none";
            if (actionBar)  actionBar.style.display  = "none";
        }
    }

    // ── buildPanel: one hidden/visible div per tab ────────────────────
    function buildPanel(tab, bookingList) {
        const panel       = document.createElement("div");
        panel.className   = "res-tab-panel";
        panel.dataset.tab = tab;
        panel.style.display = tab === _activeTab ? "" : "none";
        if (bookingList.length === 0) {
            panel.innerHTML =
                `<p class="bk-empty-tab">${t.my_account_tab_empty || "No reservations in this category."}</p>`;
        } else {
            bookingList.forEach(b => panel.appendChild(buildCard(b, tab)));
        }
        return panel;
    }

    // ── Render panels ─────────────────────────────────────────────────
    list.appendChild(buildPanel("waiting",   groups.waiting));
    list.appendChild(buildPanel("checkedin", groups.checkedin));
    list.appendChild(buildPanel("cancelled", groups.cancelled));

    // ── renderActionBar: bulk-action button between tabs and cards ────
    function renderActionBar(tab) {
        if (!actionBar) return;
        const hasCards = !!list.querySelector(
            `.res-tab-panel[data-tab="${tab}"] .booking-card`);

        // Hide bulk actions for checkedin, waiting, and cancelled tabs
        // - checkedin: cancellation blocked after check-in
        // - waiting: bulk cancel button removed per UI requirements
        // - cancelled: bulk delete button removed per UI requirements
        if (!hasCards || tab === "checkedin" || tab === "waiting" || tab === "cancelled") {
            actionBar.style.display = "none";
            return;
        }

        const isCancelled = tab === "cancelled";
        const label = isCancelled
            ? (t.my_account_delete_all_cancelled || "Delete All Reservations")
            : (t.my_account_cancel_all           || "Cancel All Reservations");
        const cls = isCancelled
            ? "tab-action-btn tab-action-btn--delete"
            : "tab-action-btn tab-action-btn--cancel";
        actionBar.innerHTML = `<button class="${cls}" data-bulk="${tab}">${label}</button>`;
        actionBar.style.display = "";
    }
    renderActionBar(_activeTab);

    // ── Tab button wiring ─────────────────────────────────────────────
    if (tabBar) {
        tabBar.querySelectorAll(".res-tab-btn").forEach(btn => {
            const k = btn.dataset.lang;
            if (k && t[k]) btn.textContent = t[k];
            btn.classList.toggle("active", btn.dataset.tab === _activeTab);
            btn.addEventListener("click", () => {
                const target = btn.dataset.tab;
                if (target === _activeTab) return;
                _activeTab = target;
                tabBar.querySelectorAll(".res-tab-btn").forEach(b =>
                    b.classList.toggle("active", b.dataset.tab === target));
                list.querySelectorAll(".res-tab-panel").forEach(p =>
                    p.style.display = p.dataset.tab === target ? "" : "none");
                renderActionBar(target);
            });
        });
    }

    // ── Bulk-action handler (delegated on actionBar) ──────────────────
    if (actionBar) {
        actionBar.addEventListener("click", async (e) => {
            const btn = e.target.closest("[data-bulk]");
            if (!btn) return;
            const tab = btn.dataset.bulk;
            const isCancelled = tab === "cancelled";
            const confirmMsg = isCancelled
                ? (t.my_account_delete_all_confirm || "Permanently delete all cancelled reservations?")
                : (t.my_account_cancel_all_confirm || "Cancel all reservations in this section?");

            const confirmed = await showConfirm(confirmMsg);
            if (!confirmed) return;

            const panel = list.querySelector(`.res-tab-panel[data-tab="${tab}"]`);
            if (!panel) return;
            const cards  = [...panel.querySelectorAll(".booking-card")];
            let failed = 0;

            for (const c of cards) {
                const ref = c.dataset.ref;
                if (!ref) continue;
                try {
                    const result = isCancelled
                        ? await BookingsAPI.hardDelete(ref)
                        : await BookingsAPI.cancel(ref);
                    if (result?.ok === false) { failed++; continue; }
                    if (!isCancelled) {
                        // Move to cancelled panel immediately
                        const cancelPanel = list.querySelector(".res-tab-panel[data-tab='cancelled']");
                        if (cancelPanel && _cachedGroups) {
                            const orig = (_cachedGroups[tab] || [])
                                .find(b => b.bookingReference === ref);
                            if (orig) {
                                const newCard = buildCard({ ...orig, status: "cancelled" }, "cancelled");
                                const emp = cancelPanel.querySelector(".bk-empty-tab");
                                if (emp) emp.remove();
                                cancelPanel.appendChild(newCard);
                            }
                        }
                    }
                    c.remove();
                } catch { failed++; }
            }

            if (failed > 0) {
                showNotice(isCancelled
                    ? (t.my_account_delete_error  || "Some bookings could not be deleted.")
                    : (t.my_account_cancel_error  || "Some bookings could not be cancelled."));
            }
            afterCardRemoved(tab);
        });
    }
}

/* =========================
   INIT
========================= */
document.addEventListener("DOMContentLoaded", () => {
    // Check authentication before showing page
    checkAuthentication();

    // Auto-open a section when redirected from another page.
    // check_out.js redirects here with ?section=bookings after payment.
    const params = new URLSearchParams(window.location.search);
    if (params.get("section") === "bookings") {
        // Wait for checkAuthentication to finish rendering the page before
        // opening the modal — use a short defer so the DOM is fully ready.
        setTimeout(() => {
            openModal(reservationsModal);
            loadReservations();
        }, 0);
    }
});

/* =========================
   PROFILE MODAL — READ-ONLY
========================= */

// Cache for country names across languages
let _countryNamesCache = { az: null, en: null, ru: null };

/**
 * Load country names from the same JSON files used by Register page.
 * Returns a map of { countryCode: localizedName }.
 */
async function loadCountryNames(lang = "az") {
    // Return cached if already loaded
    if (_countryNamesCache[lang]) {
        return _countryNamesCache[lang];
    }

    const files = { az: "countries_az.json", en: "countries_en.json", ru: "countries_ru.json" };
    try {
        const response = await fetch(`../../data/config/${files[lang]}`);
        const names = await response.json();
        _countryNamesCache[lang] = names;
        return names;
    } catch (error) {
        console.error(`Failed to load country names for ${lang}:`, error);
        return {};
    }
}

/**
 * Convert country code (e.g. "AZ") to localized country name (e.g. "Azərbaycan").
 * Falls back to the country code if name not found.
 */
async function getCountryName(countryCode, lang = "az") {
    if (!countryCode) return "—";
    
    const names = await loadCountryNames(lang);
    return names[countryCode] || countryCode;
}

/**
 * Load user profile data from backend and display in read-only format.
 * Displays all registration information except password.
 */
async function loadProfileData() {
    try {
        const result = await AuthAPI.getMe();
        if (!result.ok || !result.data) {
            console.error("[Profile] Failed to load profile data");
            return;
        }

        const user = result.data;
        const t = window.translations || {};
        const lang = localStorage.getItem("lang") || "en";

        // Basic Information
        document.getElementById("profileParticipantNumber").textContent = user.participantNumber || user.ParticipantNumber || "—";
        document.getElementById("profileFirstName").textContent         = user.firstName || "—";
        document.getElementById("profileLastName").textContent          = user.lastName || "—";
        document.getElementById("profileEmail").textContent             = user.email || "—";

        // Phone Number - Format: CallingCode + SubscriberPhone
        const phone = (user.callingCode && user.subscriberPhone)
            ? `${user.callingCode} ${user.subscriberPhone}`
            : (user.phoneNumber || user.subscriberPhone || "—");
        document.getElementById("profilePhone").textContent = phone;

        // Birth Date - Already in ISO format (yyyy-MM-dd)
        document.getElementById("profileBirthDate").textContent = user.birthDate || "—";

        // Gender - Localize and capitalize first letter
        let genderText = "—";
        if (user.gender) {
            const genderLower = user.gender.toLowerCase();
            if (genderLower === "male") {
                genderText = t.profile_gender_male || t.check_out_gender_male || "Male";
            } else if (genderLower === "female") {
                genderText = t.profile_gender_female || t.check_out_gender_female || "Female";
            } else {
                // Capitalize first letter as fallback
                genderText = user.gender.charAt(0).toUpperCase() + user.gender.slice(1);
            }
        }
        document.getElementById("profileGender").textContent = genderText;

        // Citizenship - Convert country code to localized name
        const citizenshipCode = user.citizenshipCountryCode || null;
        const citizenshipName = citizenshipCode ? await getCountryName(citizenshipCode, lang) : "—";
        document.getElementById("profileCitizenship").textContent = citizenshipName;

        // Document Type - Localize
        let docTypeText = "—";
        if (user.documentType) {
            if (user.documentType.toLowerCase() === "passport") {
                docTypeText = t.profile_doc_passport || t.check_out_doc_passport || "Passport";
            } else if (user.documentType.toLowerCase() === "idcard") {
                docTypeText = t.profile_doc_idcard || t.check_out_doc_idcard || "ID Card";
            } else {
                docTypeText = user.documentType;
            }
        }
        document.getElementById("profileDocumentType").textContent = docTypeText;

        // Document Number
        document.getElementById("profileDocumentNumber").textContent = user.documentNumber || "—";

        // Document Expiry Date - Already in ISO format (yyyy-MM-dd)
        document.getElementById("profileExpiryDate").textContent = user.expiryDate || "—";

    } catch (e) {
        console.error("[Profile] Error loading profile:", e);
    }
}

// Reload profile data when language changes to update localized values
document.addEventListener("languageChanged", () => {
    const modal = document.getElementById("profileModal");
    if (modal?.classList.contains("active")) {
        loadProfileData();
    }
});

/* =========================
   SECURITY MODAL — CHANGE PASSWORD
========================= */

// Password validation rules (reused from Register page)
const SPECIAL_RE = /[!@#$%^&*()\-_+=]/;
const PASSWORD_RULES = [
    { id: "new-rule-length", test: (v) => v.length >= 8, errorKey: "error_password_min_length" },
    { id: "new-rule-upper", test: (v) => /[A-Z]/.test(v), errorKey: "error_password_uppercase" },
    { id: "new-rule-lower", test: (v) => /[a-z]/.test(v), errorKey: "error_password_lowercase" },
    { id: "new-rule-digit", test: (v) => /\d/.test(v), errorKey: "error_password_digit" },
    { id: "new-rule-special", test: (v) => SPECIAL_RE.test(v), errorKey: "error_password_special" }
];

// Helper functions for validation messages
function setFieldError(elementId, message) {
    const el = document.getElementById(elementId);
    if (!el) return;
    el.textContent = message;
    el.style.display = message ? "block" : "none";
    el.classList.add("visible");
}

function setFieldOk(elementId) {
    const el = document.getElementById(elementId);
    if (!el) return;
    el.textContent = "";
    el.style.display = "none";
    el.classList.remove("visible");
}

// Update password rules checklist live
function updatePasswordRules(value) {
    PASSWORD_RULES.forEach(rule => {
        const li = document.getElementById(rule.id);
        if (!li) return;
        
        const pass = rule.test(value);
        li.classList.toggle("rule-pass", pass);
        li.classList.toggle("rule-fail", value.length > 0 && !pass);
        
        // Update icon: ☑ when pass, ☐ otherwise
        const icon = pass ? "☑" : "☐";
        const span = li.querySelector("span");
        if (span) {
            const langKey = span.getAttribute("data-lang");
            li.innerHTML = `${icon} <span ${langKey ? `data-lang="${langKey}"` : ""}>${span.textContent}</span>`;
        }
    });
}

// Check if all password rules pass
function allPasswordRulesPass(value) {
    return PASSWORD_RULES.every(rule => rule.test(value));
}

// Debounced backend password verification
let _verifyPasswordTimeout = null;
let _currentPasswordValid = false;

async function verifyCurrentPassword(password) {
    if (!password) {
        setFieldOk("errorCurrentPassword");
        _currentPasswordValid = false;
        return;
    }

    const result = await AccountAPI.verifyPassword(password);
    if (result.ok && result.valid) {
        setFieldOk("errorCurrentPassword");
        _currentPasswordValid = true;
    } else {
        const t = window.translations || {};
        setFieldError("errorCurrentPassword", t.security_current_wrong || "The current password is incorrect.");
        _currentPasswordValid = false;
    }
}

// Check if new password matches current password
function checkSamePassword(currentPassword, newPassword) {
    const t = window.translations || {};
    
    // Only check if current password is validated and new password is entered
    if (!_currentPasswordValid || !newPassword) {
        return;
    }
    
    if (currentPassword === newPassword) {
        setFieldError("errorNewPassword", t.security_same_password || "Your new password cannot be the same as your current password.");
    } else {
        setFieldOk("errorNewPassword");
    }
}

// Password toggle for all three fields
const securityToggles = document.querySelectorAll("#securityModal .toggle-password");
securityToggles.forEach(toggle => {
    toggle.addEventListener("click", () => {
        const targetId = toggle.dataset.target;
        const input = document.getElementById(targetId);
        const img = toggle.querySelector(".eye-icon");
        
        if (!input || !img) return;
        
        if (input.type === "password") {
            input.type = "text";
            img.src = "../../assets/images/icons/eye.svg";
            img.alt = "Hide";
        } else {
            input.type = "password";
            img.src = "../../assets/images/icons/eye-closed.svg";
            img.alt = "Show";
        }
    });
});

// Current Password - real-time validation on blur
const currentPasswordInput = document.getElementById("currentPassword");
if (currentPasswordInput) {
    currentPasswordInput.addEventListener("input", () => {
        // Clear validation timeout
        if (_verifyPasswordTimeout) {
            clearTimeout(_verifyPasswordTimeout);
        }
        // Clear error immediately when user starts typing
        setFieldOk("errorCurrentPassword");
        _currentPasswordValid = false;
    });

    currentPasswordInput.addEventListener("blur", () => {
        // Debounce verification by 500ms
        if (_verifyPasswordTimeout) {
            clearTimeout(_verifyPasswordTimeout);
        }
        _verifyPasswordTimeout = setTimeout(() => {
            verifyCurrentPassword(currentPasswordInput.value);
        }, 500);
    });
}

// New Password input - update rules live and check same password
const newPasswordInput = document.getElementById("newPassword");
const confirmNewPasswordInput = document.getElementById("confirmNewPassword");

if (newPasswordInput) {
    newPasswordInput.addEventListener("input", () => {
        updatePasswordRules(newPasswordInput.value);
        
        // Check if new password matches current password (real-time)
        if (currentPasswordInput) {
            checkSamePassword(currentPasswordInput.value, newPasswordInput.value);
        }
        
        // Re-validate confirm if user already typed
        if (confirmNewPasswordInput && confirmNewPasswordInput.value) {
            validatePasswordMatch();
        }
    });
}

// Confirm Password prerequisite check
if (confirmNewPasswordInput && newPasswordInput) {
    confirmNewPasswordInput.addEventListener("focus", () => {
        // If new password is empty, block and show prerequisite message
        if (!newPasswordInput.value) {
            const t = window.translations || {};
            setFieldError("errorNewPassword", t.security_confirm_prerequisite || "Please enter your new password first.");
            // Move focus back to new password
            setTimeout(() => newPasswordInput.focus(), 100);
        }
    });
    
    confirmNewPasswordInput.addEventListener("input", validatePasswordMatch);
    confirmNewPasswordInput.addEventListener("blur", validatePasswordMatch);
}

function validatePasswordMatch() {
    const t = window.translations || {};
    
    if (!confirmNewPasswordInput.value) {
        setFieldOk("errorConfirmPassword");
        return;
    }
    
    if (newPasswordInput.value !== confirmNewPasswordInput.value) {
        setFieldError("errorConfirmPassword", t.security_mismatch || "New passwords do not match.");
    } else {
        setFieldOk("errorConfirmPassword");
    }
}

// Validate new password against all rules
function validateNewPassword(password) {
    if (!password) {
        return { valid: false, errorKey: "security_new_required" };
    }
    
    for (const rule of PASSWORD_RULES) {
        if (!rule.test(password)) {
            return { valid: false, errorKey: rule.errorKey };
        }
    }
    
    return { valid: true };
}

// Form submission handler
const securityForm = document.getElementById("securityForm");
if (securityForm) {
    securityForm.addEventListener("submit", async (e) => {
        e.preventDefault();
        const t = window.translations || {};

        const currentPassword = document.getElementById("currentPassword")?.value || "";
        const newPassword     = document.getElementById("newPassword")?.value || "";
        const confirmPassword = document.getElementById("confirmNewPassword")?.value || "";

        // Clear all previous errors
        setFieldOk("errorCurrentPassword");
        setFieldOk("errorNewPassword");
        setFieldOk("errorConfirmPassword");

        let hasError = false;

        // Validate current password
        if (!currentPassword) {
            setFieldError("errorCurrentPassword", t.security_current_required || "Please enter your current password.");
            hasError = true;
        } else if (!_currentPasswordValid) {
            // Verify now if not already verified
            await verifyCurrentPassword(currentPassword);
            if (!_currentPasswordValid) {
                hasError = true;
            }
        }

        // Validate new password
        const newPasswordValidation = validateNewPassword(newPassword);
        if (!newPasswordValidation.valid) {
            setFieldError("errorNewPassword", t[newPasswordValidation.errorKey] || "Invalid password.");
            hasError = true;
        }

        // Check same password
        if (currentPassword === newPassword) {
            setFieldError("errorNewPassword", t.security_same_password || "Your new password cannot be the same as your current password.");
            hasError = true;
        }

        // Validate confirm password
        if (!confirmPassword) {
            setFieldError("errorConfirmPassword", t.security_confirm_required || "Please confirm your new password.");
            hasError = true;
        } else if (newPassword !== confirmPassword) {
            setFieldError("errorConfirmPassword", t.security_mismatch || "New passwords do not match.");
            hasError = true;
        }

        // Stop if frontend validation failed
        if (hasError) return;

        // Call backend
        const result = await AccountAPI.changePassword(currentPassword, newPassword);
        
        if (!result.ok) {
            // Check error type and show appropriate message
            const errorMsg = result.error?.toLowerCase() || "";
            
            if (errorMsg.includes("incorrect")) {
                setFieldError("errorCurrentPassword", t.security_current_wrong || "Current password is incorrect.");
            } else if (errorMsg.includes("same") || errorMsg.includes("cannot be the same")) {
                setFieldError("errorNewPassword", t.security_same_password || "Your new password cannot be the same as your current password.");
            } else {
                setFieldError("errorNewPassword", t.security_error || "Password change failed. Please try again.");
            }
            return;
        }

        // Success - show top notification and close modal immediately
        showPageNotification(t.security_success || "Your password has been updated successfully.");
        
        // Close modal IMMEDIATELY (notification continues independently)
        closeModal();
        
        // Reset form and visibility toggles
        securityForm.reset();
        
        // Reset all password fields to hidden
        ["currentPassword", "newPassword", "confirmNewPassword"].forEach(id => {
            const input = document.getElementById(id);
            const toggle = document.querySelector(`.toggle-password[data-target="${id}"]`);
            if (input) input.type = "password";
            if (toggle) {
                const img = toggle.querySelector(".eye-icon");
                if (img) {
                    img.src = "../../assets/images/icons/eye-closed.svg";
                    img.alt = "Show";
                }
            }
        });
        
        // Reset password rules to unchecked
        updatePasswordRules("");
        
        // Clear validation messages
        setFieldOk("errorCurrentPassword");
        setFieldOk("errorNewPassword");
        setFieldOk("errorConfirmPassword");
        
        // Reset validation state
        _currentPasswordValid = false;
    });
}

/* =========================
   DELETE ACCOUNT MODAL
========================= */

const confirmDeleteBtn = document.getElementById("confirmDeleteBtn");
const cancelDeleteBtn  = document.getElementById("cancelDeleteBtn");

if (confirmDeleteBtn) {
    confirmDeleteBtn.addEventListener("click", async () => {
        const t = window.translations || {};

        // Call API
        const result = await AccountAPI.deleteAccount();
        if (!result.ok) {
            showNotice(t.delete_error || "Account deletion failed. Please try again.", "error");
            return;
        }

        // Success — logout and redirect
        closeModal();
        showNotice(t.delete_success || "Your account has been successfully deleted.", "success");

        // Clear auth tokens and redirect after short delay
        setTimeout(() => {
            localStorage.removeItem("access_token");
            localStorage.removeItem("refresh_token");
            localStorage.removeItem("token_expires");
            localStorage.removeItem("current_user");
            window.location.href = "../../pages/home/home.html";
        }, 2000);
    });
}

if (cancelDeleteBtn) {
    cancelDeleteBtn.addEventListener("click", () => {
        closeModal();
    });
}
