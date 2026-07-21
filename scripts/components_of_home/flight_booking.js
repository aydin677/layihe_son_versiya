/* =========================
   FLIGHT BOOKING
========================= */

document.addEventListener("DOMContentLoaded", async () => {

    const form =
        document.querySelector(".flight-booking-form");

    if (!form) return;


    const tripType =
        document.getElementById("trip-type");

    const returnDate =
        document.getElementById("return-date");

    const departureCity =
        document.getElementById("departure-city");

    const destinationCity =
        document.getElementById("destination-city");

    const departureDate =
        document.getElementById("departure-date");

    const passengers =
        document.getElementById("passengers");

    const travelClass =
        document.getElementById("travel-class");



    /* =========================
       CITIES
    ========================= */

    let airports = [];


    async function loadAirports(
        lang = localStorage.getItem("lang") || "az"
    ) {

        try {

            const response = await fetch(
                `../../data/airports/airports_${lang}.json`
            );


            airports = await response.json();


            sessionStorage.setItem(
                "airports",
                JSON.stringify(airports)
            );


            populateAirports(
                departureCity,
                "flight_booking_from_placeholder"
            );


            populateAirports(
                destinationCity,
                "flight_booking_to_placeholder"
            );


        }
        catch (error) {

            console.error(
                "Airports could not be loaded.",
                error
            );

        }

    }




    function populateAirports(
        selectElement,
        placeholderKey
    ) {

        const previousValue = selectElement.value;

        selectElement.innerHTML = "";


        const placeholder =
            document.createElement("option");


        placeholder.value = "";

        placeholder.disabled = true;

        placeholder.selected = true;

        placeholder.hidden = true;


        placeholder.setAttribute(
            "data-lang",
            placeholderKey
        );


        placeholder.textContent =
            translations[placeholderKey] || "";


        selectElement.appendChild(
            placeholder
        );



        airports.forEach(airport => {


            const option =
                document.createElement("option");


            option.value =
                airport.code;


            option.textContent =
                `${airport.city} - ${airport.airport} (${airport.code})`;


            selectElement.appendChild(option);


        });

        if (previousValue) {
            selectElement.value = previousValue;
        }

    }


    await loadAirports();

    window.loadBookingAirports = loadAirports;

    /* =========================
       CITY DISABLE LOGIC
    ========================= */

    function updateCityOptions() {

        const selectedDeparture =
            departureCity.value;

        const selectedDestination =
            destinationCity.value;


        Array.from(destinationCity.options)
            .forEach(option => {

                if (!option.value) return;


                option.disabled =
                    option.value === selectedDeparture;

            });



        Array.from(departureCity.options)
            .forEach(option => {

                if (!option.value) return;


                option.disabled =
                    option.value === selectedDestination;

            });


    }


    departureCity.addEventListener(
        "change",
        updateCityOptions
    );


    destinationCity.addEventListener(
        "change",
        updateCityOptions
    );

    window.loadAirports =
        loadAirports;


    /* =========================
       TRIP TYPE
    ========================= */

    function updateReturnDate() {

        if (tripType.value === "one-way") {

            returnDate.disabled = true;

            returnDate.value = "";

        }

        else {

            returnDate.disabled = false;


            if (departureDate.value) {

                returnDate.min =
                    departureDate.value;

            }

        }

    }


    updateReturnDate();


    tripType.addEventListener(
        "change",
        updateReturnDate
    );

    tripType.addEventListener(
        "change",
        updateReturnDate
    );


    departureDate.addEventListener(
        "change",
        () => {

            if (tripType.value === "round-trip") {

                returnDate.min =
                    departureDate.value;

            }

        }
    );


    /* =========================
       SUBMIT
    ========================= */


    form.addEventListener("submit", event => {


        event.preventDefault();



        const fromCode =
            departureCity.value;


        const toCode =
            destinationCity.value;


        const departure =
            departureDate.value;


        const returning =
            returnDate.value;




        if (!fromCode) {

            alert(translations.flight_booking_select_departure_city);

            departureCity.focus();

            return;

        }



        if (!toCode) {

            alert(translations.flight_booking_select_destination_city);

            destinationCity.focus();

            return;

        }




        if (!departure) {

            alert(translations.flight_booking_select_departure_date);

            departureDate.focus();

            return;

        }




        if (
            tripType.value === "round-trip" &&
            !returning
        ) {


            alert(translations.flight_booking_select_return_date);


            returnDate.focus();


            return;

        }


        const bookingData = {


            tripType:
                tripType.value,


            departure: {
                code: fromCode
            },

            destination: {
                code: toCode
            },


            departureDate:
                departure,


            returnDate:
                tripType.value === "round-trip"
                    ? returning
                    : null,


            passengers:
                Number(passengers.value),


            travelClass:
                travelClass.value


        };


        console.log("BOOKING DATA:", bookingData);

        sessionStorage.setItem(

            "bookingData",

            JSON.stringify(bookingData)

        );




        window.location.href =
            "../flight_booking/flight_booking.html";



    });


});