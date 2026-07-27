/* =========================
   FLIGHT BOOKING PAGE
   Now uses Backend API instead of flights.json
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
        console.log(`Found ${allFlights.length} flights from API`);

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
    
    document.getElementById("summaryReturn").textContent = 
        bookingData.tripType === "round-trip" 
            ? bookingData.returnDate 
            : "—";
    
    document.getElementById("summaryPassengers").textContent = 
        bookingData.passengers;

    const classMap = {
        "Economy": t.flight_booking_economy,
        "Premium Economy": t.flight_booking_premium_economy,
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
========================= */
function renderFlights() {
    flightResults.innerHTML = "";
    const t = window.translations;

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

    displayedFlights.forEach(flight => {
        // ── Price — read from flight.prices nested object ──────────────
        const basePrice = FlightService.getFlightPrice(flight, cabinClass);
        const totalBasePrice = basePrice * passengers;

        // Use CurrencyService for display if available, otherwise raw USD
        const priceDisplay = window.CurrencyService
            ? CurrencyService.formatTotal(basePrice, passengers)
            : { unit: `$${basePrice.toFixed(2)}`, total: `$${totalBasePrice.toFixed(2)}`, symbol: "$" };

        // ── Route — flight.route.from / flight.route.to ────────────────
        const fromCode   = flight.route?.from || "";
        const toCode     = flight.route?.to   || "";
        const fromLabel  = getAirportDisplay(fromCode);
        const toLabel    = getAirportDisplay(toCode);

        // ── Schedule — flight.schedule.* ───────────────────────────────
        const departureTime   = flight.schedule?.departureTime   || "";
        const arrivalTime     = flight.schedule?.arrivalTime     || "";
        const durationMinutes = flight.schedule?.durationMinutes || 0;
        const durationText    = FlightService.formatDuration(durationMinutes);

        // ── Aircraft — plain string on flight.aircraft ─────────────────
        const aircraftName = flight.aircraft || "";

        // ── Stops ──────────────────────────────────────────────────────
        const stops = flight.stops ?? 0;
        const stopsText = stops === 0
            ? (t?.flight_results_direct || "Direct")
            : `${stops} ${t?.flight_results_stop || "stop"}`;

        // ── Cabin class label ──────────────────────────────────────────
        const classMap = {
            "Economy":         t?.flight_booking_economy         || "Economy",
            "Premium Economy": t?.flight_booking_premium_economy || "Premium Economy",
            "Business":        t?.flight_booking_business        || "Business",
            "First":           t?.flight_booking_first_class     || "First Class"
        };

        // ── Available seats — only show when > 0 ──────────────────────
        const seatsHtml = flight.availableSeats > 0
            ? `<span>
                   <strong>${t?.flight_results_available_seats || "Available Seats"}:</strong>
                   ${flight.availableSeats}
               </span>`
            : "";

        flightResults.innerHTML += `
            <div class="flight-card">
                <div class="flight-info">

                    <div class="flight-route">
                        ${fromLabel} → ${toLabel}
                    </div>

                    <div class="flight-details">
                        <span>
                            <strong>${t?.flight_results_airline || "Airline"}:</strong>
                            ${flight.airline}
                        </span>
                        <span>
                            <strong>${t?.flight_results_flight || "Flight"}:</strong>
                            ${flight.flightNumber}
                        </span>
                        <span>
                            <strong>${t?.flight_results_departure_date || "Departure Date"}:</strong>
                            ${flight.flightDate}
                        </span>
                        ${departureTime ? `
                        <span>
                            <strong>${t?.flight_results_departure_time || "Departure Time"}:</strong>
                            ${departureTime}
                        </span>` : ""}
                        ${arrivalTime ? `
                        <span>
                            <strong>${t?.flight_results_arrival_time || "Arrival Time"}:</strong>
                            ${arrivalTime}
                        </span>` : ""}
                        ${durationMinutes ? `
                        <span>
                            <strong>${t?.flight_results_duration || "Duration"}:</strong>
                            ${durationText}
                        </span>` : ""}
                        ${aircraftName ? `
                        <span>
                            <strong>${t?.flight_results_aircraft || "Aircraft"}:</strong>
                            ${aircraftName}
                        </span>` : ""}
                        <span>
                            <strong>${t?.flight_results_stops_label || "Stops"}:</strong>
                            ${stopsText}
                        </span>
                        <span>
                            <strong>${t?.flight_results_cabin_class || "Cabin Class"}:</strong>
                            ${classMap[cabinClass] || cabinClass}
                        </span>
                        ${seatsHtml}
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
                    <button class="select-flight" data-id="${flight.id}">
                        ${t?.flight_results_select_flight || "Select Flight"}
                    </button>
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

        // ── Route ──────────────────────────────────────────────────
        departureAirport: selectedFlight.route?.from || "",
        arrivalAirport:   selectedFlight.route?.to   || "",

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

    // User is authenticated — proceed to seat selection
    localStorage.setItem("selectedBooking", JSON.stringify(selectedBooking));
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
========================= */
const modifyButton = document.getElementById("modifySearch");

if (modifyButton) {
    modifyButton.addEventListener("click", () => history.back());
}

/* =========================
   EXPOSE FOR LANGUAGE UPDATES
========================= */
window.updateBookingSummary = updateBookingSummary;
window.renderFlights = renderFlights;
window.loadBookingAirports = loadAirports;
