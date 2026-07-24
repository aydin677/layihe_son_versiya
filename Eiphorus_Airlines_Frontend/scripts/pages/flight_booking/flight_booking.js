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
   BOOKING DATA
========================= */

const bookingData =
    JSON.parse(sessionStorage.getItem("bookingData"));

if (!bookingData) {

    window.location.href =
        "../home/home.html";

}

function updateBookingSummary() {

    const t = window.translations;

    if (!t) return;

    document.getElementById("summaryFrom").textContent =
        getAirportName(bookingData.departure.code);

    document.getElementById("summaryTo").textContent =
        getAirportName(bookingData.destination.code);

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
        classMap[bookingData.travelClass] ||
        bookingData.travelClass;

}

/* =========================
   ELEMENTS
========================= */

const flightResults =
    document.getElementById("flightResults");

const flightCount =
    document.getElementById("flightCount");

const sortSelect =
    document.getElementById("sortFlights");

const filterStops =
    document.getElementById("filterStops");


/* =========================
   DATA
========================= */

let allFlights = [];

let displayedFlights = [];

let airports =
    JSON.parse(
        sessionStorage.getItem("airports")
    ) || [];

async function loadAirports() {

    const lang =
        localStorage.getItem("lang") ||
        "az";

    const response = await fetch(
        `../../data/airports/airports_${lang}.json`
    );

    airports =
        await response.json();

}

/* =========================
   AIRPORT NAME
========================= */

function getAirportName(code) {

    const airport =
        airports.find(
            airport => airport.code === code
        );

    if (!airport)
        return code;

    return `${airport.city} (${airport.code})`;

}

/* =========================
   LOAD FLIGHTS
========================= */

async function loadFlights() {

    try {

        const response =
            await fetch("../../data/flights/flights.json");

        allFlights =
            await response.json();

    }

    catch (error) {

        console.error(error);

    }

}


window.updateBookingSummary = updateBookingSummary;
window.loadBookingAirports = loadAirports;
window.renderFlights = renderFlights;


(async () => {

    await loadAirports();

    updateBookingSummary();

    await loadFlights();

    applyFilters();

})();


/* =========================
   RENDER
========================= */

function renderFlights() {

    flightResults.innerHTML = "";

    const t = window.translations;

    const classMap = {

        "Economy": t.flight_booking_economy,

        "Premium Economy": t.flight_booking_premium_economy,

        "Business": t.flight_booking_business,

        "First": t.flight_booking_first_class

    };

    if (displayedFlights.length === 0) {

        flightResults.innerHTML = `

<div class="no-flights">

    <p>${t.flight_results_no_flights}</p>

</div>

`;

        flightCount.textContent = "0";

        return;

    }

    displayedFlights.forEach(flight => {

        const cabinClass = bookingData.travelClass;

        const selectedPrice = flight.prices[cabinClass];

        const totalPrice =
            selectedPrice * bookingData.passengers;

        const stopsText =
            flight.stops === 0
                ? t.flight_results_direct
                : `${flight.stops} ${t.flight_results_stop}`;

        const hours =
            Math.floor(flight.schedule.durationMinutes / 60);

        const minutes =
            flight.schedule.durationMinutes % 60;

        let durationText = "";

        if (hours > 0)
            durationText += `${hours} ${t.flight_results_hour}`;

        if (minutes > 0)
            durationText += `${hours > 0 ? " " : ""}${minutes} ${t.flight_results_minute}`;

        flightResults.innerHTML += `

<div class="flight-card">

    <div class="flight-info">

        <div class="flight-route">

            ${getAirportName(flight.route.from)}
            →
            ${getAirportName(flight.route.to)}

        </div>

        <div class="flight-details">

            <span>
                <strong>${t.flight_results_airline}:</strong>
                ${flight.airline}
            </span>

            <span>
                <strong>${t.flight_results_flight}:</strong>
                ${flight.flightNumber}
            </span>

            ${bookingData.tripType === "one-way"
                ? `
                <span>
                    <strong>${t.flight_results_departure_date}:</strong>
                    ${bookingData.departureDate}
                </span>

                <span>
                    <strong>${t.flight_results_departure_time}:</strong>
                    ${flight.schedule.departureTime}
                </span>
                `
                : `
                <span>
                    <strong>${t.flight_results_departure_date}:</strong>
                    ${bookingData.departureDate}
                </span>

                <span>
                    <strong>${t.flight_results_departure_time}:</strong>
                    ${flight.schedule.departureTime}
                </span>

                <span>
                    <strong>${t.flight_results_return_date}:</strong>
                    ${bookingData.returnDate}
                </span>

                <span>
                    <strong>${t.flight_results_return_time}:</strong>
                    ${flight.schedule.arrivalTime}
                </span>
                `
            }

            <span>
                <strong>${t.flight_results_duration}:</strong>
                ${durationText}
            </span>

            <span>
                <strong>${t.flight_results_aircraft}:</strong>
                ${flight.aircraft}
            </span>

            <span>
                <strong>${t.flight_results_stops_label}:</strong>
                ${stopsText}
            </span>

            <span>
                <strong>${t.flight_results_cabin_class}:</strong>
                ${classMap[cabinClass]}
            </span>

            <span>
                <strong>${t.flight_results_passenger}:</strong>
                ${bookingData.passengers}
            </span>

        </div>

    </div>

    <div class="flight-price">

        <h3>$${totalPrice}</h3>

        <p>

            ${bookingData.passengers}
            ${t.flight_results_passenger_multiplier}
            $${selectedPrice}

        </p>

        <button
            class="select-flight"
            data-id="${flight.id}">

            ${t.flight_results_select_flight}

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

document.addEventListener("click", e => {

    if (!e.target.classList.contains("select-flight"))
        return;

    // Check authentication
    const token = localStorage.getItem("access_token");
    if (!token) {
        showAuthModal();
        return;
    }

    const id =
        Number(e.target.dataset.id);

    const selectedFlight =
        allFlights.find(
            flight => flight.id === id
        );

    const cabinClass =
        bookingData.travelClass;

    localStorage.setItem(

        "selectedBooking",

        JSON.stringify({

            ...bookingData,

            travelClass: cabinClass,

            flight: selectedFlight,

            selectedPrice:
                selectedFlight.prices[cabinClass],

            totalPrice:
                selectedFlight.prices[cabinClass] *
                bookingData.passengers

        })

    );

    window.location.href =
        "../services/seat_selection.html";

});

/* =========================
   AUTH MODAL
========================= */

function showAuthModal() {
    const modal = document.getElementById("authModal");
    if (!modal) return;
    
    modal.classList.add("show");
    document.body.style.overflow = "hidden";
}

function hideAuthModal() {
    const modal = document.getElementById("authModal");
    if (!modal) return;
    
    modal.classList.remove("show");
    document.body.style.overflow = "";
}

// Modal close button
document.addEventListener("click", e => {
    if (e.target.classList.contains("auth-modal-close")) {
        hideAuthModal();
    }
});

// Click outside to close
document.addEventListener("click", e => {
    if (e.target.id === "authModal" && e.target.classList.contains("show")) {
        hideAuthModal();
    }
});

// Escape key to close
document.addEventListener("keydown", e => {
    if (e.key === "Escape") {
        hideAuthModal();
    }
});

// Sign In button
document.addEventListener("click", e => {
    if (e.target.classList.contains("auth-modal-signin")) {
        // Booking data is already in sessionStorage, will be preserved
        window.location.href = "../auth/login.html";
    }
});

// Register button
document.addEventListener("click", e => {
    if (e.target.classList.contains("auth-modal-register")) {
        // Booking data is already in sessionStorage, will be preserved
        window.location.href = "../auth/register.html";
    }
});


/* =========================
   FILTERS
========================= */

function applyFilters() {

    const departureDate = new Date(bookingData.departureDate);

    const dayMap = [7, 1, 2, 3, 4, 5, 6];
    const dayOfWeek = dayMap[departureDate.getDay()];

    displayedFlights = allFlights.filter(flight => {

        if (flight.status !== "active")
            return false;

        if (flight.route.from !== bookingData.departure.code)
            return false;

        if (flight.route.to !== bookingData.destination.code)
            return false;

        if (!flight.tripType.includes(bookingData.tripType))
            return false;

        /* Flight operation dates */

        if (
            bookingData.departureDate < flight.operation.startDate ||
            bookingData.departureDate > flight.operation.endDate
        )
            return false;

        /* Flight weekday */

        if (
            !flight.operation.daysOfWeek.includes(dayOfWeek)
        )
            return false;

        const cabinClass = bookingData.travelClass;

        if (flight.prices[cabinClass] == null)
            return false;

        /* Stops */

        if (
            filterStops &&
            filterStops.value === "direct" &&
            flight.stops !== 0
        )
            return false;

        if (
            filterStops &&
            filterStops.value === "one-stop" &&
            flight.stops !== 1
        )
            return false;

        return true;

    });

    applySorting();

}


/* =========================
   SORT
========================= */

function applySorting() {

    const cabinClass =
        bookingData.travelClass;

    if (!sortSelect) {

        renderFlights();

        return;

    }

    switch (sortSelect.value) {

        case "price-low":

            displayedFlights.sort(

                (a, b) =>

                    a.prices[cabinClass] -

                    b.prices[cabinClass]

            );

            break;

        case "price-high":

            displayedFlights.sort(

                (a, b) =>

                    b.prices[cabinClass] -

                    a.prices[cabinClass]

            );

            break;

        case "departure":

            displayedFlights.sort(

                (a, b) =>

                    a.schedule.departureTime.localeCompare(
                        b.schedule.departureTime
                    )

            );

            break;

        case "duration":

            displayedFlights.sort(

                (a, b) =>

                    a.schedule.durationMinutes -
                    b.schedule.durationMinutes

            );

            break;

    }

    renderFlights();

}

/* =========================
   EVENTS
========================= */

if (filterStops) {

    filterStops.addEventListener(

        "change",

        applyFilters

    );

}

if (sortSelect) {

    sortSelect.addEventListener(

        "change",

        applySorting

    );

}

/* =========================
   MODIFY SEARCH
========================= */

const modifyButton =
    document.getElementById("modifySearch");

if (modifyButton) {

    modifyButton.addEventListener(

        "click",

        () => history.back()

    );

}