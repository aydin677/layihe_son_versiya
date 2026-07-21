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
   BACKEND READY STRUCTURE
========================= */
const booking =
    JSON.parse(localStorage.getItem("selectedBooking"));

if (!booking) {

    window.location.href =
        "../../flight_booking/flight_booking.html";

    throw new Error("Booking not found");

}

/* =========================
   DEFAULT EXTRAS
========================= */
booking.extras ??= {

    baggage: null,
    meal: null,
    assistance: null

};

/* =========================
   ELEMENTS
========================= */
const baggageSection =
    document.getElementById("baggageSection");

const mealSection =
    document.getElementById("mealSection");

const assistanceSection =
    document.getElementById("assistanceSection");

const summaryFlight =
    document.getElementById("summaryFlight");

const summarySeat =
    document.getElementById("summarySeat");

const summaryBaggage =
    document.getElementById("summaryBaggage");

const summaryMeal =
    document.getElementById("summaryMeal");

const summaryAssistance =
    document.getElementById("summaryAssistance");

const extrasPrice =
    document.getElementById("extrasPrice");

const ticketPrice =
    document.getElementById("ticketPrice");

const grandTotal =
    document.getElementById("grandTotal");

const continueButton =
    document.getElementById("continueButton");

/* =========================
   DATA
========================= */
const baggageOptions = [

    {
        id: "bag_0",
        title: "No extra baggage",
        description: "Travel with your standard baggage allowance.",
        price: 0
    },

    {
        id: "bag_20",
        title: "20 kg Checked Bag",
        description: "One additional checked baggage.",
        price: 35
    },

    {
        id: "bag_32",
        title: "32 kg Checked Bag",
        description: "Maximum baggage allowance.",
        price: 60
    }

];


const mealOptions = [

    {
        id: "meal_standard",
        title: "Standard Meal",
        description: "Included with your ticket.",
        price: 0
    },

    {
        id: "meal_vegetarian",
        title: "Vegetarian Meal",
        description: "Fresh vegetarian menu.",
        price: 12
    },

    {
        id: "meal_premium",
        title: "Premium Meal",
        description: "Chef's special selection.",
        price: 25
    }

];


const assistanceOptions = [

    {
        id: "assist_none",
        title: "No assistance",
        description: "No additional service.",
        price: 0
    },

    {
        id: "assist_wheelchair",
        title: "Wheelchair Assistance",
        description: "Airport wheelchair support.",
        price: 0
    },

    {
        id: "assist_medical",
        title: "Medical Assistance",
        description: "Additional airport assistance.",
        price: 0
    }

];

/* =========================
   SAVE
========================= */
function saveBooking() {

    localStorage.setItem(

        "selectedBooking",

        JSON.stringify(booking)

    );

}

/* =========================
   OPTION CARD
========================= */
function createOptionCard(option, groupName) {

    const card =
        document.createElement("div");

    card.className =
        "service-option";

    if (
        booking.extras[groupName] &&
        booking.extras[groupName].id === option.id
    ) {

        card.classList.add("selected");

    }

    card.innerHTML = `

    <div class="option-info">

        <div class="option-title">

            ${option.title}

        </div>

        <div class="option-description">

            ${option.description}

        </div>

    </div>

    <div class="option-right">

        <div class="option-price">

            ${option.price === 0
            ? "FREE"
            : "$" + option.price}

        </div>

        <div class="option-select">

            ${booking.extras[groupName]?.id === option.id
            ? "✓"
            : ""
        }

        </div>

    </div>

`;

    card.addEventListener("click", () => {

        booking.extras[groupName] = option;

        saveBooking();

        renderAll();

    });

    return card;

}

/* =========================
   BAGGAGE
========================= */
function renderBaggage() {

    baggageSection.innerHTML = "";

    baggageOptions.forEach(option => {

        baggageSection.appendChild(

            createOptionCard(

                option,

                "baggage"

            )

        );

    });

}

/* =========================
   MEALS
========================= */
function renderMeals() {

    mealSection.innerHTML = "";

    mealOptions.forEach(option => {

        mealSection.appendChild(

            createOptionCard(

                option,

                "meal"

            )

        );

    });

}

/* =========================
   ASSISTANCE
========================= */
function renderAssistance() {

    assistanceSection.innerHTML = "";

    assistanceOptions.forEach(option => {

        assistanceSection.appendChild(

            createOptionCard(

                option,

                "assistance"

            )

        );

    });

}


/* =========================
   SUMMARY
========================= */
function updateSummary() {

    summaryFlight.textContent =
        booking.flight.flightNumber;


    summarySeat.textContent =
        booking.selectedSeat ?? "—";


    const baggage =
        booking.extras.baggage;

    const meal =
        booking.extras.meal;

    const assistance =
        booking.extras.assistance;



    summaryBaggage.textContent =
        baggage
            ? baggage.title
            : "—";


    summaryMeal.textContent =
        meal
            ? meal.title
            : "—";


    summaryAssistance.textContent =
        assistance
            ? assistance.title
            : "—";



    ticketPrice.textContent =
        "$" + booking.flight.price;



    let extrasTotal = 0;


    if (baggage)
        extrasTotal += baggage.price;


    if (meal)
        extrasTotal += meal.price;


    if (assistance)
        extrasTotal += assistance.price;



    extrasPrice.textContent =
        "$" + extrasTotal;



    grandTotal.textContent =
        "$" + (
            booking.flight.price +
            extrasTotal
        );

}


/* =========================
   RENDER
========================= */
function renderAll() {

    renderBaggage();

    renderMeals();

    renderAssistance();

    updateSummary();

}

/* =========================
   CONTINUE
========================= */
continueButton.addEventListener("click", () => {

    saveBooking();

    window.location.href =
        "../../check_out/check_out.html";

});


/* =========================
   CLEAR SECTION BUTTONS
========================= */

document
.querySelectorAll(".clear-service-button")
.forEach(button => {


    button.addEventListener("click", () => {


        const type =
            button.dataset.clear;


        booking.extras[type] = null;


        saveBooking();


        renderAll();


    });


});


/* =========================
   INIT
========================= */
renderAll();