/* =========================
   EXTRAS PAGE
   ─────────────────────────────────────────────────────────────────────
   Architecture:
   - All extra option data comes from backend GET /api/extras
   - All prices are stored in USD (backend source of truth)
   - CurrencyService converts USD → display currency at render time
   - selectedBooking is NEVER modified to store converted prices
   - basePrice / baseCurrency stay USD throughout the booking flow

   Option card localization:
   - Backend sends EN title/description (source of truth for IDs)
   - Frontend maps backend Id → localization key via EXTRA_KEY_MAP
   - Falls back to backend title when key not found (forward-compatible)

   Reads:  localStorage "selectedBooking"
   Writes: selectedBooking.extras / extrasBaseTotal / totalBasePrice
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
   GUARD — selectedBooking must exist
========================= */
const booking = JSON.parse(localStorage.getItem("selectedBooking"));

if (!booking || !booking.flightId) {
    window.location.href = "../../flight_booking/flight_booking.html";
    throw new Error("No booking found — redirecting.");
}

// Initialise extras state if not yet set
booking.extras ??= { baggage: null, meal: null, assistance: null };


/* =========================
   LOCALIZATION KEY MAP
   Maps backend ExtraOption.Id → { titleKey, descKey } in extras.json.
   This is the bridge between hardcoded EN backend strings and the
   multilingual frontend localization system.

   When the backend gains nameKey/descriptionKey fields, replace this
   map with: option.nameKey / option.descriptionKey directly.

   Backend seed:
     Id 1 – No extra baggage     (Baggage,    $0)
     Id 2 – 20 kg Checked Bag    (Baggage,   $35)
     Id 3 – 32 kg Checked Bag    (Baggage,   $60)
     Id 4 – Standard Meal        (Meal,        $0)
     Id 5 – Vegetarian Meal      (Meal,       $12)
     Id 6 – Premium Meal         (Meal,       $25)
     Id 7 – No assistance        (Assistance,  $0)
     Id 8 – Wheelchair Assistance(Assistance,  $0)
     Id 9 – Medical Assistance   (Assistance,  $0)
========================= */
const EXTRA_KEY_MAP = {
    1: { titleKey: "extras_bag_0_title",          descKey: "extras_bag_0_desc"          },
    2: { titleKey: "extras_bag_20_title",         descKey: "extras_bag_20_desc"         },
    3: { titleKey: "extras_bag_32_title",         descKey: "extras_bag_32_desc"         },
    4: { titleKey: "extras_meal_standard_title",  descKey: "extras_meal_standard_desc"  },
    5: { titleKey: "extras_meal_vegetarian_title",descKey: "extras_meal_vegetarian_desc"},
    6: { titleKey: "extras_meal_premium_title",   descKey: "extras_meal_premium_desc"   },
    7: { titleKey: "extras_assist_none_title",    descKey: "extras_assist_none_desc"    },
    8: { titleKey: "extras_assist_wheelchair_title",descKey:"extras_assist_wheelchair_desc"},
    9: { titleKey: "extras_assist_medical_title", descKey: "extras_assist_medical_desc" }
};

/** Resolve a translated title/description for an ExtraOption. */
function resolveOptionText(option) {
    const t    = window.translations;
    const keys = EXTRA_KEY_MAP[option.id];
    return {
        title: (keys && t?.[keys.titleKey]) || option.title,
        desc:  (keys && t?.[keys.descKey])  || option.description
    };
}


/* =========================
   ELEMENTS
========================= */
const baggageSection    = document.getElementById("baggageSection");
const mealSection       = document.getElementById("mealSection");
const assistanceSection = document.getElementById("assistanceSection");

// Summary identity
const summaryFlight     = document.getElementById("summaryFlight");
const summarySeat       = document.getElementById("summarySeat");

// Summary price breakdown
const flightPrice       = document.getElementById("flightPrice");    // flight base × pax
const seatPrice         = document.getElementById("seatPrice");      // seat surcharge
const summaryBaggage    = document.getElementById("summaryBaggage"); // selected extra name
const summaryMeal       = document.getElementById("summaryMeal");
const summaryAssistance = document.getElementById("summaryAssistance");
const extrasPrice       = document.getElementById("extrasPrice");    // extras subtotal
const grandTotal        = document.getElementById("grandTotal");     // grand total

const continueButton    = document.getElementById("continueButton");


/* =========================
   STATE
========================= */
const allExtras = { Baggage: [], Meal: [], Assistance: [] };


/* =========================
   CURRENCY FORMAT HELPER
   Always converts from USD base — never from a display value.
========================= */
function fmt(usdAmount) {
    if (window.CurrencyService) return CurrencyService.format(usdAmount);
    return `$${Number(usdAmount).toFixed(2)}`;
}

/** Format a free-of-charge price. */
function fmtFree(usdAmount) {
    if (usdAmount === 0) return window.translations?.extras_free || "FREE";
    return fmt(usdAmount);
}


/* =========================
   SAVE BOOKING STATE
========================= */
function saveBooking() {
    localStorage.setItem("selectedBooking", JSON.stringify(booking));
}


/* =========================
   LOAD EXTRAS FROM BACKEND
   GET /api/extras → [{ id, category, title, description, price }]
   price is always USD.
========================= */
async function loadExtras() {
    const items = await ExtrasAPI.getAll();
    allExtras.Baggage    = items.filter(e => e.category === "Baggage");
    allExtras.Meal       = items.filter(e => e.category === "Meal");
    allExtras.Assistance = items.filter(e => e.category === "Assistance");
}


/* =========================
   OPTION CARD
   - Title and description are resolved through EXTRA_KEY_MAP → translations
     so they update on language change without re-fetching the API.
   - Price is rendered via CurrencyService from the USD base (option.price).
========================= */
function createOptionCard(option, groupKey) {
    const t          = window.translations;
    const isSelected  = booking.extras[groupKey]?.id === option.id;
    const { title, desc } = resolveOptionText(option);

    const card = document.createElement("div");
    card.className = "service-option" + (isSelected ? " selected" : "");

    card.innerHTML = `
        <div class="option-info">
            <div class="option-title">${title}</div>
            <div class="option-description">${desc}</div>
        </div>
        <div class="option-right">
            <div class="option-price">${fmtFree(option.price)}</div>
            <div class="option-select">${isSelected ? "✓" : ""}</div>
        </div>
    `;

    card.addEventListener("click", () => {
        booking.extras[groupKey] = option;
        saveBooking();
        renderAll();
    });

    return card;
}


/* =========================
   RENDER SECTION
========================= */
function renderSection(container, options, groupKey) {
    container.innerHTML = "";
    options.forEach(opt => container.appendChild(createOptionCard(opt, groupKey)));
}


/* =========================
   UPDATE SUMMARY
   ─────────────────────────────────────────────────────────────────────
   Price breakdown — all source values are USD.
   Each line is independently converted to the display currency.
   Never sum display values; always sum USD first, then convert once.

   Layout:
     Flight:   [flight number]
     Seat:     [seat codes]
     ─────────────────────────
     Flight Price:   [basePrice × pax → display]
     Seat Selection: [seatExtraTotal → display]
     Baggage:        [selected name or "—"]
     Meal:           [selected name or "—"]
     Assistance:     [selected name or "—"]
     ─────────────────────────
     Extras Total:   [sum of selected extras USD → display]
     Grand Total:    [all USD → display]
========================= */
function updateSummary() {
    const t = window.translations;

    // ── Identity rows ──────────────────────────────────────────────────
    if (summaryFlight) {
        summaryFlight.textContent = booking.flightNumber || "—";
    }

    if (summarySeat) {
        const seats = booking.selectedSeats;
        summarySeat.textContent = (seats && seats.length > 0)
            ? seats.join(", ")
            : (t?.extras_none || "—");
    }

    // ── USD source amounts ─────────────────────────────────────────────
    const flightBaseUsd = Number(booking.basePrice)      || 0;
    const passengers    = parseInt(booking.passengers)   || 1;
    const seatUsd       = Number(booking.seatExtraTotal) || 0;

    const bag  = booking.extras.baggage;
    const meal = booking.extras.meal;
    const asst = booking.extras.assistance;

    const baggageUsd = bag  ? Number(bag.price)  : 0;
    const mealUsd    = meal ? Number(meal.price)  : 0;
    const assistUsd  = asst ? Number(asst.price)  : 0;
    const extrasUsd  = baggageUsd + mealUsd + assistUsd;

    const flightTotalUsd = flightBaseUsd * passengers;   // flight base × pax
    const grandTotalUsd  = flightTotalUsd + seatUsd + extrasUsd;

    // ── Extra selection names (localized) ──────────────────────────────
    const none = t?.extras_none || "—";

    if (summaryBaggage) {
        summaryBaggage.textContent = bag
            ? resolveOptionText(bag).title
            : none;
    }
    if (summaryMeal) {
        summaryMeal.textContent = meal
            ? resolveOptionText(meal).title
            : none;
    }
    if (summaryAssistance) {
        summaryAssistance.textContent = asst
            ? resolveOptionText(asst).title
            : none;
    }

    // ── Display values — each converted independently from USD ──────────
    if (flightPrice) flightPrice.textContent = fmt(flightTotalUsd);
    if (seatPrice)   seatPrice.textContent   = fmtFree(seatUsd);
    if (extrasPrice) extrasPrice.textContent  = fmtFree(extrasUsd);
    if (grandTotal)  grandTotal.textContent   = fmt(grandTotalUsd);

    // ── Keep USD totals on the in-memory booking object ────────────────
    // NOTE: Do NOT call saveBooking() here.
    // updateSummary is called on every render (language change, currency change,
    // option card click). Writing to localStorage on every render risks
    // overwriting a partially-loaded state and causes subtle race conditions.
    // saveBooking() is called explicitly only when the user changes a selection
    // (option card click, clear button) or clicks Continue.
    booking.extrasBaseTotal = extrasUsd;
    booking.totalBasePrice  = grandTotalUsd;
}


/* =========================
   RENDER ALL
========================= */
function renderAll() {
    renderSection(baggageSection,    allExtras.Baggage,    "baggage");
    renderSection(mealSection,       allExtras.Meal,       "meal");
    renderSection(assistanceSection, allExtras.Assistance, "assistance");
    updateSummary();
}


/* =========================
   CONTINUE
========================= */
continueButton.addEventListener("click", () => {
    saveBooking();
    window.location.href = "../../check_out/check_out.html";
});


/* =========================
   CLEAR SECTION BUTTONS
========================= */
document.querySelectorAll(".clear-service-button").forEach(btn => {
    btn.addEventListener("click", () => {
        const group = btn.dataset.group;
        if (group && Object.prototype.hasOwnProperty.call(booking.extras, group)) {
            booking.extras[group] = null;
            saveBooking();
            renderAll();
        }
    });
});


/* =========================
   LANGUAGE CHANGE
   language.js calls window.updateBookingSummary() after updating
   window.translations. resolveOptionText() reads translations at call
   time, so a full renderAll() re-renders cards in the new language.
========================= */
window.updateBookingSummary = updateSummary;

document.addEventListener("languageChanged", () => {
    renderAll();
});


/* =========================
   CURRENCY CHANGE
========================= */
window.addEventListener("currencyChanged", () => {
    renderAll();
});


/* =========================
   INIT
========================= */
async function init() {
    try {
        await loadExtras();
    } catch (err) {
        console.error("Extras init error:", err);
    }
    renderAll();
}

init();
