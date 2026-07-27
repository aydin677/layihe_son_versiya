/* =========================
   SEAT SELECTION PAGE
   ─────────────────────────────────────────────────────────────────────
   Reads:  localStorage "selectedBooking"  (written by flight_booking.js)
   Writes: selectedBooking.selectedSeats   (array of seat codes)

   Seat states — source of truth is ALWAYS the backend API response.
   Frontend only renders what the backend says.

     available  — free, selectable (default grey)
     selected   — current user's temporary pick (BLUE)
     pending    — locked by another session in progress (YELLOW)
     occupied   — payment confirmed, permanently taken (RED)

   Aircraft JSON files are layout templates only.
   They do NOT carry seat availability data.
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
   GUARD — selectedBooking must exist
========================= */
const booking = JSON.parse(localStorage.getItem("selectedBooking"));

if (!booking || !booking.flightId) {
    window.location.href = "../flight_booking/flight_booking.html";
    throw new Error("No flight selected — redirecting.");
}

// Preserve existing seat selections when navigating back from extras.
// Re-seat is allowed — the Set will be repopulated from booking.selectedSeats.
// Never reset booking.extras or booking.extrasBaseTotal here.


/* =========================
   CONSTANTS
========================= */

// Seat-type surcharges (USD) on top of base ticket price.
// Applied per seat, accumulated across all selected seats.
const SEAT_TYPE_EXTRA = {
    window:   15,
    aisle:    10,
    middle:   0,
    standard: 0
};

// How many seats the user must pick (comes from search criteria)
const requiredSeats = parseInt(booking.passengers) || 1;


/* =========================
   ELEMENTS
========================= */
const summaryFlight   = document.getElementById("summaryFlight");
const summaryAircraft = document.getElementById("summaryAircraft");
const summaryCabin    = document.getElementById("summaryCabin");
const summaryRoute    = document.getElementById("summaryRoute");
const seatMap         = document.getElementById("seatMap");
const continueButton  = document.getElementById("continueButton");
const ticketPrice     = document.getElementById("ticketPrice");
const seatFee         = document.getElementById("seatFee");
const totalPrice      = document.getElementById("totalPrice");


/* =========================
   STATE
========================= */
let airports     = [];
let aircraftData = null;
let cabinData    = null;

// seatCode → "pending" | "occupied"
// Populated by loadSeatStatuses() from the backend.
// Available seats are simply absent from this map.
let seatStatuses = {};

// Current user's selections — Set of seat codes e.g. {"1A", "3C"}
const selectedSeats = new Set();

// Restore previous selections when user navigates back from extras
if (booking.selectedSeats && booking.selectedSeats.length > 0) {
    booking.selectedSeats.forEach(code => selectedSeats.add(code));
}


/* =========================
   AIRCRAFT MODEL → API SLUG
   Matches backend: model.ToLower().Replace(" ", "-")
   "Airbus A320"      → "airbus-a320"
   "Boeing 777-300ER" → "boeing-777-300er"
========================= */
function toAircraftSlug(name) {
    return (name || "")
        .toLowerCase()
        .replace(/\s+/g, "-")
        .replace(/-+/g, "-")
        .replace(/[^a-z0-9-]/g, "");
}


/* =========================
   AIRPORTS (via AirportsAPI from api.js)
========================= */
async function loadAirports() {
    try {
        airports = await AirportsAPI.getAll();
    } catch {
        airports = [];
    }
}

/**
 * Return a localised "City (CODE)" string for an airport code.
 * Falls back to the raw code if the airport list hasn't loaded.
 */
function getAirportDisplay(code) {
    if (!code) return "";
    const a = airports.find(x => x.code === code);
    return a ? `${a.city} (${a.code})` : code;
}


/* =========================
   LOAD AIRCRAFT LAYOUT FROM BACKEND API
   GET /api/aircrafts/model/{slug}
   Returns: { id, model, cabins: [{ cabinClass, layout, rows,
              seatLetters, windowSeats, aisleSeats, middleSeats }] }
========================= */
async function loadAircraft() {
    const slug = toAircraftSlug(booking.aircraftName);
    const data = await AircraftAPI.getByModel(slug);
    if (!data) throw new Error(`Aircraft not found: ${booking.aircraftName} (slug: ${slug})`);
    return data;
}


/* =========================
   LOAD SEAT STATUSES FROM BACKEND
   ─────────────────────────────────────────────────────────────────────
   Fetches the live seat map from GET /api/seats/flight/{id}/map.
   Returns seatCode → status ("available" | "pending" | "reserved" | "occupied").
   Falls back to all-available if the API is unreachable.
========================= */
async function loadSeatStatuses() {
    try {
        const res = await apiFetch(
            `/seats/flight/${booking.flightId}/map` +
            `?cabinClass=${encodeURIComponent(booking.cabinClass)}`
        );
        if (res && res.ok) {
            const seats = await res.json();

            const map = {};
            seats.forEach(s => {
                // Handle both camelCase (with JsonNamingPolicy) and PascalCase
                // (default System.Text.Json without AddJsonOptions) property names.
                const code   = s.seatCode ?? s.SeatCode ?? "";
                const status = s.status   ?? s.Status   ?? "available";
                if (code && status !== "available") map[code] = status;
            });
            seatStatuses = map;
            return;
        }
        console.warn("[SeatSelection] Seat map API returned non-OK:", res?.status);
    } catch (e) {
        console.warn("[SeatSelection] Seat API unavailable, defaulting all to available:", e);
    }
    seatStatuses = {};
}


/* =========================
   SIGNALR — REAL-TIME SEAT MAP
   ─────────────────────────────────────────────────────────────────────
   Connects to /hubs/seat after page load.
   Joins the "flight-{flightId}" group to receive live status broadcasts.

   Server → Client:  "SeatStatusChanged" { flightId, seatCode, status }
   Client → Server:  HoldSeat(flightId, seatCode)
                     ReleaseSeat(flightId, seatCode)
========================= */
let _hubConnection = null;

async function connectSignalR() {
    const token = localStorage.getItem("access_token");
    if (!token) return; // unauthenticated — SignalR hub requires auth

    _hubConnection = new signalR.HubConnectionBuilder()
        .withUrl(`${window.API_BASE_URL.replace("/api", "")}/hubs/seat`, {
            accessTokenFactory: () => token
        })
        .withAutomaticReconnect()
        .configureLogging(signalR.LogLevel.Warning)
        .build();

    // ── Receive live seat status updates ──────────────────────────────
    _hubConnection.on("SeatStatusChanged", ({ flightId, seatCode, status }) => {
        console.log(`[SignalR] SeatStatusChanged received: flightId=${flightId} seatCode=${seatCode} status=${status}`);

        if (flightId !== booking.flightId) return;

        // Update our local status map
        if (status === "available") {
            delete seatStatuses[seatCode];
        } else {
            seatStatuses[seatCode] = status;
        }

        // Handle seat becoming available — clean up local state
        if (status === "available") {
            // Remove from selectedSeats if present (hold expired)
            if (selectedSeats.has(seatCode)) {
                selectedSeats.delete(seatCode);
                updatePriceSummary();
                updateSelectedCount();
            }

            // Update DOM — remove all status classes including "selected"
            const seatEl = seatMap.querySelector(`.seat[data-code="${seatCode}"]`);
            if (seatEl) {
                seatEl.classList.remove("selected", "pending", "occupied");
            }
            return; // Done processing available status
        }

        // If this seat is currently selected by US and server says pending/reserved
        // by someone else (race condition resolved server-side), deselect it.
        if (status !== "pending") {
            if (selectedSeats.has(seatCode)) {
                const seatEl = seatMap.querySelector(`.seat[data-code="${seatCode}"]`);
                if (seatEl) {
                    seatEl.classList.remove("selected");
                    selectedSeats.delete(seatCode);
                    updatePriceSummary();
                    updateSelectedCount();
                }
            }
        }

        // Update the specific seat element in the DOM (no full re-render needed)
        const seatEl = seatMap.querySelector(`.seat[data-code="${seatCode}"]`);
        if (seatEl) {
            // If this seat belongs to the current user (it's in their selectedSeats set),
            // the broadcast is echoing THEIR OWN action back to them.
            // Do NOT overwrite the "selected" (blue) class with "pending" (yellow).
            // Only update seats held by OTHER users.
            if (selectedSeats.has(seatCode)) return;

            seatEl.classList.remove("available", "pending", "occupied");
            if (status !== "available") seatEl.classList.add(status);
        }
    });

    _hubConnection.on("HoldFailed", ({ seatCode, reason }) => {
        console.warn(`[SeatHub] Hold failed for ${seatCode}: ${reason}`);
        // Re-render to show the seat as taken
        renderSeatMap(cabinData);
    });

    try {
        await _hubConnection.start();
        await _hubConnection.invoke("JoinFlight", booking.flightId);
        console.log(`[SeatHub] Connected. Joined flight-${booking.flightId}.`);
    } catch (e) {
        console.warn("[SeatHub] SignalR connection failed:", e);
    }
}

/**
 * Tell the server to hold a seat via SignalR (preferred — lower latency)
 * or fall back to the REST endpoint.
 */
async function holdSeatOnServer(seatCode) {
    if (_hubConnection?.state === signalR.HubConnectionState.Connected) {
        await _hubConnection.invoke("HoldSeat", booking.flightId, seatCode);
        return;
    }
    // REST fallback — send PascalCase keys to match HoldSeatRequest C# property names
    await apiFetch(`/seats/flight/${booking.flightId}/hold`, {
        method: "POST",
        body: JSON.stringify({
            SeatCode:     seatCode,
            ConnectionId: _hubConnection?.connectionId || ""
        })
    });
}

async function releaseSeatOnServer(seatCode) {
    if (_hubConnection?.state === signalR.HubConnectionState.Connected) {
        await _hubConnection.invoke("ReleaseSeat", booking.flightId, seatCode);
        return;
    }
    await apiFetch(`/seats/flight/${booking.flightId}/hold/${encodeURIComponent(seatCode)}`, {
        method: "DELETE"
    });
}
function updateBookingSummary() {
    const t = window.translations;
    if (!t) return;

    if (summaryFlight)   summaryFlight.textContent  = booking.flightNumber  || "—";
    if (summaryAircraft) summaryAircraft.textContent = booking.aircraftName  || "—";

    if (summaryCabin) {
        // Map backend cabin class values through page-scoped localization keys.
        // Keys are defined in seat_selection.json for all three languages.
        const cabinMap = {
            "Economy":         t.seat_selection_cabin_economy         || t.flight_booking_economy         || "Economy",
            "Premium Economy": t.seat_selection_cabin_premium_economy || t.flight_booking_premium_economy || "Premium Economy",
            "Business":        t.seat_selection_cabin_business        || t.flight_booking_business        || "Business",
            "First":           t.seat_selection_cabin_first           || t.flight_booking_first_class     || "First"
        };
        summaryCabin.textContent = cabinMap[booking.cabinClass] || booking.cabinClass || "—";
    }

    if (summaryRoute) {
        // Airport names come from localized airport list loaded via API
        const from = getAirportDisplay(booking.departureAirport);
        const to   = getAirportDisplay(booking.arrivalAirport);
        summaryRoute.textContent = (from && to) ? `${from} → ${to}` : "—";
    }
}


/* =========================
   PRICE SUMMARY
   Ticket base × passengers + seat-type surcharges.
   Delegates formatting to CurrencyService when loaded.
========================= */
function updatePriceSummary() {
    const basePricePerSeat = Number(booking.price) || 0;

    // Accumulate seat-type extras for each selected seat
    let totalExtra = 0;
    selectedSeats.forEach(code => {
        const el = seatMap.querySelector(`.seat[data-code="${code}"]`);
        if (!el) return;
        totalExtra += SEAT_TYPE_EXTRA[el.dataset.seatType] || 0;
    });

    const baseTotal  = basePricePerSeat * requiredSeats;
    const grandTotal = baseTotal + totalExtra;

    const fmt = window.CurrencyService
        ? v => CurrencyService.format(v)
        : v => `$${v.toFixed(2)}`;

    if (ticketPrice) ticketPrice.textContent = fmt(baseTotal);
    if (seatFee)     seatFee.textContent     = fmt(totalExtra);
    if (totalPrice)  totalPrice.textContent  = fmt(grandTotal);
}


/* =========================
   CONTINUE BUTTON LABEL
   Shows "n / required selected" until the quota is filled,
   then reverts to the plain "Continue" label.
========================= */
function updateSelectedCount() {
    if (!continueButton) return;
    const t   = window.translations;
    const n   = selectedSeats.size;
    const req = requiredSeats;

    if (n < req) {
        const tpl = t?.seat_selection_seats_selected_count || `${n} / ${req}`;
        continueButton.textContent = tpl
            .replace("{selected}", n)
            .replace("{required}", req);
    } else {
        continueButton.textContent = t?.seat_selection_continue || "Continue";
    }
}


/* =========================
   SEAT CLICK HANDLER
   ─────────────────────────────────────────────────────────────────────
   Rules:
     • occupied / pending → ignore click entirely
     • already selected   → deselect it
     • available:
         passengers = 1  → swap: deselect any current seat, select new one
         passengers > 1  → add until quota reached; block with warning after
========================= */
function handleSeatClick(seatEl, code) {
    const status = seatStatuses[code];
    if (status === "occupied" || status === "pending") return;

    // Require authentication — redirect to login with return URL if not logged in
    const token = localStorage.getItem("access_token");
    if (!token) {
        const returnUrl = encodeURIComponent(window.location.href);
        window.location.href = `../../pages/auth/login.html?returnUrl=${returnUrl}`;
        return;
    }

    if (seatEl.classList.contains("selected")) {
        // Deselect — release the hold on the server
        seatEl.classList.remove("selected");
        selectedSeats.delete(code);
        releaseSeatOnServer(code).catch(e =>
            console.warn("[SeatHub] Release failed:", e));
    } else if (requiredSeats === 1) {
        // Single-passenger: swap — release previous, hold new
        seatMap.querySelectorAll(".seat.selected").forEach(el => {
            el.classList.remove("selected");
            const prev = el.dataset.code;
            selectedSeats.delete(prev);
            releaseSeatOnServer(prev).catch(() => {});
        });
        seatEl.classList.add("selected");
        selectedSeats.add(code);
        holdSeatOnServer(code).catch(e =>
            console.warn("[SeatHub] Hold failed:", e));
    } else {
        // Multi-passenger: add up to quota, then warn
        if (selectedSeats.size >= requiredSeats) {
            const t = window.translations;
            alert(
                (t?.seat_selection_max_seats_warning || `Max ${requiredSeats} seat(s).`)
                    .replace("{required}", requiredSeats)
            );
            return;
        }
        seatEl.classList.add("selected");
        selectedSeats.add(code);
        holdSeatOnServer(code).catch(e =>
            console.warn("[SeatHub] Hold failed:", e));
    }

    updatePriceSummary();
    updateSelectedCount();
}


/* =========================
   RENDER SEAT MAP
   ─────────────────────────────────────────────────────────────────────
   Rebuilds the entire map from:
     • cabinData  — aircraft layout from JSON (rows, letters, seat types)
     • seatStatuses — pending/occupied from backend API
     • selectedSeats — current user's local selections
========================= */
function renderSeatMap(cabin) {
    seatMap.innerHTML = "";
    const t = window.translations;

    if (!cabin) {
        seatMap.innerHTML = `<p class="seat-map-message">${
            t?.seat_selection_cabin_not_found || "Cabin class not found."
        }</p>`;
        return;
    }

    const groups  = cabin.layout.split("-").map(Number);
    const letters = cabin.seatLetters;
    const aisle   = cabin.aisleSeats  || [];
    const middle  = cabin.middleSeats || [];

    for (let row = 1; row <= cabin.rows; row++) {
        const rowEl = document.createElement("div");
        rowEl.className = "seat-row";

        // Row number label
        const numEl = document.createElement("div");
        numEl.className = "row-number";
        numEl.textContent = row;
        rowEl.appendChild(numEl);

        let letterIdx = 0;

        groups.forEach(groupSize => {
            const groupEl = document.createElement("div");
            groupEl.className = "seat-group";

            for (let i = 0; i < groupSize; i++) {
                const letter = letters[letterIdx];
                const code   = `${row}${letter}`;

                // ── Determine seat type ────────────────────────────
                let seatType;
                if (letterIdx === 0 || letterIdx === letters.length - 1) {
                    seatType = "window";
                } else if (aisle.includes(letter)) {
                    seatType = "aisle";
                } else if (middle.includes(letter)) {
                    seatType = "middle";
                } else {
                    seatType = "standard";
                }

                // ── Build element ──────────────────────────────────
                const seatEl = document.createElement("div");
                seatEl.className       = "seat";
                seatEl.dataset.code    = code;
                seatEl.dataset.row     = row;
                seatEl.dataset.letter  = letter;
                seatEl.dataset.seatType = seatType;
                seatEl.textContent     = letter;

                // ── Apply backend-driven status ────────────────────
                // If this seat is in the current user's own selection, show
                // it as "selected" (blue) regardless of backend status — the
                // backend says "pending" because WE hold it, but from our
                // perspective it should look selected, not blocked.
                const backendStatus = seatStatuses[code];

                if (!selectedSeats.has(code)) {
                    if (backendStatus === "occupied") {
                        seatEl.classList.add("occupied");
                    } else if (backendStatus === "pending") {
                        seatEl.classList.add("pending");
                    }
                }

                // ── Restore local selection (e.g. back navigation) ─
                if (selectedSeats.has(code)) {
                    seatEl.classList.add("selected");
                }

                // ── Cosmetic position markers ──────────────────────
                if (letterIdx === 0)                   seatEl.classList.add("left-window");
                if (letterIdx === letters.length - 1)  seatEl.classList.add("right-window");
                if (aisle.includes(letter))            seatEl.classList.add("aisle-seat");
                if (middle.includes(letter))           seatEl.classList.add("middle-seat");

                // ── Click handler ──────────────────────────────────
                seatEl.addEventListener("click", () => handleSeatClick(seatEl, code));

                groupEl.appendChild(seatEl);
                letterIdx++;
            }

            rowEl.appendChild(groupEl);
        });

        seatMap.appendChild(rowEl);
    }
}


/* =========================
   CONTINUE BUTTON
========================= */
continueButton.addEventListener("click", e => {
    e.preventDefault();

    if (selectedSeats.size < requiredSeats) {
        const t = window.translations;
        alert(
            (t?.seat_selection_select_seats_required || `Please select ${requiredSeats} seat(s).`)
                .replace("{required}", requiredSeats)
        );
        return;
    }

    // ── Lock seat selection into booking snapshot ─────────────────────
    // Re-read from localStorage immediately before writing to ensure we have
    // the latest state — including any extras the user selected before
    // navigating back. This guards against any in-memory booking object that
    // may have been constructed before extras were added to the snapshot.
    const latestBooking = JSON.parse(localStorage.getItem("selectedBooking")) || {};

    let seatExtraUsd = 0;
    selectedSeats.forEach(code => {
        const el = seatMap.querySelector(`.seat[data-code="${code}"]`);
        if (el) seatExtraUsd += SEAT_TYPE_EXTRA[el.dataset.seatType] || 0;
    });

    // Update ONLY seat-related fields. Everything else is preserved as-is.
    latestBooking.selectedSeats  = Array.from(selectedSeats);
    latestBooking.seatExtraTotal = seatExtraUsd;

    // Initialise extras only when they genuinely don't exist yet.
    // NEVER overwrite extras or extrasBaseTotal that were set by extras.js.
    if (!latestBooking.extras) {
        latestBooking.extras          = { baggage: null, meal: null, assistance: null };
        latestBooking.extrasBaseTotal = 0;
    }

    console.log("BEFORE SAVE", JSON.stringify(latestBooking.extras));

    localStorage.setItem("selectedBooking", JSON.stringify(latestBooking));

    window.location.href = "../services/extras/extras.html";
});


/* =========================
   INIT
========================= */
async function init() {
    try {
        await loadAirports();
        updateBookingSummary();

        aircraftData = await loadAircraft();
        await loadSeatStatuses();

        // Backend returns cabins as an array; find the one matching the booked cabin class.
        cabinData = (aircraftData.cabins || [])
            .find(c => c.cabinClass === booking.cabinClass) || null;
        renderSeatMap(cabinData);
        updatePriceSummary();
        updateSelectedCount();

        // Connect SignalR for real-time seat map updates
        await connectSignalR();

    } catch (error) {
        console.error("Seat selection init error:", error);
        const t = window.translations;
        if (seatMap) {
            seatMap.innerHTML = `<p class="seat-map-message">${
                t?.seat_selection_aircraft_not_loaded || "Unable to load aircraft layout."
            }</p>`;
        }
    }
}


/* =========================
   LANGUAGE CHANGE INTEGRATION
   ─────────────────────────────────────────────────────────────────────
   language.js calls window.updateBookingSummary() directly after
   updating window.translations. We expose the function under that name
   so it fires immediately on every language switch.

   language.js also dispatches a "languageChanged" CustomEvent, which
   we use to:
     1. Reload airports in the new language (city names change).
     2. Re-render the seat map (legend text, messages).
     3. Update the continue-button count label.
========================= */

// language.js looks for window.updateBookingSummary — expose it here
window.updateBookingSummary = updateBookingSummary;

// Keep old alias for any other callers
window.updateSeatSummary = updateBookingSummary;

// Re-render everything that contains translated text on language switch
document.addEventListener("languageChanged", async () => {
    // Reload airports with the new language so city names update
    await loadAirports();
    // Update all dynamic text regions
    updateBookingSummary();
    renderSeatMap(cabinData);
    updatePriceSummary();
    updateSelectedCount();
});

// Currency change — prices only, no API reload needed
window.addEventListener("currencyChanged", () => {
    updatePriceSummary();
});


/* =========================
   BFCACHE RESUME — pageshow
   ─────────────────────────────────────────────────────────────────────
   When the browser restores this page from the Back/Forward Cache
   (event.persisted === true), the JS runtime is unfrozen exactly as
   it was when the page was navigated away from.  This means:
     • The SignalR connection is still in a Disconnected/Closed state
       because the WebSocket was torn down on navigation.
     • seatStatuses reflects the map at the moment the user left —
       any holds created by OTHER users in the meantime are not shown.

   Fix: on every bfcache restore, reload the live seat map from the
   REST endpoint and attempt to reconnect SignalR.

   This is intentionally a lightweight poll (one HTTP call) rather than
   a full page reinitialisation — the aircraft layout and airport data
   don't change between visits.
========================= */

/**
 * Fetch fresh seat statuses from the backend and re-render the seat map.
 * Uses GET /api/seats/flight/{id}/map which reflects current DB state
 * (including all active SeatHolds regardless of which SignalR session
 * created them).
 */
async function reloadSeatAvailability() {
    try {
        console.log("[SeatSelection] bfcache resume — reloading seat availability.");
        await loadSeatStatuses();
        renderSeatMap(cabinData);
        updatePriceSummary();
        updateSelectedCount();
    } catch (e) {
        console.warn("[SeatSelection] Seat availability reload failed:", e);
    }
}

/**
 * Attempt to reconnect SignalR after a bfcache restore.
 * If the connection is already live (auto-reconnect succeeded), this is a no-op.
 */
async function reconnectSignalR() {
    if (!_hubConnection) {
        // Hub was never built — build it now (user may have been unauthenticated
        // when init() ran but has since logged in).
        await connectSignalR();
        return;
    }

    const { Disconnected, Connecting, Reconnecting } = signalR.HubConnectionState;
    const state = _hubConnection.state;

    if (state === Disconnected) {
        try {
            await _hubConnection.start();
            await _hubConnection.invoke("JoinFlight", booking.flightId);
            console.log("[SeatHub] Reconnected after bfcache restore.");
        } catch (e) {
            console.warn("[SeatHub] Reconnect after bfcache failed:", e);
        }
    } else if (state === signalR.HubConnectionState.Connected) {
        // Already reconnected by withAutomaticReconnect — re-join the group
        // because withAutomaticReconnect does NOT re-join groups automatically.
        try {
            await _hubConnection.invoke("JoinFlight", booking.flightId);
            console.log("[SeatHub] Re-joined flight group after auto-reconnect.");
        } catch (e) {
            console.warn("[SeatHub] Re-join after auto-reconnect failed:", e);
        }
    }
    // If Connecting or Reconnecting, withAutomaticReconnect() is already handling it.
}

window.addEventListener("pageshow", async (event) => {
    if (event.persisted) {
        // Page was restored from bfcache — refresh data and reconnect
        await reloadSeatAvailability();
        await reconnectSignalR();
    }
});


init();
