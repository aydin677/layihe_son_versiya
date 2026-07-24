/* =========================
   BACK BUTTON
========================= */

const backButton = document.getElementById("backButton");

if (backButton) {

    backButton.addEventListener("click", (e) => {

        e.preventDefault();
        history.back();

    });

}


/* =========================
   BOOKING
========================= */

const booking =
    JSON.parse(localStorage.getItem("selectedBooking"));

if (!booking) {

    window.location.href =
        "../flight_booking/flight_booking.html";

}

delete booking.selectedSeat;

localStorage.setItem(
    "selectedBooking",
    JSON.stringify(booking)
);

/* =========================
   ELEMENTS
========================= */

const summaryFlight = document.getElementById("summaryFlight");
const summaryAircraft = document.getElementById("summaryAircraft");
const summaryCabin = document.getElementById("summaryCabin");
const summaryRoute = document.getElementById("summaryRoute");
const seatMap = document.getElementById("seatMap");
const continueButton = document.getElementById("continueButton");

const seatTypePrice = document.getElementById("seatTypePrice");
const seatExtraPrice = document.getElementById("seatExtraPrice");
const totalSeatPrice = document.getElementById("totalSeatPrice");

/* =========================
   SUMMARY
========================= */

function updateBookingSummary() {

    const t = window.translations;

    if (!t) return;

    summaryFlight.textContent =
        booking.flight.flightNumber;

    summaryAircraft.textContent =
        booking.flight.aircraft;

    const classMap = {

        "Economy": t.flight_booking_economy,

        "Premium Economy": t.flight_booking_premium_economy,

        "Business": t.flight_booking_business,

        "First": t.flight_booking_first_class

    };

    summaryCabin.textContent =
        classMap[booking.travelClass] ||
        booking.travelClass;

    summaryRoute.textContent =
        `${getAirportName(booking.flight.route.from)}
        → ${getAirportName(booking.flight.route.to)}`;

}


/* =========================
   AIRCRAFT FILE NAME NORMALIZE
   "Boeing 737-800"  → "boeing_737_800"
   "Boeing 777-300ER"→ "boeing_777_300er"
   "Airbus A320"     → "airbus_a320"
========================= */

const aircraftFile = booking.flight.aircraft
    .toLowerCase()
    .replace(/[\s\-]+/g, "_")   // boşluk ve tire → alt çizgi
    .replace(/[^a-z0-9_]/g, ""); // harf/rakam/_ dışındaki karakterleri sil


/* =========================
   DATA
========================= */

let airports = [];
let aircraftData = null;
let cabinClassData = null;
let seatStatuses = {};


const seatPrices = {

    standard: 0,
    window: 15,
    aisle: 10,
    extra_legroom: 30

};


/* =========================
   LOAD AIRCRAFT
========================= */

async function loadSeatStatuses() {

    seatStatuses = {

        "1A": "occupied",
        "1B": "occupied",

        "2C": "reserved",
        "2D": "reserved",

        "4F": "confirmed"

    };

}


/* =========================
   LOAD AIRCRAFT
========================= */

async function loadAircraft() {

    const response = await fetch(
        `../../data/aircrafts/${aircraftFile}.json`
    );

    if (!response.ok) {

        throw new Error("Aircraft JSON not found.");

    }

    return await response.json();

}


/* =========================
   LOAD AIRPORTS
========================= */

async function loadAirports() {

    const lang =
        localStorage.getItem("lang") ||
        "az";

    const response = await fetch(
        `../../data/airports/airports_${lang}.json`
    );

    airports = await response.json();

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
   UPDATE SEAT PRICE
========================= */

function updateSeatPrice(type = "standard") {

    const basePrice = seatPrices.standard;
    const extraPrice = seatPrices[type] || 0;

    seatTypePrice.textContent = `$${basePrice}`;
    seatExtraPrice.textContent = `$${extraPrice}`;
    totalSeatPrice.textContent = `$${basePrice + extraPrice}`;

}


/* =========================
   RENDER SEAT MAP
========================= */

function renderSeatMap(cabin) {

    seatMap.innerHTML = "";

    if (!cabin) {

        const t = window.translations;

        seatMap.innerHTML = `
<p class="seat-map-message">
${t.seat_selection_cabin_not_found}
</p>
`;

        return;

    }

    const groups =
        cabin.layout
            .split("-")
            .map(Number);

    const letters =
        cabin.seatLetters;

    const aisleSeats =
        cabin.seatTypes?.aisle || [];

    const middleSeats =
        cabin.seatTypes?.middle || [];


    for (let row = 1; row <= cabin.rows; row++) {

        const rowElement =
            document.createElement("div");

        rowElement.className = "seat-row";


        const rowNumber =
            document.createElement("div");

        rowNumber.className = "row-number";
        rowNumber.textContent = row;

        rowElement.appendChild(rowNumber);


        let letterIndex = 0;


        groups.forEach(groupSize => {

            const group =
                document.createElement("div");

            group.className = "seat-group";


            for (let i = 0; i < groupSize; i++) {

                const letter =
                    letters[letterIndex];

                const seat =
                    document.createElement("div");

                seat.className = "seat";

                seat.dataset.row = row;
                seat.dataset.letter = letter;

                seat.textContent = letter;


                const seatId = `${row}${letter}`;

                const status = seatStatuses[seatId];

                if (status) {

                    seat.classList.add(status);

                }


                /* =========================
                   WINDOW MARKERS
                ========================= */

                if (letterIndex === 0) {

                    seat.classList.add("left-window");

                }

                if (letterIndex === letters.length - 1) {

                    seat.classList.add("right-window");

                }


                /* =========================
                   SEAT TYPES
                ========================= */

                if (aisleSeats.includes(letter)) {

                    seat.classList.add("aisle-seat");

                }
                else if (middleSeats.includes(letter)) {

                    seat.classList.add("middle-seat");

                }


                /* =========================
                    SELECT SEAT
                ========================= */

                seat.addEventListener("click", () => {

                    if (
                        seat.classList.contains("reserved") ||
                        seat.classList.contains("occupied") ||
                        seat.classList.contains("confirmed")
                    ) {
                        return;
                    }

                    document
                        .querySelectorAll(".seat.selected")
                        .forEach(item =>
                            item.classList.remove("selected")
                        );

                    seat.classList.add("selected");

                    booking.selectedSeat = `${row}${letter}`;


                    let seatType = "standard";

                    if (seat.classList.contains("left-window") ||
                        seat.classList.contains("right-window")) {

                        seatType = "window";

                    }
                    else if (seat.classList.contains("aisle-seat")) {

                        seatType = "aisle";

                    }


                    booking.selectedSeatType = seatType;
                    booking.selectedSeatExtraPrice = seatPrices[seatType];

                    
                    updateSeatPrice(seatType);


                    localStorage.setItem(
                        "selectedBooking",
                        JSON.stringify(booking)
                    );

                });

                group.appendChild(seat);

                letterIndex++;

            }

            rowElement.appendChild(group);

        });

        seatMap.appendChild(rowElement);

    }

}


/* =========================
   INIT
========================= */

async function init() {

    try {

        await loadAirports();

        updateBookingSummary();


        aircraftData = await loadAircraft();

        await loadSeatStatuses();


        cabinClassData =
            aircraftData.cabinClasses[
            booking.travelClass
            ];

        renderSeatMap(cabinClassData);

        updateSeatPrice();

    }

    catch (error) {

        console.error(error);

        const t = window.translations;

        seatMap.innerHTML = `
<p class="seat-map-message">
${t.seat_selection_aircraft_not_loaded}
</p>
`;

    }

}


/* =========================
   CONTINUE
========================= */

continueButton.addEventListener("click", (e) => {

    e.preventDefault();

    if (!booking.selectedSeat) {

        const t = window.translations;

        alert(
            t.seat_selection_select_seat_warning
        );

        return;

    }

    window.location.href =
        "../services/extras/extras.html";

});


window.updateSeatSummary = updateBookingSummary;

window.loadSeatAirports = async () => {

    await loadAirports();

    updateBookingSummary();

};

init();