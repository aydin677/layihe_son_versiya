/* =========================
   EXTRAS PAGE — per-passenger model
   ─────────────────────────────────────────────────────────────────────
   Each passenger gets their own panel with three selection groups:

     Baggage    — single selection (radio); selected entry carries quantity (1–3)
     Meal       — single selection (radio)
     Assistance — single selection (radio)

   State shape written to localStorage "selectedBooking":

     booking.passengerExtras = [
       {
         passengerIndex: 0,
         seat:      "12A",
         baggage:   { id, title, price, quantity } | null,   // single item
         meal:      { id, title, price }            | null,
         assistance:{ id, title, price }            | null
       },
       …
     ]

     booking.extrasBaseTotal = sum of (baggage.price × baggage.quantity +
                                       meal.price + assistance.price) across all pax

   check_out.js reads extrasBaseTotal directly — no change required there.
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
   GUARD
========================= */
const booking = JSON.parse(localStorage.getItem("selectedBooking"));

if (!booking || !booking.flightId) {
    window.location.href = "../../flight_booking/flight_booking.html";
    throw new Error("No booking found — redirecting.");
}

if (window.BookingSession) BookingSession.start();

const passengerCount = parseInt(booking.passengers) || 1;

// ── Seat source ───────────────────────────────────────────────────────
function getSeatForPassenger(zeroBasedIndex) {
    const assignments = booking.passengerSeatAssignments;
    if (Array.isArray(assignments) && assignments.length > zeroBasedIndex) {
        return assignments[zeroBasedIndex]?.seatNumber || "";
    }
    return (booking.selectedSeats || [])[zeroBasedIndex] || "";
}

const selectedSeats = Array.isArray(booking.passengerSeatAssignments) &&
                      booking.passengerSeatAssignments.length > 0
    ? booking.passengerSeatAssignments.map(a => a.seatNumber).filter(Boolean)
    : (booking.selectedSeats || []);


/* =========================
   STATE INITIALISATION
========================= */
function normaliseBaggage(val) {
    // Accept any old shape and normalise to single { id, title, price, quantity } | null
    if (!val) return null;

    // New shape already
    if (!Array.isArray(val) && val.id !== undefined) {
        return { id: val.id, title: val.title, price: val.price,
                 quantity: Number(val.quantity) || 1 };
    }

    // Old array shape — take the first non-zero-price entry, or first entry
    if (Array.isArray(val) && val.length > 0) {
        const first = val.find(e => e?.id !== undefined && Number(e.price) > 0) || val[0];
        const opt   = first?.option || (first?.id !== undefined ? first : null);
        if (!opt) return null;
        return { id: opt.id, title: opt.title, price: opt.price,
                 quantity: Number(opt.quantity) || 1 };
    }

    return null;
}

function initPassengerExtras() {
    if (Array.isArray(booking.passengerExtras) &&
        booking.passengerExtras.length === passengerCount) {
        // Refresh seat values and normalise baggage to new shape
        booking.passengerExtras.forEach((entry, i) => {
            entry.seat    = getSeatForPassenger(i) || entry.seat || "";
            entry.baggage = normaliseBaggage(entry.baggage);
        });
        return booking.passengerExtras;
    }

    const arr = [];
    for (let i = 0; i < passengerCount; i++) {
        arr.push({
            passengerIndex: i,
            seat:           getSeatForPassenger(i),
            baggage:        null,
            meal:           null,
            assistance:     null
        });
    }

    // Migrate old flat extras shape → passenger 0
    const old = booking.extras;
    if (old && arr.length > 0) {
        const migrateOne = (val) => {
            if (!val) return null;
            if (val.option) return val.option;
            if (val.id)     return val;
            return null;
        };
        arr[0].baggage    = normaliseBaggage(old.baggage);
        arr[0].meal       = migrateOne(old.meal)       || migrateOne(old._meal_compat)       || null;
        arr[0].assistance = migrateOne(old.assistance) || migrateOne(old._assistance_compat) || null;
    }

    return arr;
}

booking.passengerExtras = initPassengerExtras();


/* =========================
   LOCALIZATION KEY MAP
========================= */
const EXTRA_KEY_MAP = {
    1: { titleKey: "extras_bag_0_title",             descKey: "extras_bag_0_desc"             },
    2: { titleKey: "extras_bag_20_title",            descKey: "extras_bag_20_desc"            },
    3: { titleKey: "extras_bag_32_title",            descKey: "extras_bag_32_desc"            },
    4: { titleKey: "extras_meal_standard_title",     descKey: "extras_meal_standard_desc"     },
    5: { titleKey: "extras_meal_vegetarian_title",   descKey: "extras_meal_vegetarian_desc"   },
    6: { titleKey: "extras_meal_premium_title",      descKey: "extras_meal_premium_desc"      },
    7: { titleKey: "extras_assist_none_title",       descKey: "extras_assist_none_desc"       },
    8: { titleKey: "extras_assist_wheelchair_title", descKey: "extras_assist_wheelchair_desc" },
    9: { titleKey: "extras_assist_medical_title",    descKey: "extras_assist_medical_desc"    }
};

function resolveOptionText(option) {
    const t    = window.translations;
    const keys = EXTRA_KEY_MAP[option.id];
    return {
        title: (keys && t?.[keys.titleKey]) || option.title       || "",
        desc:  (keys && t?.[keys.descKey])  || option.description || ""
    };
}


/* =========================
   ELEMENTS
========================= */
const passengerPanels     = document.getElementById("passengerPanels");
const summaryFlight       = document.getElementById("summaryFlight");
const summarySeat         = document.getElementById("summarySeat");
const flightPrice         = document.getElementById("flightPrice");
const seatPrice           = document.getElementById("seatPrice");
const extrasBreakdownRows = document.getElementById("extrasBreakdownRows");
const extrasPrice         = document.getElementById("extrasPrice");
const grandTotal          = document.getElementById("grandTotal");
const continueButton      = document.getElementById("continueButton");


/* =========================
   BACKEND OPTION CACHE
========================= */
const allOptions = { Baggage: [], Meal: [], Assistance: [] };


/* =========================
   CURRENCY HELPERS
========================= */
function fmt(usd) {
    if (window.CurrencyService) return CurrencyService.format(usd);
    return `$${Number(usd).toFixed(2)}`;
}
function fmtFree(usd) {
    return usd === 0 ? (window.translations?.extras_free || "FREE") : fmt(usd);
}


/* =========================
   SAVE
========================= */
function saveBooking() {
    booking.extrasBaseTotal = booking.passengerExtras.reduce((sum, pax) => {
        const bagAmt  = pax.baggage
            ? Number(pax.baggage.price) * (Number(pax.baggage.quantity) || 1)
            : 0;
        const mealAmt = pax.meal       ? Number(pax.meal.price)       : 0;
        const asAmt   = pax.assistance ? Number(pax.assistance.price) : 0;
        return sum + bagAmt + mealAmt + asAmt;
    }, 0);

    // Legacy compat for check_out.js (first selection of each category)
    let legBag = null, legMeal = null, legAsst = null;
    for (const pax of booking.passengerExtras) {
        if (!legBag  && pax.baggage)    legBag  = pax.baggage;
        if (!legMeal && pax.meal)       legMeal = pax.meal;
        if (!legAsst && pax.assistance) legAsst = pax.assistance;
    }
    booking.extras = { baggage: legBag, meal: legMeal, assistance: legAsst };

    localStorage.setItem("selectedBooking", JSON.stringify(booking));
}


/* =========================
   LOAD OPTIONS FROM BACKEND
========================= */
async function loadOptions() {
    const items = await ExtrasAPI.getAll();
    allOptions.Baggage    = items.filter(e => e.category === "Baggage");
    allOptions.Meal       = items.filter(e => e.category === "Meal");
    allOptions.Assistance = items.filter(e => e.category === "Assistance");
}


/* =========================
   QUANTITY STEPPER
   Injected directly into the selected baggage card.
   min=1, max=3. Buttons disable at boundaries.
   Operates on pax.baggage.quantity in-place; calls saveBooking +
   updateSummary without re-rendering the whole panel (avoids flicker).
========================= */
const BAG_QTY_MIN = 1;
const BAG_QTY_MAX = 3;

function buildQtyStepper(paxIndex) {
    const t   = window.translations || {};
    const pax = booking.passengerExtras[paxIndex];

    const row = document.createElement("div");
    row.className = "baggage-qty-row";

    const label = document.createElement("span");
    label.className   = "baggage-qty-label";
    label.textContent = t.extras_baggage_quantity || "Quantity";
    row.appendChild(label);

    const controls = document.createElement("div");
    controls.className = "baggage-qty-controls";

    const minusBtn = document.createElement("button");
    minusBtn.className   = "baggage-qty-btn";
    minusBtn.textContent = "−";
    minusBtn.type        = "button";

    // Use type="text" with inputmode="numeric" and maxlength="1"
    const valueEl = document.createElement("input");
    valueEl.type        = "text";
    valueEl.inputMode   = "numeric";
    valueEl.className   = "baggage-qty-value";
    valueEl.maxLength   = 1;

    const plusBtn = document.createElement("button");
    plusBtn.className   = "baggage-qty-btn";
    plusBtn.textContent = "+";
    plusBtn.type        = "button";

    // Error message element for invalid input
    const errorMsg = document.createElement("div");
    errorMsg.className = "baggage-qty-error";
    errorMsg.style.display = "none";

    function refresh() {
        const qty = pax.baggage?.quantity ?? 1;
        valueEl.value           = qty;
        minusBtn.disabled       = qty <= BAG_QTY_MIN;
        plusBtn.disabled        = qty >= BAG_QTY_MAX;
    }
    refresh();

    // Prevent input clicks from bubbling to card (prevents deselection)
    valueEl.addEventListener("click", (e) => {
        e.stopPropagation();
    });

    // Prevent mousedown from bubbling (some browsers trigger this before click)
    valueEl.addEventListener("mousedown", (e) => {
        e.stopPropagation();
    });

    // Block invalid keypresses BEFORE they appear in the input
    // AND show appropriate validation message
    valueEl.addEventListener("keydown", (e) => {
        // Allow navigation keys
        const allowedKeys = [
            "Backspace", "Delete", "Tab", 
            "ArrowLeft", "ArrowRight", "Home", "End"
        ];
        
        if (allowedKeys.includes(e.key)) {
            // Clear error when navigating
            errorMsg.style.display = "none";
            valueEl.classList.remove("invalid");
            return; // Allow these keys
        }
        
        // Special handling for Enter
        if (e.key === "Enter") {
            e.preventDefault();
            e.stopPropagation();
            valueEl.blur(); // Trigger blur validation
            return;
        }
        
        // Only allow keys 1, 2, 3
        if (e.key === "1" || e.key === "2" || e.key === "3") {
            // Clear error for valid input
            errorMsg.style.display = "none";
            valueEl.classList.remove("invalid");
            return; // Allow, but input will be limited to 1 character by maxLength
        }
        
        // Check if it's a numeric digit outside range
        const isNumericDigit = /^[0-9]$/.test(e.key);
        
        if (isNumericDigit) {
            // Numeric digit outside 1-3 range (0, 4, 5, 6, 7, 8, 9)
            e.preventDefault();
            const t = window.translations || {};
            errorMsg.textContent = 
                t.extras_baggage_qty_range_error || 
                `Only values between ${BAG_QTY_MIN} and ${BAG_QTY_MAX} are allowed.`;
            errorMsg.style.display = "block";
            valueEl.classList.add("invalid");
            
            // Auto-hide error after 3 seconds
            setTimeout(() => {
                errorMsg.style.display = "none";
                valueEl.classList.remove("invalid");
            }, 3000);
        } else {
            // Non-numeric character (letters, symbols, etc.)
            e.preventDefault();
            const t = window.translations || {};
            errorMsg.textContent = 
                t.extras_baggage_qty_numeric_error || 
                "Only numeric values are allowed.";
            errorMsg.style.display = "block";
            valueEl.classList.add("invalid");
            
            // Auto-hide error after 3 seconds
            setTimeout(() => {
                errorMsg.style.display = "none";
                valueEl.classList.remove("invalid");
            }, 3000);
        }
    });

    // Additional safeguard: clean input on any change
    valueEl.addEventListener("input", (e) => {
        e.stopPropagation();
        
        const val = valueEl.value;
        
        // Only allow 1, 2, or 3 - remove anything else
        const cleaned = val.replace(/[^123]/g, '');
        
        if (val !== cleaned) {
            valueEl.value = cleaned;
        }
        
        // Validate the cleaned value
        if (cleaned === "") {
            errorMsg.style.display = "none";
            valueEl.classList.remove("invalid");
        } else {
            const num = parseInt(cleaned);
            
            if (num >= BAG_QTY_MIN && num <= BAG_QTY_MAX) {
                // Valid
                errorMsg.style.display = "none";
                valueEl.classList.remove("invalid");
            } else {
                // Should never happen with maxLength=1 and keydown filtering
                // but keep as safeguard
                const t = window.translations || {};
                errorMsg.textContent = 
                    t.extras_baggage_qty_error || 
                    `Only values between ${BAG_QTY_MIN} and ${BAG_QTY_MAX} are allowed.`;
                errorMsg.style.display = "block";
                valueEl.classList.add("invalid");
            }
        }
    });

    // Handle paste - only allow if it's exactly "1", "2", or "3"
    // Show appropriate validation message for rejected pastes
    valueEl.addEventListener("paste", (e) => {
        e.preventDefault();
        e.stopPropagation();
        
        const pastedText = (e.clipboardData || window.clipboardData).getData("text");
        
        // Only accept if it's exactly "1", "2", or "3"
        if (pastedText === "1" || pastedText === "2" || pastedText === "3") {
            valueEl.value = pastedText;
            
            // Clear any error
            errorMsg.style.display = "none";
            valueEl.classList.remove("invalid");
            
            // Trigger input event for validation
            const inputEvent = new Event("input", { bubbles: false });
            valueEl.dispatchEvent(inputEvent);
        } else {
            // Rejected paste - determine error type
            const t = window.translations || {};
            
            // Check if pasted text is numeric
            const isNumeric = /^[0-9]+$/.test(pastedText.trim());
            
            if (isNumeric) {
                // Numeric but out of range
                errorMsg.textContent = 
                    t.extras_baggage_qty_range_error || 
                    `Only values between ${BAG_QTY_MIN} and ${BAG_QTY_MAX} are allowed.`;
            } else {
                // Non-numeric
                errorMsg.textContent = 
                    t.extras_baggage_qty_numeric_error || 
                    "Only numeric values are allowed.";
            }
            
            errorMsg.style.display = "block";
            valueEl.classList.add("invalid");
            
            // Auto-hide error after 3 seconds
            setTimeout(() => {
                errorMsg.style.display = "none";
                valueEl.classList.remove("invalid");
            }, 3000);
        }
    });

    // Handle blur (when user leaves the input)
    valueEl.addEventListener("blur", (e) => {
        e.stopPropagation();
        
        if (!pax.baggage) return;
        
        const val = valueEl.value.trim();
        let finalQty = pax.baggage.quantity || 1;
        
        if (val !== "") {
            const num = parseInt(val);
            
            if (!isNaN(num) && num >= BAG_QTY_MIN && num <= BAG_QTY_MAX) {
                finalQty = num;
            }
        }
        
        // Update and save
        pax.baggage.quantity = finalQty;
        refresh();
        saveBooking();
        if (window.BookingSession) BookingSession.resetActivity();
        updateSummary();
        
        // Clear any error
        errorMsg.style.display = "none";
        valueEl.classList.remove("invalid");
    });

    minusBtn.addEventListener("click", (e) => {
        e.stopPropagation();   // don't bubble to the card's toggle handler
        if (!pax.baggage) return;
        const next = Math.max(BAG_QTY_MIN, (pax.baggage.quantity || 1) - 1);
        pax.baggage.quantity = next;
        refresh();
        saveBooking();
        if (window.BookingSession) BookingSession.resetActivity();
        updateSummary();
    });

    plusBtn.addEventListener("click", (e) => {
        e.stopPropagation();
        if (!pax.baggage) return;
        const next = Math.min(BAG_QTY_MAX, (pax.baggage.quantity || 1) + 1);
        pax.baggage.quantity = next;
        refresh();
        saveBooking();
        if (window.BookingSession) BookingSession.resetActivity();
        updateSummary();
    });

    controls.appendChild(minusBtn);
    controls.appendChild(valueEl);
    controls.appendChild(plusBtn);
    row.appendChild(controls);
    row.appendChild(errorMsg);

    return row;
}


/* =========================
   OPTION CARD
   ─────────────────────────────────────────────────────────────────────
   All three categories now use radio (single-select) behaviour.
   Baggage:    selecting a new type auto-deselects the previous one
               and resets quantity to 1.
   Meal:       selecting a new meal auto-deselects the previous one.
   Assistance: same as Meal.

   Baggage card injects a quantity stepper when selected.
========================= */
function createOptionCard(option, paxIndex, groupKey) {
    const pax           = booking.passengerExtras[paxIndex];
    const { title, desc } = resolveOptionText(option);
    const isBaggage     = groupKey === "baggage";

    // Determine selected state
    const isSelected = isBaggage
        ? pax.baggage?.id === option.id
        : pax[groupKey]?.id === option.id;

    const card = document.createElement("div");
    card.className = "service-option radio-option" + (isSelected ? " selected" : "");

    // Build multi-currency price display
    const usdPrice = Number(option.price);
    let priceHtml;
    
    if (usdPrice === 0) {
        priceHtml = `<div class="option-price-free">${window.translations?.extras_free || "FREE"}</div>`;
    } else {
        const aznPrice = window.CurrencyService ? CurrencyService.convert(usdPrice, "AZN") : usdPrice * 1.70;
        const eurPrice = window.CurrencyService ? CurrencyService.convert(usdPrice, "EUR") : usdPrice * 0.92;
        
        console.log(`[Extras Currency] Option: ${title}`);
        console.log(`[Extras Currency]   - Original USD price: $${usdPrice.toFixed(2)}`);
        console.log(`[Extras Currency]   - Converted AZN price: ₼${aznPrice.toFixed(2)}`);
        console.log(`[Extras Currency]   - Converted EUR price: €${eurPrice.toFixed(2)}`);
        
        priceHtml = `
            <div class="option-price-multi">
                <div class="price-currency">
                    <span class="currency-symbol">$</span>
                    <span class="price-value" data-usd="${usdPrice}">${usdPrice.toFixed(2)}</span>
                    <span class="currency-code">USD</span>
                </div>
                <div class="price-currency">
                    <span class="currency-symbol">₼</span>
                    <span class="price-value azn-price">${aznPrice.toFixed(2)}</span>
                    <span class="currency-code">AZN</span>
                </div>
                <div class="price-currency">
                    <span class="currency-symbol">€</span>
                    <span class="price-value eur-price">${eurPrice.toFixed(2)}</span>
                    <span class="currency-code">EUR</span>
                </div>
            </div>
        `;
    }
    
    card.innerHTML = `
        <div class="option-info">
            <div class="option-title">${title}</div>
            <div class="option-description">${desc}</div>
        </div>
        <div class="option-right">
            ${priceHtml}
            <div class="option-select">${isSelected ? "✓" : ""}</div>
        </div>
    `;

    // Inject quantity stepper inside .option-info when a paid baggage option is selected.
    // "No extra baggage" (price = 0) never shows a stepper — it has no quantity.
    if (isBaggage && isSelected && Number(option.price) > 0) {
        const infoDiv = card.querySelector(".option-info");
        if (infoDiv) infoDiv.appendChild(buildQtyStepper(paxIndex));
    }

    card.addEventListener("click", () => {
        const p = booking.passengerExtras[paxIndex];

        if (isBaggage) {
            if (p.baggage?.id === option.id) {
                // Clicking the already-selected baggage deselects it
                p.baggage = null;
            } else {
                // Select this type, reset quantity to 1, auto-deselects any previous
                p.baggage = {
                    id:       option.id,
                    title:    option.title,
                    price:    option.price,
                    quantity: 1
                };
            }
        } else {
            // Meal / Assistance: radio — deselect if same, otherwise replace
            if (p[groupKey]?.id === option.id) {
                p[groupKey] = null;
            } else {
                p[groupKey] = { id: option.id, title: option.title, price: option.price };
            }
        }

        saveBooking();
        if (window.BookingSession) BookingSession.resetActivity();
        renderPassengerPanels();
        updateSummary();
    });

    return card;
}


/* =========================
   CATEGORY GROUP
========================= */
function renderCategoryGroup(container, options, paxIndex, groupKey, labelKey) {
    const t = window.translations || {};

    const heading = document.createElement("div");
    heading.className   = "category-heading";
    heading.textContent = t[labelKey] || labelKey;
    container.appendChild(heading);

    options.forEach(opt => {
        container.appendChild(createOptionCard(opt, paxIndex, groupKey));
    });
}


/* =========================
   PASSENGER PANEL
   ─────────────────────────────────────────────────────────────────────
   Each passenger produces:
     • one full-width heading strip  (.passenger-heading-row)
     • one .extra-service row for Baggage    (image left, options right)
     • one .extra-service row for Meal       (image left, options right)
     • one .extra-service row for Assistance (image left, options right)

   This gives N × 3 images for N passengers as specified.
========================= */
function buildPassengerPanel(paxIndex) {
    const t    = window.translations || {};
    const pax  = booking.passengerExtras[paxIndex];
    const seat = getSeatForPassenger(paxIndex) || pax.seat || "—";

    // Wrapper that groups the heading + three category rows
    const block = document.createElement("div");
    block.className = "passenger-block";

    // ── Full-width passenger heading ───────────────────────────────────
    const headingRow = document.createElement("div");
    headingRow.className = "passenger-heading-row";
    headingRow.innerHTML = `
        <div class="passenger-panel-heading">
            <span>${t.extras_passenger_heading || "Passenger"} ${paxIndex + 1}</span>
            <span class="pax-seat">${t.extras_passenger_seat_label || "Seat"}: ${seat}</span>
        </div>
    `;
    block.appendChild(headingRow);

    // Category definitions — image, group key, label translation key
    const categories = [
        {
            img:      "../../../assets/images/services/baggage_services.jpeg",
            altKey:   "extras_baggage_label",
            options:  allOptions.Baggage,
            groupKey: "baggage",
            labelKey: "extras_baggage_label"
        },
        {
            img:      "../../../assets/images/services/in_flight_meals.jpeg",
            altKey:   "extras_meal_label",
            options:  allOptions.Meal,
            groupKey: "meal",
            labelKey: "extras_meal_label"
        },
        {
            img:       "../../../assets/images/services/special_assistance.jpeg",
            altKey:    "extras_assistance_label",
            options:   allOptions.Assistance,
            groupKey:  "assistance",
            labelKey:  "extras_assistance_label",
            isLast:    true
        }
    ];

    categories.forEach(({ img, altKey, options, groupKey, labelKey, isLast }) => {
        if (options.length === 0) return;

        const section = document.createElement("section");
        section.className = "extra-service";

        // Left — image
        const leftDiv = document.createElement("div");
        leftDiv.className = "service-image";
        leftDiv.innerHTML = `
            <div class="image-container">
                <img src="${img}" alt="${t[altKey] || altKey}">
            </div>
        `;

        // Right — options
        const rightDiv = document.createElement("div");
        rightDiv.className = "service-content";

        const optionsDiv = document.createElement("div");
        optionsDiv.className = "service-options";

        renderCategoryGroup(optionsDiv, options, paxIndex, groupKey, labelKey);
        rightDiv.appendChild(optionsDiv);

        // Clear All appears only on the last category row of this passenger
        if (isLast) {
            const clearBtn = document.createElement("button");
            clearBtn.className   = "clear-passenger-button";
            clearBtn.textContent = t.extras_clear_all || "Clear All";
            clearBtn.addEventListener("click", () => {
                const p = booking.passengerExtras[paxIndex];
                p.baggage    = null;
                p.meal       = null;
                p.assistance = null;
                saveBooking();
                renderPassengerPanels();
                updateSummary();
            });
            rightDiv.appendChild(clearBtn);
        }

        section.appendChild(leftDiv);
        section.appendChild(rightDiv);
        block.appendChild(section);
    });

    return block;
}


/* =========================
   RENDER PASSENGER PANELS
========================= */
function renderPassengerPanels() {
    if (!passengerPanels) return;
    passengerPanels.innerHTML = "";
    for (let i = 0; i < passengerCount; i++) {
        passengerPanels.appendChild(buildPassengerPanel(i));
    }
}


/* =========================
   UPDATE SUMMARY
========================= */
function updateSummary() {
    const t = window.translations || {};

    if (summaryFlight) summaryFlight.textContent = booking.flightNumber || "—";
    if (summarySeat) {
        summarySeat.textContent = selectedSeats.length > 0
            ? selectedSeats.join(", ")
            : (t.extras_none || "—");
    }

    const flightBaseUsd  = Number(booking.basePrice)      || 0;
    const paxCount       = parseInt(booking.passengers)   || 1;
    const seatUsd        = Number(booking.seatExtraTotal) || 0;
    const flightTotalUsd = flightBaseUsd * paxCount;

    if (flightPrice) flightPrice.textContent = fmt(flightTotalUsd);
    if (seatPrice)   seatPrice.textContent   = fmtFree(seatUsd);

    let totalExtrasUsd = 0;

    if (extrasBreakdownRows) {
        extrasBreakdownRows.innerHTML = "";
        let hasAny = false;

        booking.passengerExtras.forEach((pax, idx) => {
            const seatLabel = selectedSeats[idx] || `#${idx + 1}`;
            const lines     = [];

            if (pax.baggage) {
                const qty = Number(pax.baggage.quantity) || 1;
                const usd = Number(pax.baggage.price) * qty;
                totalExtrasUsd += usd;
                const baseTitle = resolveOptionText(pax.baggage).title || pax.baggage.title;
                lines.push({ label: qty > 1 ? `${baseTitle} × ${qty}` : baseTitle, usd });
            }
            if (pax.meal) {
                const usd = Number(pax.meal.price);
                totalExtrasUsd += usd;
                lines.push({ label: resolveOptionText(pax.meal).title || pax.meal.title, usd });
            }
            if (pax.assistance) {
                const usd = Number(pax.assistance.price);
                totalExtrasUsd += usd;
                lines.push({ label: resolveOptionText(pax.assistance).title || pax.assistance.title, usd });
            }

            if (lines.length === 0) return;
            hasAny = true;

            const paxRow = document.createElement("div");
            paxRow.className   = "summary-card";
            paxRow.style.cssText = "font-weight:700; padding-bottom:4px;";
            paxRow.innerHTML = `
                <span>${t.extras_passenger_heading || "Passenger"} ${idx + 1}
                      <small style="font-weight:400; margin-left:6px;">${seatLabel}</small></span>
                <span></span>
            `;
            extrasBreakdownRows.appendChild(paxRow);

            lines.forEach(({ label, usd }) => {
                const row = document.createElement("div");
                row.className        = "summary-card";
                row.style.paddingLeft = "12px";
                row.innerHTML = `<span>${label}</span><strong>${fmtFree(usd)}</strong>`;
                extrasBreakdownRows.appendChild(row);
            });
        });

        if (!hasAny) {
            const noneRow = document.createElement("div");
            noneRow.className = "summary-card";
            noneRow.innerHTML = `<span>${t.extras_extras_total_label || "Extras"}</span><strong>${t.extras_none || "—"}</strong>`;
            extrasBreakdownRows.appendChild(noneRow);
        }
    } else {
        booking.passengerExtras.forEach(pax => {
            if (pax.baggage)    totalExtrasUsd += Number(pax.baggage.price) * (Number(pax.baggage.quantity) || 1);
            if (pax.meal)       totalExtrasUsd += Number(pax.meal.price);
            if (pax.assistance) totalExtrasUsd += Number(pax.assistance.price);
        });
    }

    if (extrasPrice) extrasPrice.textContent = fmtFree(totalExtrasUsd);
    if (grandTotal)  grandTotal.textContent  = fmt(flightTotalUsd + seatUsd + totalExtrasUsd);

    booking.extrasBaseTotal = totalExtrasUsd;
    booking.totalBasePrice  = flightTotalUsd + seatUsd + totalExtrasUsd;
}


/* =========================
   CONTINUE
========================= */
continueButton.addEventListener("click", () => {
    saveBooking();
    window.location.href = "../../check_out/check_out.html";
});


/* =========================
   UPDATE CONVERTED PRICES
   Called after CurrencyService rates are loaded to refresh all AZN/EUR displays
========================= */
function updateConvertedPrices() {
    if (!window.CurrencyService) return;
    
    console.log('[Extras Currency] Updating all converted prices...');
    console.log('[Extras Currency]   - AZN rate:', CurrencyService.convert(1, "AZN"));
    console.log('[Extras Currency]   - EUR rate:', CurrencyService.convert(1, "EUR"));
    
    // Update all price displays in option cards
    document.querySelectorAll('.option-price-multi .price-value[data-usd]').forEach(el => {
        const usdPrice = Number(el.dataset.usd);
        const parentMulti = el.closest('.option-price-multi');
        
        if (parentMulti) {
            const aznEl = parentMulti.querySelector('.azn-price');
            const eurEl = parentMulti.querySelector('.eur-price');
            
            if (aznEl) {
                const aznPrice = CurrencyService.convert(usdPrice, "AZN");
                aznEl.textContent = aznPrice.toFixed(2);
            }
            
            if (eurEl) {
                const eurPrice = CurrencyService.convert(usdPrice, "EUR");
                eurEl.textContent = eurPrice.toFixed(2);
            }
        }
    });
    
    console.log('[Extras Currency] ✅ All converted prices updated');
}


/* =========================
   INIT
========================= */
async function init() {
    // Wait for currency service to load rates
    if (window.CurrencyService && !CurrencyService.isLive()) {
        console.log('[Extras Currency] Waiting for CurrencyService to initialize...');
        await CurrencyService.init();
    }
    
    await loadOptions();
    renderPassengerPanels();
    updateSummary();
    
    // Update converted prices after rendering
    updateConvertedPrices();
}

init();


/* =========================
   LANGUAGE / CURRENCY CHANGE
========================= */
document.addEventListener("languageChanged", () => {
    renderPassengerPanels();
    updateSummary();
    updateConvertedPrices();
});

window.addEventListener("currencyChanged", () => {
    updateSummary();
    updateConvertedPrices();
});
