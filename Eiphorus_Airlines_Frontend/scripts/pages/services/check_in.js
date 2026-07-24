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
   ELEMENTS
========================= */

const checkInForm  = document.getElementById("checkInForm");
const formPanel    = document.getElementById("formPanel");
const statusPanel  = document.getElementById("statusPanel");
const statusIcon   = document.getElementById("statusIcon");
const statusTitle  = document.getElementById("statusTitle");
const statusMsg    = document.getElementById("statusMessage");
const boardingPass = document.getElementById("boardingPass");

/* =========================
   BOARDING PASS FIELDS
========================= */

const bpPassenger = document.getElementById("bpPassenger");
const bpFlight    = document.getElementById("bpFlight");
const bpRoute     = document.getElementById("bpRoute");
const bpDate      = document.getElementById("bpDate");
const bpSeat      = document.getElementById("bpSeat");
const bpGate      = document.getElementById("bpGate");

/* =========================
   SHOW STATUS
========================= */

function showStatus(type, titleKey, message, booking = null) {

    const t = window.translations || {};

    formPanel.classList.add("hidden");
    formPanel.style.display = "none";
    statusPanel.classList.remove("hidden");

    if (type === "success") {
        statusIcon.textContent = "✓";
        statusIcon.classList.remove("error");
    } else {
        statusIcon.textContent = "✕";
        statusIcon.classList.add("error");
    }

    if (statusTitle) statusTitle.textContent = t[titleKey] || titleKey;
    if (statusMsg)   statusMsg.textContent   = message;

    // Boarding pass — sadece confirmed booking varsa
    if (type === "success" && booking) {

        boardingPass.classList.remove("hidden");

        const flight = booking.flight || {};
        const route  = flight.route  || {};

        if (bpPassenger) bpPassenger.textContent = booking.passenger?.fullName || booking.passenger?.name || "—";
        if (bpFlight)    bpFlight.textContent    = flight.flightNumber || "—";
        if (bpRoute)     bpRoute.textContent     = route.from && route.to ? `${route.from} → ${route.to}` : "—";
        if (bpDate)      bpDate.textContent      = booking.departureDate || "—";
        if (bpSeat)      bpSeat.textContent      = booking.selectedSeat || "—";
        if (bpGate)      bpGate.textContent      = "A" + (Math.floor(Math.random() * 20) + 1);

    }
}

/* =========================
   FORM SUBMIT
========================= */

if (checkInForm) {

    checkInForm.addEventListener("submit", e => {

        e.preventDefault();

        const t   = window.translations || {};
        const ref = document.getElementById("bookingRef")?.value.trim().toUpperCase();
        const last = document.getElementById("lastName")?.value.trim().toUpperCase();

        if (!ref || !last) return;

        // localStorage'daki mevcut booking ile doğrula
        const stored = localStorage.getItem("selectedBooking");

        if (!stored) {
            showStatus("error", "check_in_status_title", t.check_in_not_found || "Booking not found.");
            return;
        }

        const booking = JSON.parse(stored);

        // Referans eşleşmesi — gerçek API gelene kadar mock kontrol
        const refMatch  = booking.bookingReference
            ? booking.bookingReference === ref
            : ref.startsWith("BK-");

        const lastMatch = booking.passenger?.lastName
            ? booking.passenger.lastName.toUpperCase() === last
            : true; // passenger.lastName yoksa atla

        if (!refMatch || !lastMatch) {
            showStatus("error", "check_in_status_title", t.check_in_not_found || "Booking not found.");
            return;
        }

        if (booking.status === "confirmed") {
            showStatus("error", "check_in_status_title", t.check_in_already_done || "Already checked in.");
            return;
        }

        // Check-in başarılı
        booking.status = "confirmed";
        localStorage.setItem("selectedBooking", JSON.stringify(booking));

        showStatus("success", "check_in_confirmed", t.check_in_confirmed || "Check-In Confirmed", booking);

    });

}
