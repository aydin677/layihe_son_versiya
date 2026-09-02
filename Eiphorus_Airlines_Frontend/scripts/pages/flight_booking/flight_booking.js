/* =========================
   FLIGHT BOOKING PAGE
   Now uses Backend API instead of flights.json
========================= */

/* =========================
   SESSION TIMEOUT MODAL
   ─────────────────────────────────────────────────────────────────────
   bookingSession.js sets sessionStorage.sessionExpired = "1" before
   redirecting here when the inactivity timer fires.
   We check on every page load and show the modal if the flag is set.
   The modal stays visible until the user explicitly clicks OK.
========================= */
(function initSessionTimeoutModal() {
    if (!window.BookingSession?.wasExpired()) return;

    const modal = document.getElementById("sessionTimeoutModal");
    const okBtn = document.getElementById("sessionTimeoutOk");
    if (!modal) return;

    // Show immediately — do NOT wait for DOMContentLoaded because the
    // element is already in the DOM and the flag is already set.
    modal.classList.add("show");

    const dismiss = () => {
        modal.classList.remove("show");
        BookingSession.clearExpiredFlag();
    };

    if (okBtn) okBtn.addEventListener("click", dismiss);

    // Also update OK button text once translations are ready
    // (language.js fires DOMContentLoaded internally)
    document.addEventListener("languageChanged", () => {
        const t = window.translations;
        if (okBtn && t?.session_timeout_ok) okBtn.textContent = t.session_timeout_ok;
        // Update h2 and p in case they hadn't loaded yet
        const h2 = modal.querySelector("h2[data-lang='session_timeout_title']");
        const p  = modal.querySelector("p[data-lang='session_timeout_message']");
        if (h2 && t?.session_timeout_title)   h2.textContent = t.session_timeout_title;
        if (p  && t?.session_timeout_message) p.textContent  = t.session_timeout_message;
    });
})();

/* =========================
   FORWARD BUTTON
   ─────────────────────────────────────────────────────────────────────
   Shown when an active seat session exists in localStorage.
   "Forward" means: return to the EXISTING seat selection session —
   no holds are released, no new session is created.
   Only "Select Flight" starts a new session (releasing previous holds).
========================= */
const forwardButton = document.getElementById("forwardButton");

(function initForwardButton() {
    if (!forwardButton) return;

    const existingBooking = JSON.parse(localStorage.getItem("selectedBooking") || "null");

    // Show the button ONLY when the user has already navigated to Seat Selection
    // at least once for this booking — indicated by the seatSessionActive flag
    // written by the SELECT FLIGHT handler when it navigates to seat_selection.html.
    // On the user's first visit to Flight Booking (before any "Select Flight" click),
    // this flag is absent and the button stays hidden.
    if (existingBooking?.seatSessionActive === true) {
        forwardButton.style.display = "";

        // Resume the inactivity timer while the user reviews on this page.
        // The timer was running on seat_selection/extras/check_out and we
        // must keep it alive here too so 5 min of inactivity on this page
        // also expires the session.
        if (window.BookingSession) BookingSession.start();
    }

    forwardButton.addEventListener("click", () => {
        // Navigate back to the existing seat selection session.
        // No holds are released — seat_selection.js will reload state from backend.
        window.location.href = "../services/seat_selection.html";
    });
})();

/* =========================
   BOOKING DATA FROM SESSION
========================= */
const bookingData = JSON.parse(sessionStorage.getItem("bookingData"));

if (!bookingData) {
    window.location.href = "../home/home.html";
}

/* =========================
   ELEMENTS
========================= */
const flightResults = document.getElementById("flightResults");
const flightCount = document.getElementById("flightCount");
const sortSelect = document.getElementById("sortFlights");
const filterStops = document.getElementById("filterStops");

/* =========================
   DATA
========================= */
let allFlights = [];
let displayedFlights = [];
let airports = [];

/* =========================
   INITIALIZE
========================= */
(async () => {
    await loadAirports();
    updateBookingSummary();
    await loadFlights();
})();

/* =========================
   LOAD AIRPORTS FROM API
========================= */
async function loadAirports() {
    try {
        airports = await AirportService.getAllAirports();
        console.log(`Loaded ${airports.length} airports from API`);
    } catch (error) {
        console.error("Error loading airports:", error);
        // Fallback to empty array
        airports = [];
    }
}

/* =========================
   LOAD FLIGHTS FROM API
========================= */
async function loadFlights() {
    try {
        // Show loading state
        flightResults.innerHTML = `
            <div class="loading-state">
                <p data-lang="flight_results_loading"></p>
            </div>
        `;

        // Prepare search criteria from booking data
        const searchCriteria = {
            from:          bookingData.departure.code,
            to:            bookingData.destination.code,
            departureDate: bookingData.departureDate,
            returnDate:    bookingData.tripType === "round-trip" ? bookingData.returnDate : null,
            passengers:    parseInt(bookingData.passengers) || 1,
            cabinClass:    bookingData.travelClass || "Economy",
            tripType:      bookingData.tripType || "one-way"
        };

        console.log("Searching flights with criteria:", searchCriteria);

        // Call FlightService
        const result = await FlightService.searchFlights(searchCriteria);

        if (!result.success) {
            // Show error message
            flightResults.innerHTML = `
                <div class="error-state">
                    <p>${result.error || "Failed to load flights. Please try again."}</p>
                </div>
            `;
            flightCount.textContent = "0";
            return;
        }

        // Store flights
        allFlights = result.flights;
        console.log(`[FLIGHT SEARCH] Found ${allFlights.length} flights from API`);
        
        // Debug: Check hasActiveBooking for each flight
        allFlights.forEach(flight => {
            console.log(`[FLIGHT ${flight.id}] ${flight.flightNumber}: hasActiveBooking = ${flight.hasActiveBooking}`);
        });

        // Normalize flights: compute departureUtc from flightDate + departureTime + departureUtcOffset
        allFlights = allFlights.map(flight => {
            if (!flight.departureUtc && flight.flightDate && flight.schedule?.departureTime && flight.departureUtcOffset !== null && flight.departureUtcOffset !== undefined) {
                // flightDate: "2026-08-22"
                // departureTime: "20:00"
                // departureUtcOffset: 4 (hours from UTC)
                
                // Combine date and time: "2026-08-22T20:00:00"
                const localDateTime = `${flight.flightDate}T${flight.schedule.departureTime}:00`;
                
                // Parse as local time
                const localDate = new Date(localDateTime);
                
                // Convert to UTC by subtracting the offset
                // If offset is +4, we subtract 4 hours to get UTC
                const utcTimestamp = localDate.getTime() - (flight.departureUtcOffset * 60 * 60 * 1000);
                const utcDate = new Date(utcTimestamp);
                
                // Store as ISO string
                flight.departureUtc = utcDate.toISOString();
                
                console.log(`[Flight ${flight.flightNumber}] Computed departureUtc: ${flight.departureUtc} from ${localDateTime} offset ${flight.departureUtcOffset}`);
            }
            return flight;
        });

        // Apply initial filtering and sorting
        applyFilters();

    } catch (error) {
        console.error("Error loading flights:", error);
        flightResults.innerHTML = `
            <div class="error-state">
                <p>Network error. Please check your connection and try again.</p>
            </div>
        `;
        flightCount.textContent = "0";
    }
}

/* =========================
   UPDATE BOOKING SUMMARY
========================= */
function updateBookingSummary() {
    const t = window.translations;
    if (!t) return;

    document.getElementById("summaryFrom").textContent = 
        getAirportDisplay(bookingData.departure.code);
    
    document.getElementById("summaryTo").textContent = 
        getAirportDisplay(bookingData.destination.code);
    
    document.getElementById("summaryTripType").textContent = 
        bookingData.tripType === "round-trip" 
            ? t.flight_booking_round_trip 
            : t.flight_booking_one_way;
    
    document.getElementById("summaryDeparture").textContent = 
        bookingData.departureDate;
    
    const isRoundTrip = bookingData.tripType === "round-trip";
    const returnItem  = document.getElementById("summaryReturnItem");
    if (returnItem) returnItem.style.display = isRoundTrip ? "" : "none";
    if (isRoundTrip) {
        document.getElementById("summaryReturn").textContent =
            bookingData.returnDate || "—";
    }
    
    document.getElementById("summaryPassengers").textContent = 
        bookingData.passengers;

    const classMap = {
        "Economy": t.flight_booking_economy,
        "PremiumEconomy": t.flight_booking_premium_economy,
        "Business": t.flight_booking_business,
        "First": t.flight_booking_first_class
    };
    
    document.getElementById("summaryClass").textContent = 
        classMap[bookingData.travelClass] || bookingData.travelClass;
}

/* =========================
   AIRPORT DISPLAY
========================= */
function getAirportDisplay(code) {
    if (!code) return "N/A";
    
    const airport = airports.find(a => a.code === code);
    if (airport) {
        return `${airport.city} (${airport.code})`;
    }
    return code;
}

/* =========================
   APPLY FILTERS
========================= */
function applyFilters() {
    // Start with all flights (already filtered by API)
    displayedFlights = [...allFlights];
    
    console.log('[applyFilters] Starting with allFlights.length:', allFlights.length);

    // ═══════════════════════════════════════════════════════════════════
    // 4-HOUR RULE: Filter out flights departing in less than 4 hours
    // ═══════════════════════════════════════════════════════════════════
    // Only check outbound departure UTC time (regardless of One Way / Round Trip)
    // Return flight time is NOT considered for this filter
    const nowUtc = new Date(); // Current UTC time
    
    console.log('[applyFilters] Current UTC time:', nowUtc.toISOString());
    
    displayedFlights = displayedFlights.filter(flight => {
        // Get outbound departure UTC instant
        // departureUtc should be an ISO 8601 string from backend (e.g., "2026-08-21T12:00:00Z")
        if (!flight.departureUtc) {
            // If departureUtc is missing, exclude the flight to be safe
            console.log('[applyFilters] Flight excluded: missing departureUtc', flight.flightNumber);
            return false;
        }
        
        const departureUtc = new Date(flight.departureUtc);
        
        // Calculate time difference in milliseconds
        const timeDiffMs = departureUtc - nowUtc;
        
        // Convert to hours
        const timeDiffHours = timeDiffMs / (1000 * 60 * 60);
        
        console.log(`[applyFilters] Flight ${flight.flightNumber}: departureUtc=${flight.departureUtc}, timeDiffHours=${timeDiffHours.toFixed(2)}, pass=${timeDiffHours >= 4}`);
        
        // Show flight only if >= 4 hours remaining
        // Exactly 4 hours → show
        // 3 hours 59 minutes → hide
        return timeDiffHours >= 4;
    });
    
    console.log('[applyFilters] After 4-hour filter: displayedFlights.length:', displayedFlights.length);

    // Apply stops filter if selected
    const stopsValue = filterStops ? filterStops.value : "all";
    
    if (stopsValue === "direct") {
        displayedFlights = displayedFlights.filter(f => (f.stops ?? 0) === 0);
    } else if (stopsValue === "one-stop") {
        displayedFlights = displayedFlights.filter(f => f.stops === 1);
    }

    // Apply sorting
    applySorting();
}

/* =========================
   APPLY SORTING
========================= */
function applySorting() {
    const cabinClass = bookingData.travelClass;
    const sortValue = sortSelect ? sortSelect.value : "recommended";

    switch (sortValue) {
        case "price-low":
            displayedFlights.sort((a, b) => {
                const priceA = FlightService.getFlightPrice(a, cabinClass);
                const priceB = FlightService.getFlightPrice(b, cabinClass);
                return priceA - priceB;
            });
            break;

        case "price-high":
            displayedFlights.sort((a, b) => {
                const priceA = FlightService.getFlightPrice(a, cabinClass);
                const priceB = FlightService.getFlightPrice(b, cabinClass);
                return priceB - priceA;
            });
            break;

        case "departure":
            displayedFlights.sort((a, b) =>
                (a.schedule?.departureTime || "").localeCompare(b.schedule?.departureTime || "")
            );
            break;

        case "duration":
            displayedFlights.sort((a, b) =>
                (a.schedule?.durationMinutes || 0) - (b.schedule?.durationMinutes || 0)
            );
            break;

        default: // recommended
            // Keep API order (already optimized)
            break;
    }

    renderFlights();
}

/* =========================
   RENDER FLIGHTS
   ─────────────────────────────────────────────────────────────────────
   Card layout per spec:

   ONE WAY:
     Route header
     Airline / Flight number
     ── DEPARTURE FLIGHT ──
       Departure: Airport · Date · Time (UTC)
       Arrival:   Airport · Date · Time (UTC)
     Aircraft · Duration · Stops · Cabin · Price · [Select]

   ROUND TRIP:
     Route header
     Airline / Flight number
     ── DEPARTURE FLIGHT ──
       Departure: Airport · Date · Time (UTC)
       Arrival:   Airport · Date · Time (UTC)
     ── RETURN FLIGHT ──
       Departure: Airport · Date · Time (UTC)
       Arrival:   Airport · Date · Time (UTC)
     Aircraft · Duration · Stops · Cabin · Price · [Select]
========================= */
function renderFlights() {
    flightResults.innerHTML = "";
    const t = window.translations;

    console.log('[renderFlights] displayedFlights.length:', displayedFlights?.length);
    console.log('[renderFlights] displayedFlights:', displayedFlights);

    if (!displayedFlights || displayedFlights.length === 0) {
        flightResults.innerHTML = `
            <div class="no-flights">
                <p>${t?.flight_results_no_flights || "No flights found matching your criteria."}</p>
            </div>
        `;
        flightCount.textContent = "0";
        return;
    }

    const cabinClass = bookingData.travelClass;
    const passengers = parseInt(bookingData.passengers) || 1;

    // ── UTC offset label helper ─────────────────────────────────────
    // Returns " (UTC+4)" appended inline with the time value.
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

    // ── Build one Departure+Arrival block ───────────────────────────
    // Used for both the outbound and the return section.
    const buildLegHtml = (depAirport, depDate, depTime, depOffset, depTzId,
                          arrAirport, arrDate, arrTime, arrOffset, arrTzId) => `
        <div class="flight-leg">
            <div class="flight-leg-row">
                <span class="leg-label">${t?.flight_card_dep_heading || "Departure"}</span>
                <span class="leg-airport">${getAirportDisplay(depAirport)}</span>
                <span class="leg-date">${depDate}</span>
                <span class="leg-time">${depTime}${fmtUtc(depOffset, depTzId)}</span>
            </div>
            <div class="flight-leg-row">
                <span class="leg-label">${t?.flight_card_arr_heading || "Arrival"}</span>
                <span class="leg-airport">${getAirportDisplay(arrAirport)}</span>
                <span class="leg-date">${arrDate}</span>
                <span class="leg-time">${arrTime}${fmtUtc(arrOffset, arrTzId)}</span>
            </div>
        </div>
    `;

    displayedFlights.forEach(flight => {
        // ── Price ──────────────────────────────────────────────────
        const basePrice      = FlightService.getFlightPrice(flight, cabinClass);
        const totalBasePrice = basePrice * passengers;
        const priceDisplay   = window.CurrencyService
            ? CurrencyService.formatTotal(basePrice, passengers)
            : { unit: `$${basePrice.toFixed(2)}`, total: `$${totalBasePrice.toFixed(2)}` };

        // ── Route labels ───────────────────────────────────────────
        const fromCode  = flight.route?.from || "";
        const toCode    = flight.route?.to   || "";
        const fromLabel = getAirportDisplay(fromCode);
        const toLabel   = getAirportDisplay(toCode);

        const isRoundTrip  = !!flight.returnLeg;
        const routeArrow   = isRoundTrip ? " ↔ " : " → ";

        // ── Outbound schedule ──────────────────────────────────────
        const depTime     = flight.schedule?.departureTime || "";
        const arrTime     = flight.schedule?.arrivalTime   || "";
        const arrDate     = flight.arrivalDate || flight.flightDate;
        const durationText = FlightService.formatDuration(flight.schedule?.durationMinutes || 0);

        // ── Stops / cabin ──────────────────────────────────────────
        const stops     = flight.stops ?? 0;
        const stopsText = stops === 0
            ? (t?.flight_results_direct || "Direct")
            : `${stops} ${t?.flight_results_stop || "stop"}`;

        const classMap = {
            "Economy":         t?.flight_booking_economy         || "Economy",
            "PremiumEconomy": t?.flight_booking_premium_economy || "Premium Economy",
            "Business":        t?.flight_booking_business        || "Business",
            "First":           t?.flight_booking_first_class     || "First Class"
        };

        // ── Outbound leg HTML ──────────────────────────────────────
        const outboundHtml = buildLegHtml(
            fromCode, flight.flightDate, depTime,
            flight.departureUtcOffset, flight.departureTimeZoneId,
            toCode, arrDate, arrTime,
            flight.arrivalUtcOffset, flight.arrivalTimeZoneId
        );

        // ── Return leg HTML (round-trip only) ──────────────────────
        let returnLegHtml = "";
        if (isRoundTrip) {
            const r = flight.returnLeg;
            const rArrDate = r.arrivalDate || r.flightDate;
            returnLegHtml = `
                <div class="flight-section-divider"></div>
                <div class="flight-section-heading">
                    ${(t?.flight_results_return_flight || "Return Flight").toLocaleUpperCase(localStorage.getItem("lang") === "az" ? "az-AZ" : localStorage.getItem("lang") === "tr" ? "tr-TR" : "en")}
                </div>
                ${buildLegHtml(
                    r.from, r.flightDate, r.departureTime,
                    r.departureUtcOffset, r.departureTimeZoneId,
                    r.to, rArrDate, r.arrivalTime,
                    r.arrivalUtcOffset, r.arrivalTimeZoneId
                )}
            `;
        }

        flightResults.innerHTML += `
            <div class="flight-card">
                <div class="flight-info">

                    <div class="flight-route">
                        ${fromLabel}${routeArrow}${toLabel}
                    </div>

                    <div class="flight-meta">
                        <span>
                            <strong>${t?.flight_results_airline || "Airline"}:</strong>
                            ${flight.airline}
                        </span>
                        <span>
                            <strong>${t?.flight_results_flight || "Flight"}:</strong>
                            ${flight.flightNumber}
                        </span>
                    </div>

                    <div class="flight-section-heading">
                        ${(t?.flight_results_departure_flight || "Departure Flight").toLocaleUpperCase(localStorage.getItem("lang") === "az" ? "az-AZ" : localStorage.getItem("lang") === "tr" ? "tr-TR" : "en")}
                    </div>
                    ${outboundHtml}

                    ${returnLegHtml}

                    <div class="flight-details">
                        ${flight.aircraft ? `
                        <span>
                            <strong>${t?.flight_results_aircraft || "Aircraft"}:</strong>
                            ${flight.aircraft}
                        </span>` : ""}
                        ${flight.schedule?.durationMinutes ? `
                        <span>
                            <strong>${t?.flight_results_duration || "Duration"}:</strong>
                            ${durationText}
                        </span>` : ""}
                        <span>
                            <strong>${t?.flight_results_stops_label || "Stops"}:</strong>
                            ${stopsText}
                        </span>
                        <span>
                            <strong>${t?.flight_results_cabin_class || "Cabin Class"}:</strong>
                            ${classMap[cabinClass] || cabinClass}
                        </span>
                    </div>
                </div>

                <div class="flight-price">
                    <h3 class="price-total" data-base-price="${basePrice}" data-passengers="${passengers}">
                        ${priceDisplay.total}
                    </h3>
                    <p class="price-per-pax">
                        ${passengers} ${t?.flight_results_passenger_multiplier || "×"}
                        <span class="price-unit">${priceDisplay.unit}</span>
                    </p>
                    <button class="select-flight" data-id="${flight.id}" data-has-active-booking="${flight.hasActiveBooking === true ? 'true' : 'false'}">
                        ${t?.flight_results_select_flight || "Select Flight"}
                    </button>
                    <div class="active-reservation-warning" data-lang="flight_booking_active_reservation_warning" style="display:none;color:#e63946;font-size:14px;font-weight:600;margin-top:8px;text-align:center;">
                        ${t?.flight_booking_active_reservation_warning || "You already have a reservation for this flight."}
                    </div>
                </div>
            </div>
        `;
    });

    flightCount.textContent = displayedFlights.length;
}

/* =========================
   SELECT FLIGHT
========================= */
document.addEventListener("click", async (e) => {
    if (!e.target.classList.contains("select-flight")) return;

    const flightId = Number(e.target.dataset.id);
    const selectedFlight = allFlights.find(f => f.id === flightId);

    if (!selectedFlight) {
        alert("Flight not found. Please try again.");
        return;
    }

    console.log(`[SELECT FLIGHT] Flight ${flightId} clicked`);
    console.log(`[SELECT FLIGHT] selectedFlight.hasActiveBooking = ${selectedFlight.hasActiveBooking}`);
    console.log(`[SELECT FLIGHT] button data-has-active-booking = ${e.target.dataset.hasActiveBooking}`);

    // Check if user has active reservation for this flight
    const hasActiveBooking = e.target.dataset.hasActiveBooking === "true";
    
    console.log(`[SELECT FLIGHT] Final hasActiveBooking check = ${hasActiveBooking}`);
    
    if (hasActiveBooking) {
        console.log(`[SELECT FLIGHT] BLOCKING - User has active booking for flight ${flightId}`);
        // Show warning below the card instead of blocking
        const cardEl = e.target.closest(".flight-card");
        const warningEl = cardEl?.querySelector(".active-reservation-warning");
        
        if (warningEl) {
            warningEl.style.display = "block";
            
            // Scroll warning into view smoothly
            warningEl.scrollIntoView({ behavior: "smooth", block: "nearest" });
            
            // Hide warning after 5 seconds
            setTimeout(() => {
                warningEl.style.display = "none";
            }, 5000);
        }
        
        return; // Do not proceed with booking
    }

    console.log(`[SELECT FLIGHT] PROCEEDING with booking flow`);
    const passengers  = parseInt(bookingData.passengers) || 1;
    const cabinClass  = bookingData.travelClass || "Economy";
    const basePrice   = FlightService.getFlightPrice(selectedFlight, cabinClass);

    // ── Build canonical selectedBooking ───────────────────────────────
    const priceSnapshot = window.CurrencyService
        ? CurrencyService.buildPriceSnapshot(basePrice)
        : { basePrice, baseCurrency: "USD", selectedCurrency: "USD",
            displayPrice: basePrice, displayCurrency: "USD" };

    const selectedBooking = {
        // ── Flight identity ────────────────────────────────────────
        flightId:     selectedFlight.id,
        flightNumber: selectedFlight.flightNumber,
        airline:      selectedFlight.airline,
        flightDate:   selectedFlight.flightDate,
        arrivalDate:  selectedFlight.arrivalDate  || selectedFlight.flightDate,

        // ── Route ──────────────────────────────────────────────────
        departureAirport: selectedFlight.route?.from || "",
        arrivalAirport:   selectedFlight.route?.to   || "",

        // ── Timezone (from airport data included in FlightResponse) ─
        departureUtcOffset:  selectedFlight.departureUtcOffset  ?? null,
        arrivalUtcOffset:    selectedFlight.arrivalUtcOffset    ?? null,
        departureTimeZoneId: selectedFlight.departureTimeZoneId ?? null,
        arrivalTimeZoneId:   selectedFlight.arrivalTimeZoneId   ?? null,

        // ── Return date (from search criteria) ─────────────────────
        returnDate: (bookingData.tripType === "round-trip")
            ? (bookingData.returnDate || null)
            : null,

        // ── Return flight leg (from returnLeg on Flight row) ────────
        // null for one-way; fully populated for round-trip.
        returnFlight: selectedFlight.returnLeg
            ? {
                flightNumber:        selectedFlight.flightNumber, // same flight number
                departureAirport:    selectedFlight.returnLeg.from,
                arrivalAirport:      selectedFlight.returnLeg.to,
                flightDate:          selectedFlight.returnLeg.flightDate,
                arrivalDate:         selectedFlight.returnLeg.arrivalDate || selectedFlight.returnLeg.flightDate,
                departureTime:       selectedFlight.returnLeg.departureTime,
                arrivalTime:         selectedFlight.returnLeg.arrivalTime,
                durationMinutes:     selectedFlight.returnLeg.durationMinutes,
                departureUtcOffset:  selectedFlight.returnLeg.departureUtcOffset  ?? null,
                arrivalUtcOffset:    selectedFlight.returnLeg.arrivalUtcOffset    ?? null,
                departureTimeZoneId: selectedFlight.returnLeg.departureTimeZoneId ?? null,
                arrivalTimeZoneId:   selectedFlight.returnLeg.arrivalTimeZoneId   ?? null,
                aircraftName:        selectedFlight.aircraft || "",
                stops:               0,
                cabinClass:          bookingData.travelClass || "Economy"
              }
            : null,

        // ── Schedule ───────────────────────────────────────────────
        departureTime:   selectedFlight.schedule?.departureTime   || "",
        arrivalTime:     selectedFlight.schedule?.arrivalTime     || "",
        durationMinutes: selectedFlight.schedule?.durationMinutes || 0,

        // ── Aircraft ───────────────────────────────────────────────
        aircraftId:   null,
        aircraftName: selectedFlight.aircraft || "",

        // ── Booking intent ─────────────────────────────────────────
        cabinClass: cabinClass,
        passengers: passengers,
        tripType:   bookingData.tripType || "one-way",

        // ── Price (USD base — NEVER overwrite with converted value) ─
        basePrice:       priceSnapshot.basePrice,
        baseCurrency:    priceSnapshot.baseCurrency,
        price:           priceSnapshot.basePrice,
        currency:        priceSnapshot.baseCurrency,
        selectedCurrency: priceSnapshot.selectedCurrency,
        displayPrice:     priceSnapshot.displayPrice,
        prices:          selectedFlight.prices || {},

        // ── Seat selection (populated by seat_selection.js) ────────
        selectedSeats: []
    };

    // ── DESTROY PREVIOUS BOOKING SESSION ─────────────────────────────
    // "Select Flight" always means: start completely fresh.
    // Always release all holds and reservations regardless of whether
    // the flight or cabin changed.  No session reuse, no comparisons.
    const prevBooking = JSON.parse(localStorage.getItem("selectedBooking") || "null");
    if (prevBooking?.flightId) {
        const prevCabin = prevBooking.cabinClass || "Economy";
        const RELEASE_TIMEOUT_MS = 5000;

        // Release individual seat holds
        if (prevBooking.selectedSeats?.length > 0) {
            const releaseWithTimeout = (code) =>
                Promise.race([
                    apiFetch(
                        `/seats/flight/${prevBooking.flightId}/hold/${encodeURIComponent(code)}` +
                        `?cabinClass=${encodeURIComponent(prevCabin)}`,
                        { method: "DELETE" }
                    ).catch(() => null),
                    new Promise(resolve =>
                        setTimeout(() => resolve(null), RELEASE_TIMEOUT_MS)
                    )
                ]);

            const results = await Promise.allSettled(
                prevBooking.selectedSeats.map(code => releaseWithTimeout(code))
            );

            const anyFailed = results.some(r => r.status === "rejected" || r.value === null);
            if (anyFailed) {
                const t = window.translations;
                console.warn(
                    t?.flight_results_hold_release_warning ||
                    "Some seat hold release requests could not be completed in time. They will expire automatically."
                );
            }
        }

        // Release passenger-count reservation
        apiFetch(
            `/seats/flight/${prevBooking.flightId}/passenger-reservation` +
            `?cabinClass=${encodeURIComponent(prevCabin)}`,
            { method: "DELETE" }
        ).catch(() => null);
    }

    // Clear extras — new session starts clean
    selectedBooking.extras          = null;
    selectedBooking.extrasBaseTotal = 0;

    // ── AUTHENTICATION CHECKPOINT ──────────────────────────────────────
    // Use Auth from api.js: checks both token presence and expiry
    const isAuthenticated = window.Auth
        ? (window.Auth.isLoggedIn() && !window.Auth.isTokenExpired())
        : (!!localStorage.getItem("access_token") && (() => {
            const exp = localStorage.getItem("token_expires");
            return exp ? new Date(exp) > new Date() : false;
          })());

    if (!isAuthenticated) {
        // Save booking data temporarily for restoration after login
        localStorage.setItem("pendingBooking", JSON.stringify(selectedBooking));

        // Redirect to login, passing seat selection as the return destination
        const returnUrl = encodeURIComponent("../services/seat_selection.html");
        window.location.href = "../auth/login.html?returnUrl=" + returnUrl;
        return;
    }

    // ── CAPACITY CHECK (passenger-reservation based) ──────────────────
    // Ask the backend how many passengers can still enter this cabin.
    // Uses the new remaining-capacity endpoint which counts from
    // CabinPassengerReservations, not from pending seat holds.
    // This matches the gate in seat_selection.js exactly.
    const btn = e.target;
    const origBtnText = btn.textContent;
    btn.disabled = true;
    btn.textContent = "…";

    const cardEl = btn.closest(".flight-card");
    const existingErr = cardEl?.querySelector(".availability-error");
    if (existingErr) existingErr.remove();

    try {
        const capRes = await apiFetch(
            `/seats/flight/${selectedFlight.id}/remaining-capacity` +
            `?cabinClass=${encodeURIComponent(cabinClass)}`
        );

        if (capRes && capRes.ok) {
            const capData  = await capRes.json();
            const remaining = capData.remainingCapacity ?? 0;

            if (remaining < passengers) {
                const errEl = document.createElement("p");
                errEl.className = "availability-error";
                errEl.style.cssText =
                    "color:#e63946;font-size:13px;font-weight:600;margin:6px 0 0;";
                const t = window.translations;
                const cabinMap = {
                    "Economy":         t?.flight_booking_economy         || "Economy",
                    "PremiumEconomy": t?.flight_booking_premium_economy || "Premium Economy",
                    "Business":        t?.flight_booking_business        || "Business",
                    "First":           t?.flight_booking_first_class     || "First Class"
                };
                const cabinLabel = cabinMap[cabinClass] || cabinClass;
                const tplKey = t?.flight_results_capacity_exceeded
                    || "Only {available} seat(s) remaining in {cabin}. Please reduce passenger count or choose another cabin.";
                errEl.textContent = tplKey
                    .replace("{available}", remaining)
                    .replace("{cabin}",     cabinLabel)
                    .replace("{passengers}", passengers);
                cardEl?.querySelector(".flight-price")?.appendChild(errEl);
                btn.disabled = false;
                btn.textContent = origBtnText;
                return;
            }
        }
        // Capacity check passed (or API unreachable — allow through)
    } catch {
        // Network error — allow through rather than blocking
    } finally {
        btn.disabled = false;
        btn.textContent = origBtnText;
    }

    // User is authenticated and enough seats exist — proceed to seat selection.
    // Mark this booking as having an active seat session so the Forward button
    // appears if the user returns to Flight Booking.
    selectedBooking.seatSessionActive = true;
    localStorage.setItem("selectedBooking", JSON.stringify(selectedBooking));

    // Stop the previous session timer (if any) and clear the activity timestamp.
    // seat_selection.js will call BookingSession.start() which initialises a
    // fresh timestamp, so the new session starts with a full 5-minute window.
    if (window.BookingSession) BookingSession.stop();

    // Show the forward button immediately (user now has an active session)
    if (forwardButton) forwardButton.style.display = "";

    window.location.href = "../services/seat_selection.html";
});

/* =========================
   FILTER EVENTS
========================= */
if (filterStops) {
    filterStops.addEventListener("change", applyFilters);
}

if (sortSelect) {
    sortSelect.addEventListener("change", applySorting);
}

/* =========================
   MODIFY SEARCH
   ─────────────────────────────────────────────────────────────────────
   "Modify Search" means the user wants to abandon the current booking
   and start a new search.  This is treated identically to "Select Flight":
   all temporary seat locks and reservations are immediately released before
   navigating back to the home/search page.
========================= */
/* =========================
   MODIFY SEARCH
   ─────────────────────────────────────────────────────────────────────
   "Modify Search" means the user wants to abandon the current booking
   and edit the existing search criteria.
   Release all seat locks and reservations immediately, then navigate
   to the Home page so the user can edit the search form.
   bookingData is kept in sessionStorage so the form re-fills exactly
   as the user left it — departure, arrival, dates, passengers, cabin.
========================= */
const modifyButton = document.getElementById("modifySearch");

if (modifyButton) {
    modifyButton.addEventListener("click", async () => {
        // Destroy the current booking session immediately — same cleanup
        // as the Flight Booking Back button and the inactivity timeout.
        const stored = JSON.parse(localStorage.getItem("selectedBooking") || "null");
        if (stored?.flightId) {
            const cabin = stored.cabinClass || "Economy";
            const seats = stored.selectedSeats || [];

            // Release seat holds (fire-and-forget — SignalR broadcasts Yellow→Gray)
            seats.forEach(code => {
                apiFetch(
                    `/seats/flight/${stored.flightId}/hold/${encodeURIComponent(code)}` +
                    `?cabinClass=${encodeURIComponent(cabin)}`,
                    { method: "DELETE" }
                ).catch(() => null);
            });

            // Release passenger / cabin capacity reservation
            apiFetch(
                `/seats/flight/${stored.flightId}/passenger-reservation` +
                `?cabinClass=${encodeURIComponent(cabin)}`,
                { method: "DELETE" }
            ).catch(() => null);

            // Clear all booking data from localStorage
            localStorage.removeItem("selectedBooking");

            // Stop the inactivity timer
            if (window.BookingSession) BookingSession.stop();
        }

        // Hide the forward button — there is no longer an active session to continue
        if (forwardButton) forwardButton.style.display = "none";

        // Navigate to Home so the user can edit the existing search.
        // bookingData in sessionStorage is kept intact — the Home page
        // reads it back and pre-fills the form exactly as the user left it.
        // #flight-booking scrolls the search section into view immediately.
        window.location.href = "../home/home.html#flight-booking";
    });
}

/* =========================
   EXPOSE FOR LANGUAGE UPDATES
========================= */
window.updateBookingSummary = updateBookingSummary;
window.renderFlights = renderFlights;
window.loadBookingAirports = loadAirports;
