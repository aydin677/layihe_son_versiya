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

/* =========================
   SUMMARY
========================= */

summaryFlight.textContent =
    booking.flight.flightNumber;

summaryAircraft.textContent =
    booking.flight.aircraft;

summaryCabin.textContent =
    booking.flight.cabinClass;

summaryRoute.textContent =
    `${booking.flight.route.from} → ${booking.flight.route.to}`;


/* =========================
   AIRCRAFT FILE
========================= */

const aircraftFile =
    booking.flight.aircraft
        .toLowerCase()
        .replace(/\s+/g, "_");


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
   RENDER SEAT MAP
========================= */

function renderSeatMap(cabin) {

    seatMap.innerHTML = "";

    if (!cabin) {

        seatMap.innerHTML =
            '<p class="seat-map-message">Cabin class not found.</p>';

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

let aircraftData = null;
let cabinClassData = null;


async function init() {

    try {

        aircraftData =
            await loadAircraft();

        cabinClassData =
            aircraftData.cabinClasses[
            booking.flight.cabinClass
            ];

        renderSeatMap(cabinClassData);

    }

    catch (error) {

        console.error(error);

        seatMap.innerHTML =
            '<p class="seat-map-message">Unable to load aircraft layout.</p>';

    }

}


/* =========================
   CONTINUE
========================= */

continueButton.addEventListener("click", (e) => {

    e.preventDefault();

    if (!booking.selectedSeat) {

        alert("Please select a seat.");

        return;

    }

    window.location.href =
    "../services/extras/extras.html";

});

init();