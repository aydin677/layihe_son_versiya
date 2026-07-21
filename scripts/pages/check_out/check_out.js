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
   BOOKING DATA
========================= */


const booking =
    JSON.parse(localStorage.getItem("selectedBooking"));


if (!booking) {

    window.location.href =
        "../flight_booking/flight_booking.html";

}



/* =========================
   ELEMENTS
========================= */


const passengerName =
    document.getElementById("passengerName");

const passengers =
    document.getElementById("passengers");


const airline =
    document.getElementById("airline");

const flightNumber =
    document.getElementById("flightNumber");

const route =
    document.getElementById("route");

const aircraft =
    document.getElementById("aircraft");

const cabinClass =
    document.getElementById("cabinClass");

const seat =
    document.getElementById("seat");


const baggage =
    document.getElementById("baggage");

const meal =
    document.getElementById("meal");

const assistance =
    document.getElementById("assistance");



const ticketPrice =
    document.getElementById("ticketPrice");

const extrasPrice =
    document.getElementById("extrasPrice");

const grandTotal =
    document.getElementById("grandTotal");


const payButton =
    document.getElementById("payButton");



/* =========================
   SAFE VALUE
========================= */


function safeValue(value, defaultValue="—") {

    return value ?? defaultValue;

}



/* =========================
   PASSENGER DETAILS
========================= */


function loadPassenger(){


    const passenger =
        booking.passenger || {};


    passengerName.textContent =
        safeValue(
            passenger.name ||
            passenger.fullName
        );


    passengers.textContent =
        safeValue(
            booking.passengers,
            "1"
        );


}



/* =========================
   FLIGHT DETAILS
========================= */


function loadFlight(){


    const flight =
        booking.flight || {};



    airline.textContent =
        safeValue(
            flight.airline,
            "Eiphorus Airlines"
        );



    flightNumber.textContent =
        safeValue(
            flight.flightNumber
        );



    route.textContent =
        flight.route
        ?
        `${flight.route.from} → ${flight.route.to}`
        :
        "—";



    aircraft.textContent =
        safeValue(
            flight.aircraft
        );



    cabinClass.textContent =
        safeValue(
            flight.cabinClass
        );



    seat.textContent =
        safeValue(
            booking.selectedSeat,
            "Not selected"
        );



}



/* =========================
   EXTRAS
========================= */


function loadExtras(){


    const extras =
        booking.extras || {};



    baggage.textContent =
        extras.baggage?.name ||
        "None";



    meal.textContent =
        extras.meal?.name ||
        "None";



    assistance.textContent =
        extras.assistance?.name ||
        "None";


}



/* =========================
   PRICE CALCULATION
========================= */


function loadPrices(){


    const flightPrice =
        Number(
            booking.flight?.price || 0
        );


    const extras =
        booking.extras || {};



    const baggagePrice =
        Number(
            extras.baggage?.price || 0
        );


    const mealPrice =
        Number(
            extras.meal?.price || 0
        );


    const assistancePrice =
        Number(
            extras.assistance?.price || 0
        );



    const extraTotal =
        baggagePrice +
        mealPrice +
        assistancePrice;



    const total =
        flightPrice +
        extraTotal;



    ticketPrice.textContent =
        `$${flightPrice}`;



    extrasPrice.textContent =
        `$${extraTotal}`;



    grandTotal.textContent =
        `$${total}`;



    booking.payment = {

        ticketPrice:
            flightPrice,

        extrasPrice:
            extraTotal,

        total:
            total

    };



    localStorage.setItem(
        "selectedBooking",
        JSON.stringify(booking)
    );


}



/* =========================
   PAYMENT
========================= */


payButton.addEventListener(
"click",
()=>{


    alert(
        "Payment completed successfully."
    );


    booking.status =
        "confirmed";


    localStorage.setItem(
        "selectedBooking",
        JSON.stringify(booking)
    );


});




/* =========================
   INIT
========================= */


function initCheckout(){


    loadPassenger();

    loadFlight();

    loadExtras();

    loadPrices();


}



initCheckout();