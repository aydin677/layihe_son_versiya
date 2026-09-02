/* =========================
   FLIGHT BOOKING - HOME PAGE
   With full validation and API integration
========================= */

document.addEventListener("DOMContentLoaded", async () => {

    const form = document.querySelector(".flight-booking-form");
    if (!form) return;

    // Form elements
    const tripType = document.getElementById("trip-type");
    const departureCity = document.getElementById("departure-city");
    const destinationCity = document.getElementById("destination-city");
    const departureDate = document.getElementById("departure-date");
    const returnDate = document.getElementById("return-date");
    const passengers = document.getElementById("passengers");
    const travelClass = document.getElementById("travel-class");

    let airports = [];

    /* =========================
       LOAD AIRPORTS FROM API
    ========================= */
    async function loadAirports() {
        try {
            // Use AirportService to load airports from API
            airports = await AirportService.getAllAirports();
            
            if (!airports || airports.length === 0) {
                console.error("No airports loaded from API");
                return;
            }

            console.log(`Loaded ${airports.length} airports from API`);

            // Save to sessionStorage for other pages
            sessionStorage.setItem("airports", JSON.stringify(airports));

            // Populate dropdowns
            populateAirports(departureCity, "flight_booking_from_placeholder");
            populateAirports(destinationCity, "flight_booking_to_placeholder");

        } catch (error) {
            console.error("Failed to load airports:", error);
            // Show error to user
            alert("Failed to load airports. Please refresh the page.");
        }
    }

    /* =========================
       POPULATE AIRPORT DROPDOWNS
    ========================= */
    function populateAirports(selectElement, placeholderKey) {
        const previousValue = selectElement.value;
        selectElement.innerHTML = "";

        // Add placeholder option
        const placeholder = document.createElement("option");
        placeholder.value = "";
        placeholder.disabled = true;
        placeholder.selected = true;
        placeholder.hidden = true;
        placeholder.setAttribute("data-lang", placeholderKey);
        placeholder.textContent = window.translations?.[placeholderKey] || "";
        selectElement.appendChild(placeholder);

        // Add airport options
        airports.forEach(airport => {
            const option = document.createElement("option");
            option.value = airport.code;
            // Format: City - Airport Name (CODE)
            option.textContent = `${airport.city} - ${airport.name} (${airport.code})`;
            selectElement.appendChild(option);
        });

        // Restore previous value if exists
        if (previousValue) {
            selectElement.value = previousValue;
        }
    }

    // Load airports on page load
    await loadAirports();

    // ── Restore previous search values after Back / Modify Search ─────
    // bookingData is written to sessionStorage on every "Find Flights"
    // submission and intentionally preserved by flight_booking.js when
    // the user navigates back.  Re-apply it here so the form looks exactly
    // as the user left it before clicking "Find Flights".
    //
    // Only the search form fields are restored — seat locks, extras,
    // checkout data, and the booking session are separate concerns and
    // are NOT touched here.
    (function restoreSearchForm() {
        let saved;
        try {
            saved = JSON.parse(sessionStorage.getItem("bookingData") || "null");
        } catch {
            return;
        }
        if (!saved) return;

        // Trip type (round-trip / one-way) — restore before dates so
        // updateReturnDateConstraints() below sees the correct value.
        if (saved.tripType && tripType) {
            tripType.value = saved.tripType;
        }

        // Airports — populateAirports() has already built the <option> list
        // so setting .value here is enough to select the right entry.
        if (saved.departure?.code && departureCity) {
            departureCity.value = saved.departure.code;
        }
        if (saved.destination?.code && destinationCity) {
            destinationCity.value = saved.destination.code;
        }

        // Dates
        if (saved.departureDate && departureDate) {
            departureDate.value = saved.departureDate;
        }
        if (saved.returnDate && returnDate) {
            returnDate.value = saved.returnDate;
        }

        // Passengers (numeric select 1–9)
        if (saved.passengers && passengers) {
            passengers.value = String(saved.passengers);
        }

        // Cabin class
        if (saved.travelClass && travelClass) {
            travelClass.value = saved.travelClass;
        }

        // Re-run constraint helpers so the return-date field is enabled /
        // disabled correctly for the restored trip type + departure date,
        // and cross-airport disable logic is applied.
        updateReturnDateConstraints();
        updateCityOptions();
    })();

    // Make loadAirports available globally for language switching
    window.loadBookingAirports = loadAirports;

    /* =========================
       GET TODAY'S DATE (LOCAL TIMEZONE)
    ========================= */
    function getTodayLocalDate() {
        const now = new Date();
        const year = now.getFullYear();
        const month = String(now.getMonth() + 1).padStart(2, '0');
        const day = String(now.getDate()).padStart(2, '0');
        return `${year}-${month}-${day}`;
    }

    /* =========================
       INITIALIZE DATE CONSTRAINTS
    ========================= */
    function initializeDateConstraints() {
        const today = getTodayLocalDate();
        
        // Set minimum departure date to today
        departureDate.min = today;
        
        // Disable return date initially if one-way
        if (tripType.value === "one-way") {
            returnDate.disabled = true;
            returnDate.value = "";
        }
    }

    initializeDateConstraints();

    /* =========================
       VALIDATE SAME AIRPORT SELECTION
    ========================= */
    function validateSameAirport() {
        const from = departureCity.value;
        const to = destinationCity.value;

        if (from && to && from === to) {
            alert(window.translations?.flight_booking_same_airport_error || 
                  "Departure and arrival airports cannot be the same.");
            destinationCity.value = "";
            destinationCity.focus();
            return false;
        }
        return true;
    }

    /* =========================
       VALIDATE PAST DATE
    ========================= */
    function validatePastDate(dateValue) {
        if (!dateValue) return true;

        const selectedDate = new Date(dateValue + 'T00:00:00');
        const today = new Date();
        today.setHours(0, 0, 0, 0);

        if (selectedDate < today) {
            alert(window.translations?.flight_booking_past_date_error || 
                  "Departure date cannot be in the past.");
            departureDate.value = "";
            departureDate.focus();
            return false;
        }
        return true;
    }

    /* =========================
       VALIDATE RETURN DATE
    ========================= */
    function validateReturnDate(silent = false) {
        const departure = departureDate.value;
        const returning = returnDate.value;

        if (!returning || !departure) return true;

        const depDate = new Date(departure + 'T00:00:00');
        const retDate = new Date(returning + 'T00:00:00');

        // Return date must be strictly after departure date (not same day)
        if (retDate <= depDate) {
            if (!silent) {
                alert(window.translations?.flight_booking_return_after_departure_error || 
                      "Return date must be at least one day after departure date.");
            }
            returnDate.value = "";
            if (!silent) returnDate.focus();
            return false;
        }
        return true;
    }

    /* =========================
       UPDATE CITY OPTIONS (DISABLE SAME SELECTION)
    ========================= */
    function updateCityOptions() {
        const selectedDeparture = departureCity.value;
        const selectedDestination = destinationCity.value;

        // Disable matching options in destination dropdown
        Array.from(destinationCity.options).forEach(option => {
            if (!option.value) return;
            option.disabled = option.value === selectedDeparture;
        });

        // Disable matching options in departure dropdown
        Array.from(departureCity.options).forEach(option => {
            if (!option.value) return;
            option.disabled = option.value === selectedDestination;
        });
    }

    /* =========================
       UPDATE RETURN DATE CONSTRAINTS
    ========================= */
    function updateReturnDateConstraints() {
        const departure = departureDate.value;

        if (tripType.value === "round-trip") {
            if (departure) {
                // Set return date minimum to departure date + 1 day (strictly after departure)
                const depDate = new Date(departure + 'T00:00:00');
                const minReturnDate = new Date(depDate);
                minReturnDate.setDate(depDate.getDate() + 1);
                
                // Format with local date parts; toISOString() may shift the
                // calendar day in positive UTC offsets.
                const minReturnDateString = `${minReturnDate.getFullYear()}-${String(minReturnDate.getMonth() + 1).padStart(2, '0')}-${String(minReturnDate.getDate()).padStart(2, '0')}`;
                returnDate.min = minReturnDateString;
                returnDate.disabled = false;

                // Clear return date if it's now invalid (same day or before departure)
                if (returnDate.value && returnDate.value < minReturnDateString) {
                    returnDate.value = "";
                }
            } else {
                // If no departure date, disable return date
                returnDate.disabled = true;
                returnDate.value = "";
            }
        } else {
            // One-way trip - always disable return date
            returnDate.disabled = true;
            returnDate.value = "";
        }
    }

    /* =========================
       TRIP TYPE CHANGE
    ========================= */
    tripType.addEventListener("change", () => {
        updateReturnDateConstraints();
    });

    /* =========================
       DEPARTURE CITY CHANGE
    ========================= */
    departureCity.addEventListener("change", () => {
        updateCityOptions();
        validateSameAirport();
    });

    /* =========================
       DESTINATION CITY CHANGE
    ========================= */
    destinationCity.addEventListener("change", () => {
        updateCityOptions();
        validateSameAirport();
    });

    /* =========================
       DEPARTURE DATE CHANGE
    ========================= */
    departureDate.addEventListener("change", () => {
        // Validate past date
        if (!validatePastDate(departureDate.value)) {
            return;
        }

        // Update return date constraints
        updateReturnDateConstraints();
    });

    /* =========================
       RETURN DATE CHANGE
    ========================= */
    returnDate.addEventListener("change", () => {
        validateReturnDate(true);
    });

    // Native date inputs allow typed and pasted values. Clear a completed
    // invalid date immediately, without interrupting manual entry.
    returnDate.addEventListener("input", () => {
        validateReturnDate(true);
    });

    /* =========================
       RETURN DATE CLICK (BEFORE DEPARTURE SELECTED)
    ========================= */
    returnDate.addEventListener("click", (e) => {
        if (!departureDate.value && tripType.value === "round-trip") {
            e.preventDefault();
            alert(window.translations?.flight_booking_select_departure_first || 
                  "Please select a departure date first.");
            departureDate.focus();
        }
    });

    /* =========================
       FORM SUBMISSION
    ========================= */
    form.addEventListener("submit", (event) => {
        event.preventDefault();

        const fromCode = departureCity.value;
        const toCode = destinationCity.value;
        const departure = departureDate.value;
        const returning = returnDate.value;

        // Validation: Departure city
        if (!fromCode) {
            alert(window.translations?.flight_booking_select_departure_city || 
                  "Please select a departure city.");
            departureCity.focus();
            return;
        }

        // Validation: Destination city
        if (!toCode) {
            alert(window.translations?.flight_booking_select_destination_city || 
                  "Please select a destination city.");
            destinationCity.focus();
            return;
        }

        // Validation: Same airport
        if (fromCode === toCode) {
            alert(window.translations?.flight_booking_same_airport_error || 
                  "Departure and arrival airports cannot be the same.");
            destinationCity.focus();
            return;
        }

        // Validation: Departure date
        if (!departure) {
            alert(window.translations?.flight_booking_select_departure_date || 
                  "Please select a departure date.");
            departureDate.focus();
            return;
        }

        // Validation: Past date
        if (!validatePastDate(departure)) {
            return;
        }

        // Validation: Return date (for round-trip)
        if (tripType.value === "round-trip") {
            if (!returning) {
                alert(window.translations?.flight_booking_select_return_date || 
                      "Please select a return date.");
                returnDate.focus();
                return;
            }

            // Validate return date is not before departure
            if (!validateReturnDate()) {
                return;
            }
        }

        // All validations passed - create booking data
        const bookingData = {
            tripType: tripType.value,
            departure: {
                code: fromCode
            },
            destination: {
                code: toCode
            },
            departureDate: departure,
            returnDate: tripType.value === "round-trip" ? returning : null,
            passengers: Number(passengers.value),
            travelClass: travelClass.value
        };

        console.log("BOOKING DATA:", bookingData);

        // Save to sessionStorage
        sessionStorage.setItem("bookingData", JSON.stringify(bookingData));

        // Navigate to flight results page
        window.location.href = "../flight_booking/flight_booking.html";
    });

    /* =========================
       INITIAL SETUP
    ========================= */
    updateReturnDateConstraints();
    updateCityOptions();

});
