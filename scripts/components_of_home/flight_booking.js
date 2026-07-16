/* =========================
   FLIGHT BOOKING
========================= */

document.addEventListener("DOMContentLoaded", () => {

    const form = document.querySelector(".flight-booking-form");

    if (!form) return;

    form.addEventListener("submit", (event) => {

        event.preventDefault();

        /* =========================
           GET VALUES
        ========================= */

        const bookingData = {

            departureCity:
                document.getElementById("departure-city").value.trim(),

            destinationCity:
                document.getElementById("destination-city").value.trim(),

            departureDate:
                document.getElementById("departure-date").value,

            returnDate:
                document.getElementById("return-date").value,

            passengers:
                document.getElementById("passengers").value,

            travelClass:
                document.getElementById("travel-class").value

        };

        /* =========================
           SAVE TEMPORARILY
        ========================= */

        sessionStorage.setItem(
            "bookingData",
            JSON.stringify(bookingData)
        );

        /* =========================
           GO TO BOOKING PAGE
        ========================= */

        window.location.href =
            "../flight_booking/flight_booking.html";

    });

});