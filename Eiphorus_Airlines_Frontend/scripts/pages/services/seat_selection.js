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
        // Mark as booking-flow navigation so pagehide does not release holds
        sessionStorage.setItem("seat_nav_target", "booking_flow");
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

// ── Clear any stale booking-flow navigation flag from a previous load ─
sessionStorage.removeItem("seat_nav_target");


/* =========================
   CONSTANTS
========================= */

// Seat-type surcharges (USD) on top of base ticket price.
// Applied per seat, accumulated across all selected seats.
// These values are loaded from the API at page load.
let SEAT_TYPE_EXTRA = {
    window:   0,
    aisle:    0,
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
const summaryDepDate  = document.getElementById("summaryDepDate");
const summaryDepTime  = document.getElementById("summaryDepTime");
const summaryArrDate  = document.getElementById("summaryArrDate");
const summaryArrTime  = document.getElementById("summaryArrTime");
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

// seatCode → numeric DB id, populated by loadSeatStatuses().
// Used by renderSeatMap to stamp data-seat-id on each element so
// handleSeatClick can read the id without a second API call.
let seatIdMap = {};

// Current user's selections — Set of seat codes e.g. {"1A", "3C"}
// Kept for backward compatibility with all existing code that reads this set.
const selectedSeats = new Set();

// seatCode → { seatId, seatCode, cabinClass }
// Parallel to selectedSeats — stores the full seat object from the backend
// so checkout can use the correct DB id without a second lookup.
const selectedSeatObjects = new Map();

// ── Per-passenger seat assignment ─────────────────────────────────────
// passengerSeatMap: array of { passengerNumber (1-based), seatNumber (null | string) }
// One entry per required passenger, index 0 = Passenger 1.
const passengerSeatMap = [];
for (let i = 0; i < requiredSeats; i++) {
    passengerSeatMap.push({ passengerNumber: i + 1, seatNumber: null });
}

// Index (0-based) of the passenger currently awaiting a seat click.
// null = all passengers are assigned.
let activePassengerIndex = 0;

// Restore previous per-passenger assignments from localStorage when the
// user navigates back from extras.
(function restorePreviousAssignments() {
    if (booking.passengerSeatAssignments && booking.passengerSeatAssignments.length > 0) {
        // Shape: [{ passengerNumber, seatNumber }] — seatNumber is a seat code string
        booking.passengerSeatAssignments.forEach((entry, i) => {
            if (i < passengerSeatMap.length && entry.seatNumber) {
                passengerSeatMap[i].seatNumber = entry.seatNumber;
                selectedSeats.add(entry.seatNumber);
            }
        });
    } else if (booking.selectedSeats && booking.selectedSeats.length > 0) {
        // New shape: [{ seatId, seatCode, cabinClass }]
        // Legacy shape: ["3D", "1A"] — plain strings, kept for old bookings
        booking.selectedSeats.forEach((item, i) => {
            if (i >= passengerSeatMap.length) return;
            const code = (typeof item === "object") ? item.seatCode : item;
            if (!code) return;
            passengerSeatMap[i].seatNumber = code;
            selectedSeats.add(code);
            // Restore the full object if available
            if (typeof item === "object" && item.seatId) {
                selectedSeatObjects.set(code, item);
            }
        });
    }
    // Set active index to first unassigned passenger
    activePassengerIndex = passengerSeatMap.findIndex(p => !p.seatNumber);
    if (activePassengerIndex === -1) activePassengerIndex = null;
}());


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
   Builds two structures:
     seatStatuses  — seatCode → "pending" | "reserved" | "occupied"
                     (absent = available; used by renderSeatMap and handleSeatClick)
     selectedSeats — repopulated from seats the server marks as owned by the
                     current user (isOwnedByCurrentUser === true).
                     This is the authoritative restore path for:
                       • BUG 1: first-time load (other users see yellow instantly)
                       • BUG 2 / BUG 4: F5 refresh (own blue seats survive reload)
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

            const map    = {};
            const idMap  = {};
            // Track which seats the server says are owned by the current user.
            // Clear selectedSeats first so the server response is the single
            // source of truth — do not rely on potentially stale localStorage.
            selectedSeats.clear();
            selectedSeatObjects.clear();

            seats.forEach(s => {
                // Handle both camelCase (JsonNamingPolicy) and PascalCase
                const id     = s.id                  ?? s.Id                  ?? null;
                const code   = s.seatCode            ?? s.SeatCode            ?? "";
                const status = s.status              ?? s.Status              ?? "available";
                const cabin  = s.cabinClass          ?? s.CabinClass          ?? booking.cabinClass;
                const owned  = s.isOwnedByCurrentUser ?? s.IsOwnedByCurrentUser ?? false;

                if (!code) return;

                if (status !== "available") map[code] = status;

                // Always record id so renderSeatMap can stamp data-seat-id
                if (id !== null) idMap[code] = id;

                // Seats marked as owned by the current user are added back to
                // selectedSeats so they render blue and respond to clicks.
                if (owned) {
                    selectedSeats.add(code);
                    // Store the full object so checkout has the correct DB id
                    if (id !== null) {
                        selectedSeatObjects.set(code, { seatId: id, seatCode: code, cabinClass: cabin });
                    }
                }
            });

            seatStatuses = map;
            seatIdMap    = idMap;
            return;
        }
        console.warn("[SeatSelection] Seat map API returned non-OK:", res?.status);
    } catch (e) {
        console.warn("[SeatSelection] Seat API unavailable, defaulting all to available:", e);
    }
    seatStatuses = {};
    seatIdMap    = {};
}


/* =========================
   SIGNALR — REAL-TIME SEAT MAP
   ─────────────────────────────────────────────────────────────────────
   Connects to /hubs/seat after page load.
   Joins the "flight-{flightId}" group to receive live status broadcasts.

   Server → Client:  "SeatStatusChanged" { flightId, cabinClass, seatCode, status }
   Client → Server:  HoldSeat(flightId, cabinClass, seatCode)
                     ReleaseSeat(flightId, cabinClass, seatCode)

   Part 1 — Backend as single source of truth
   ──────────────────────────────────────────
   SignalR events are treated as NOTIFICATIONS that something changed,
   not as authoritative state.  On every notification the frontend
   immediately re-fetches the full cabin state from the backend REST
   endpoint (GET /api/seats/flight/{id}/map) and rebuilds the entire
   seat map.  This eliminates the window where User A can temporarily
   see a seat as Gray while the backend already knows it is Pending.

   Re-sync is also triggered on:
     • SignalR automatic reconnect (onreconnected)
     • Tab regaining visibility   (visibilitychange)
     • bfcache page restore       (pageshow — handled separately below)
========================= */
let _hubConnection = null;

/**
 * Debounce guard for full-cabin re-syncs triggered by SignalR events.
 * Multiple SeatStatusChanged events can arrive within milliseconds of each
 * other (e.g. bulk release on session destroy).  Without debouncing each
 * event would fire a separate GET /map request — debouncing collapses them
 * into one.  50 ms is enough to batch bursts while still feeling instant.
 */
let _syncDebounceTimer = null;

function scheduleCabinSync(reason) {
    if (_syncDebounceTimer) clearTimeout(_syncDebounceTimer);
    _syncDebounceTimer = setTimeout(async () => {
        _syncDebounceTimer = null;
        console.log(`[SeatSelection] Full cabin sync triggered by: ${reason}`);
        await loadSeatStatuses();
        renderSeatMap(cabinData);
        renderPassengerTracker();
        updatePriceSummary();
        updateSelectedCount();
    }, 50);
}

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
    // Part 1a: Instead of patching the individual seat element, use the
    // SignalR event only as a notification that backend state changed,
    // then immediately re-fetch the authoritative full cabin snapshot.
    // This prevents any client from ever briefly showing a stale color.
    _hubConnection.on("SeatStatusChanged", ({ flightId, cabinClass, seatCode, status }) => {
        console.log(`[SignalR] SeatStatusChanged: flight=${flightId} cabin=${cabinClass} seat=${seatCode} status=${status}`);

        // Ignore events for a different flight or cabin
        if (flightId !== booking.flightId) return;
        if (cabinClass && cabinClass.toLowerCase() !== booking.cabinClass.toLowerCase()) return;

        // Re-fetch the full cabin state from the backend.
        // loadSeatStatuses() clears and repopulates both seatStatuses and
        // selectedSeats from the server's isOwnedByCurrentUser flag, so
        // the resulting renderSeatMap() call is 100% backend-driven.
        scheduleCabinSync(`SeatStatusChanged seat=${seatCode} status=${status}`);
    });

    // ── Hold rejected — full re-sync ──────────────────────────────────
    // Part 1c (SignalR path): HoldFailed means another user grabbed the seat
    // just before us.  Re-fetch the whole map so every stale color is fixed,
    // not just the one seat that was rejected.
    _hubConnection.on("HoldFailed", ({ seatCode, cabinClass: failedCabin, reason }) => {
        if (failedCabin && failedCabin.toLowerCase() !== booking.cabinClass.toLowerCase()) return;
        console.warn(`[SeatHub] HoldFailed for ${seatCode}: ${reason}`);
        scheduleCabinSync(`HoldFailed seat=${seatCode}`);
    });

    // ── Part 1b: Re-sync + re-join after SignalR auto-reconnect ───────
    // withAutomaticReconnect() reconnects the transport layer but does NOT
    // re-join flight groups automatically.  We must re-join and then fetch
    // a fresh seat map because events broadcast while we were disconnected
    // were missed entirely.
    _hubConnection.onreconnecting(err => {
        console.warn("[SeatHub] Reconnecting…", err);
    });

    _hubConnection.onreconnected(async () => {
        console.log("[SeatHub] Reconnected — re-joining group and syncing cabin.");
        try {
            await _hubConnection.invoke("JoinFlight", booking.flightId, booking.cabinClass);
        } catch (e) {
            console.warn("[SeatHub] Re-join after reconnect failed:", e);
        }
        // Full re-fetch — we may have missed events while disconnected
        scheduleCabinSync("SignalR reconnected");
    });

    try {
        await _hubConnection.start();
        await _hubConnection.invoke("JoinFlight", booking.flightId, booking.cabinClass);
        console.log(`[SeatHub] Connected. Joined flight-${booking.flightId}-${booking.cabinClass}.`);
    } catch (e) {
        console.warn("[SeatHub] SignalR connection failed:", e);
    }
}

// ── Part 1b: Re-sync when tab becomes visible again ───────────────────
// If the user switches away and back, or the machine sleeps/wakes, the
// SignalR connection may have been interrupted and events were missed.
// Re-fetching on visibility-restored guarantees the map is up to date.
document.addEventListener("visibilitychange", () => {
    if (document.visibilityState === "visible" && cabinData) {
        scheduleCabinSync("visibilitychange visible");
    }
});

/**
 * Tell the server to hold a seat via SignalR (preferred — lower latency)
 * or fall back to the REST endpoint.
 *
 * Part 1c — Conflict handling:
 * If the REST hold returns 409 (seat already pending), the frontend was
 * showing stale state.  Immediately re-fetch the full cabin map so every
 * stale color is corrected, not just the one conflicting seat.
 */
async function holdSeatOnServer(seatCode) {
    if (_hubConnection?.state === signalR.HubConnectionState.Connected) {
        await _hubConnection.invoke("HoldSeat", booking.flightId, booking.cabinClass, seatCode);
        return;
    }
    // REST fallback — send PascalCase keys to match HoldSeatRequest C# property names
    const res = await apiFetch(`/seats/flight/${booking.flightId}/hold`, {
        method: "POST",
        body: JSON.stringify({
            SeatCode:     seatCode,
            CabinClass:   booking.cabinClass,
            ConnectionId: _hubConnection?.connectionId || ""
        })
    });

    // Part 1c: 409 means backend already has a pending hold by another user.
    // Our local seatStatuses was stale.  Re-sync the whole cabin immediately.
    if (res && res.status === 409) {
        console.warn(`[SeatSelection] REST hold 409 for ${seatCode} — cabin state was stale, re-syncing.`);
        scheduleCabinSync(`hold 409 seat=${seatCode}`);
        throw new Error(`Seat ${seatCode} is already pending.`);
    }
}

async function releaseSeatOnServer(seatCode) {
    if (_hubConnection?.state === signalR.HubConnectionState.Connected) {
        await _hubConnection.invoke("ReleaseSeat", booking.flightId, booking.cabinClass, seatCode);
        return;
    }
    await apiFetch(
        `/seats/flight/${booking.flightId}/hold/${encodeURIComponent(seatCode)}` +
        `?cabinClass=${encodeURIComponent(booking.cabinClass)}`,
        { method: "DELETE" }
    );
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
            "PremiumEconomy": t.seat_selection_cabin_premium_economy || t.flight_booking_premium_economy || "Premium Economy",
            "Business":        t.seat_selection_cabin_business        || t.flight_booking_business        || "Business",
            "First":           t.seat_selection_cabin_first           || t.flight_booking_first_class     || "First"
        };
        summaryCabin.textContent = cabinMap[booking.cabinClass] || booking.cabinClass || "—";
    }

    // ── Route (dep → arr or dep ↔ arr for round-trip) ─────────────────
    const routeEl = document.getElementById("summaryRoute");
    if (routeEl) {
        const from  = getAirportDisplay(booking.departureAirport);
        const to    = getAirportDisplay(booking.arrivalAirport);
        const arrow = booking.tripType === "round-trip" ? " ↔ " : " → ";
        routeEl.textContent = (from && to) ? `${from}${arrow}${to}` : "—";
    }

    // ── Outbound departure + arrival airports (explicit, mirrors return section) ──
    const depAirportEl = document.getElementById("summaryDepAirport");
    const arrAirportEl = document.getElementById("summaryArrAirport");
    if (depAirportEl) depAirportEl.textContent = getAirportDisplay(booking.departureAirport) || "—";
    if (arrAirportEl) arrAirportEl.textContent = getAirportDisplay(booking.arrivalAirport)   || "—";

    // ── Dates & times (with UTC offset merged inline) ─────────────────
    if (summaryDepDate) {
        summaryDepDate.textContent = booking.flightDate || "—";
    }
    const fmtUtc = (offset, tzId) => {
        if (offset === null || offset === undefined) return "";
        const sign = offset >= 0 ? "+" : "";
        const abs  = Math.abs(offset);
        const h    = Math.floor(abs);
        const m    = Math.round((abs - h) * 60);
        const utc  = m > 0
            ? `UTC${sign}${h}:${String(m).padStart(2,"0")}`
            : `UTC${sign}${h}`;
        // Only show UTC offset, without city time
        return ` (${utc})`;
    };

    const depTimeItem = document.getElementById("summaryDepTimeItem");
    if (depTimeItem) depTimeItem.style.display = booking.departureTime ? "" : "none";
    if (summaryDepTime && booking.departureTime) {
        summaryDepTime.textContent = booking.departureTime + fmtUtc(booking.departureUtcOffset, booking.departureTimeZoneId);
    }

    const showArrDate = !!booking.arrivalDate;
    const arrDateItem = document.getElementById("summaryArrDateItem");
    if (arrDateItem) arrDateItem.style.display = showArrDate ? "" : "none";
    if (summaryArrDate && showArrDate) summaryArrDate.textContent = booking.arrivalDate;

    const arrTimeItem = document.getElementById("summaryArrTimeItem");
    if (arrTimeItem) arrTimeItem.style.display = booking.arrivalTime ? "" : "none";
    if (summaryArrTime && booking.arrivalTime) {
        summaryArrTime.textContent = booking.arrivalTime + fmtUtc(booking.arrivalUtcOffset, booking.arrivalTimeZoneId);
    }

    // ── Return Flight section (round-trip only) ───────────────────────
    // Reads from booking.returnFlight which was written by flight_booking.js
    // SELECT FLIGHT handler when flight.returnLeg exists on the flight object.
    const retSection = document.getElementById("summaryReturnSection");
    const ret        = booking.returnFlight;
    const showReturn = booking.tripType === "round-trip" && !!ret;

    // Show the "DEPARTURE FLIGHT" heading only when there is also a return section
    const depHeading = document.getElementById("summaryDepartureHeading");
    if (depHeading) depHeading.style.display = showReturn ? "" : "none";

    if (retSection) retSection.style.display = showReturn ? "" : "none";

    if (showReturn && ret) {
        const setEl = (id, val) => {
            const el = document.getElementById(id);
            if (el) el.textContent = val || "—";
        };

        setEl("summaryRetDepAirport", getAirportDisplay(ret.departureAirport));
        setEl("summaryRetDepDate",    ret.flightDate || "—");
        setEl("summaryRetDepTime",    ret.departureTime
            ? ret.departureTime + fmtUtc(ret.departureUtcOffset, ret.departureTimeZoneId)
            : "—");

        setEl("summaryRetArrAirport", getAirportDisplay(ret.arrivalAirport));
        setEl("summaryRetArrDate",    ret.arrivalDate || ret.flightDate || "—");
        setEl("summaryRetArrTime",    ret.arrivalTime
            ? ret.arrivalTime + fmtUtc(ret.arrivalUtcOffset, ret.arrivalTimeZoneId)
            : "—");
    }
}

/* =========================
   PRICE SUMMARY
   Ticket base × passengers + seat-type surcharges.
   Delegates formatting to CurrencyService when loaded.
========================= */
function updatePriceSummary() {
    console.log('━'.repeat(60));
    console.log('[Seat Price Summary] Starting updatePriceSummary...');
    
    const basePricePerSeat = Number(booking.price) || 0;
    console.log('[Seat Price Summary] Base price per seat:', basePricePerSeat);
    console.log('[Seat Price Summary] Required seats:', requiredSeats);
    console.log('[Seat Price Summary] Selected seats:', Array.from(selectedSeats));
    console.log('[Seat Price Summary] Current SEAT_TYPE_EXTRA config:', JSON.stringify(SEAT_TYPE_EXTRA, null, 2));

    // Accumulate seat-type extras for each selected seat
    let totalExtra = 0;
    selectedSeats.forEach(code => {
        console.log(`[Seat Price Calculation] Processing seat: ${code}`);
        
        const el = seatMap.querySelector(`.seat[data-code="${code}"]`);
        console.log(`[Seat Price Calculation]   - Element found?`, !!el);
        
        if (!el) {
            console.warn(`[Seat Price Calculation]   - WARNING: Seat element not found for code ${code}`);
            return;
        }
        
        const seatType = el.dataset.seatType;
        console.log(`[Seat Price Calculation]   - data-seat-type:`, seatType);
        console.log(`[Seat Price Calculation]   - Element dataset:`, JSON.stringify(el.dataset, null, 2));
        
        const extraPrice = SEAT_TYPE_EXTRA[seatType] || 0;
        console.log(`[Seat Price Calculation]   - Looked up SEAT_TYPE_EXTRA["${seatType}"]  =`, extraPrice);
        
        if (extraPrice === 0 && seatType) {
            console.warn(`[Seat Price Calculation]   - WARNING: Price is 0 for seat type "${seatType}"`);
            console.warn(`[Seat Price Calculation]   - Possible reasons:`);
            console.warn(`[Seat Price Calculation]     a) API returned 0 for this seat type`);
            console.warn(`[Seat Price Calculation]     b) Seat type "${seatType}" not found in SEAT_TYPE_EXTRA`);
            console.warn(`[Seat Price Calculation]     c) API data was not loaded`);
            console.warn(`[Seat Price Calculation]   - Available seat types in SEAT_TYPE_EXTRA:`, Object.keys(SEAT_TYPE_EXTRA));
        }
        
        totalExtra += extraPrice;
        console.log(`[Seat Price Calculation]   - Added ${extraPrice} to total. Running total: ${totalExtra}`);
    });

    const baseTotal  = basePricePerSeat * requiredSeats;
    const grandTotal = baseTotal + totalExtra;
    
    console.log('[Seat Price Summary] Calculation results:');
    console.log('[Seat Price Summary]   - Base total (price × seats):', baseTotal);
    console.log('[Seat Price Summary]   - Total seat extras:', totalExtra);
    console.log('[Seat Price Summary]   - Grand total:', grandTotal);

    const fmt = window.CurrencyService
        ? v => CurrencyService.format(v)
        : v => `$${v.toFixed(2)}`;

    console.log('[Seat Price Summary] Updating UI elements...');
    
    if (ticketPrice) {
        ticketPrice.textContent = fmt(baseTotal);
        console.log('[Seat Price Summary]   - ticketPrice updated to:', ticketPrice.textContent);
    }
    
    if (seatFee) {
        seatFee.textContent = fmt(totalExtra);
        console.log('[Seat Price Summary]   - seatFee updated to:', seatFee.textContent);
    }
    
    if (totalPrice) {
        totalPrice.textContent = fmt(grandTotal);
        console.log('[Seat Price Summary]   - totalPrice updated to:', totalPrice.textContent);
    }
    
    console.log('[Seat Price Summary] Update complete');
    console.log('━'.repeat(60));
}


/* =========================
   PASSENGER TRACKER RENDER
   Draws one pill per passenger above the seat map.
   • pax-active   — the passenger currently being assigned (gold)
   • pax-assigned — already has a seat (dark navy)
   • neither      — unassigned, not active (white/outlined)
   Clicking a pill makes that passenger the active one so the user can
   re-assign a different seat without first deselecting.
========================= */
function renderPassengerTracker() {
    const tracker = document.getElementById("passengerTracker");
    if (!tracker) return;
    const t = window.translations || {};
    const paxLabel  = t.seat_selection_passenger       || "Passenger";
    const noSeat    = t.seat_selection_seat_not_selected || "—";

    tracker.innerHTML = "";
    passengerSeatMap.forEach((pax, idx) => {
        const row = document.createElement("div");
        row.className = "pax-tracker-row";
        if (idx === activePassengerIndex) row.classList.add("pax-active");
        else if (pax.seatNumber)          row.classList.add("pax-assigned");

        row.innerHTML = `
            <span class="pax-name">${paxLabel} ${pax.passengerNumber}</span>
            <span class="pax-seat-badge">${pax.seatNumber || noSeat}</span>
        `;

        // Clicking a pill makes that passenger active so the user can
        // change their seat without manually deselecting first.
        row.addEventListener("click", () => {
            activePassengerIndex = idx;
            renderPassengerTracker();
        });

        tracker.appendChild(row);
    });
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
   Per-passenger assignment model:
   • Each click assigns the clicked seat to the currently active passenger.
   • After assignment, activePassengerIndex advances to the next unassigned
     passenger automatically.
   • Clicking an already-selected seat deselects it and clears that
     passenger's assignment.  The active passenger reverts to the one
     who owned that seat so the user can immediately pick a new one.
   • Cannot assign the same seat to two passengers.
   • Cannot select more seats than there are passengers.
========================= */
function handleSeatClick(seatEl, code) {
    const status = seatStatuses[code];

    // Block permanently-occupied seats unconditionally.
    if (status === "occupied") return;

    // Block reserved seats (permanently booked after payment).
    if (status === "reserved") return;

    // Block pending seats held by ANOTHER user.
    if (status === "pending" && !selectedSeats.has(code)) return;

    // Require authentication
    const token = localStorage.getItem("access_token");
    if (!token) {
        const returnUrl = encodeURIComponent(window.location.href);
        window.location.href = `../../pages/auth/login.html?returnUrl=${returnUrl}`;
        return;
    }

    if (window.BookingSession) BookingSession.resetActivity();

    if (selectedSeats.has(code)) {
        // ── Deselect: find which passenger owns this seat and clear them ──
        const ownerIdx = passengerSeatMap.findIndex(p => p.seatNumber === code);

        seatEl.classList.remove("selected", "pending", "occupied", "reserved");
        selectedSeats.delete(code);
        selectedSeatObjects.delete(code);
        releaseSeatOnServer(code).catch(e =>
            console.warn("[SeatHub] Release failed:", e));

        if (ownerIdx !== -1) {
            passengerSeatMap[ownerIdx].seatNumber = null;
            // Make the now-unassigned passenger the active one so the user
            // can immediately pick a replacement seat.
            activePassengerIndex = ownerIdx;
        }
    } else {
        // ── Select: assign to the active passenger ────────────────────
        // If all passengers already have seats, do nothing — user must
        // first deselect a seat to free up an assignment slot.
        if (activePassengerIndex === null) return;

        // Also block if quota is already full (safety guard)
        if (selectedSeats.size >= requiredSeats) return;

        seatEl.classList.add("selected");
        selectedSeats.add(code);

        // Store the full object: seatId comes from the DOM element (stamped
        // by renderSeatMap from seatIdMap) or falls back to seatIdMap directly.
        const seatIdRaw = seatEl.dataset.seatId || seatIdMap[code];
        const seatId    = seatIdRaw ? Number(seatIdRaw) : null;
        selectedSeatObjects.set(code, {
            seatId:    seatId,
            seatCode:  code,
            cabinClass: booking.cabinClass
        });

        holdSeatOnServer(code).catch(e =>
            console.warn("[SeatHub] Hold failed:", e));

        // Assign to the active passenger
        passengerSeatMap[activePassengerIndex].seatNumber = code;

        // Advance to the next unassigned passenger
        const nextIdx = passengerSeatMap.findIndex(
            (p, i) => i !== activePassengerIndex && !p.seatNumber
        );
        activePassengerIndex = nextIdx === -1 ? null : nextIdx;
    }

    renderPassengerTracker();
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
    console.log('[Seat Selection] renderSeatMap called');
    console.log('[Seat Selection] Cabin data:', cabin ? JSON.stringify(cabin, null, 2) : 'null');
    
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
    
    console.log('[Seat Selection] Cabin configuration:');
    console.log('[Seat Selection]   - Layout:', cabin.layout);
    console.log('[Seat Selection]   - Seat letters:', letters);
    console.log('[Seat Selection]   - Aisle seats:', aisle);
    console.log('[Seat Selection]   - Middle seats:', middle);
    console.log('[Seat Selection]   - Rows:', cabin.rows);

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
                
                // Log first few seats for debugging
                if (row === 1) {
                    console.log(`[Seat Selection] Seat ${code}: letter="${letter}", letterIdx=${letterIdx}, seatType="${seatType}"`);
                }

                // ── Build element ──────────────────────────────────
                const seatEl = document.createElement("div");
                seatEl.className        = "seat";
                seatEl.dataset.code     = code;
                seatEl.dataset.row      = row;
                seatEl.dataset.letter   = letter;
                seatEl.dataset.seatType = seatType;
                // Stamp the DB id so handleSeatClick can read it without
                // a second API call. May be empty string if map not yet loaded.
                seatEl.dataset.seatId   = seatIdMap[code] ?? "";
                seatEl.textContent      = letter;

                // ── Apply backend-driven status ────────────────────
                // If this seat is in the current user's own selection, show
                // it as "selected" (blue) regardless of backend status — the
                // backend says "pending" because WE hold it, but from our
                // perspective it should look selected, not blocked.
                const backendStatus = seatStatuses[code];

                if (!selectedSeats.has(code)) {
                    if (backendStatus === "reserved") {
                        seatEl.classList.add("reserved");
                    } else if (backendStatus === "occupied") {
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
    const latestBooking = JSON.parse(localStorage.getItem("selectedBooking")) || {};

    let seatExtraUsd = 0;
    selectedSeats.forEach(code => {
        const el = seatMap.querySelector(`.seat[data-code="${code}"]`);
        if (el) seatExtraUsd += SEAT_TYPE_EXTRA[el.dataset.seatType] || 0;
    });

    // ── selectedSeats: array of { seatId, seatCode, cabinClass } ──────
    // check_out.js reads seatCode for display and seatId for reservation.
    latestBooking.selectedSeats  = Array.from(selectedSeats).map(code => {
        const obj = selectedSeatObjects.get(code);
        return obj
            ? { seatId: obj.seatId, seatCode: code, cabinClass: obj.cabinClass }
            : { seatId: null,       seatCode: code, cabinClass: booking.cabinClass };
    });
    latestBooking.seatExtraTotal = seatExtraUsd;

    // ── New per-passenger assignment (extras.js + check_out.js future) ─
    // Ordered by passengerNumber so index i always matches passenger i+1.
    latestBooking.passengerSeatAssignments = passengerSeatMap.map(p => ({
        passengerNumber: p.passengerNumber,
        seatNumber:      p.seatNumber || null
    }));

    // Initialise extras only when they genuinely don't exist yet.
    if (!latestBooking.passengerExtras || latestBooking.passengerExtras.length === 0) {
        // extras.js will build this from passengerSeatAssignments;
        // we initialise it here so it has the correct seat for each passenger.
        latestBooking.passengerExtras = passengerSeatMap.map(p => ({
            passengerIndex: p.passengerNumber - 1,
            seat:           p.seatNumber || "",
            baggage:        [],
            meal:           null,
            assistance:     null
        }));
        latestBooking.extrasBaseTotal = 0;
    } else {
        // Update seat codes on existing passengerExtras entries (back navigation)
        passengerSeatMap.forEach(p => {
            const paxEntry = latestBooking.passengerExtras[p.passengerNumber - 1];
            if (paxEntry) paxEntry.seat = p.seatNumber || "";
        });
    }

    if (!latestBooking.extras) {
        latestBooking.extras = { baggage: null, meal: null, assistance: null };
    }

    localStorage.setItem("selectedBooking", JSON.stringify(latestBooking));

    sessionStorage.setItem("seat_nav_target", "booking_flow");
    window.location.href = "../services/extras/extras.html";
});



/* =========================
   LOAD SEAT TYPE PRICING FROM API
========================= */
async function loadSeatTypePricing() {
    console.log('='.repeat(60));
    console.log('[Seat Pricing] Starting loadSeatTypePricing...');
    console.log('[Seat Pricing] Using apiFetch for: /seattypepricing');
    
    try {
        const response = await apiFetch('/seattypepricing');
        
        console.log('[Seat Pricing] Response received');
        console.log('[Seat Pricing] Response:', response);
        
        if (!response || !response.ok) {
            console.warn("[Seat Pricing] Failed to load seat type pricing, using defaults");
            console.log('[Seat Pricing] SEAT_TYPE_EXTRA remains at defaults:', SEAT_TYPE_EXTRA);
            console.log('='.repeat(60));
            return;
        }

        const result = await response.json();
        console.log('[Seat Pricing] Raw API Response:', JSON.stringify(result, null, 2));
        console.log('[Seat Pricing] Response type:', typeof result);
        console.log('[Seat Pricing] Response has "data" property?', 'data' in result);
        console.log('[Seat Pricing] Response has "success" property?', 'success' in result);
        
        // Extract data array from API response
        // API returns: { success: true, message: "...", data: [...] }
        const pricingData = result.data || [];
        
        console.log('[Seat Pricing] Extracted pricingData:', JSON.stringify(pricingData, null, 2));
        console.log('[Seat Pricing] Is array?', Array.isArray(pricingData));
        console.log('[Seat Pricing] Array length:', pricingData.length);

        // Map API response to SEAT_TYPE_EXTRA object
        pricingData.forEach((item, index) => {
            console.log(`[Seat Pricing] Processing item ${index}:`, JSON.stringify(item, null, 2));
            console.log(`[Seat Pricing]   - seatType:`, item.seatType);
            console.log(`[Seat Pricing]   - price:`, item.price);
            console.log(`[Seat Pricing]   - currency:`, item.currency);
            
            const seatType = item.seatType.toLowerCase();
            console.log(`[Seat Pricing]   - normalized seatType:`, seatType);
            
            SEAT_TYPE_EXTRA[seatType] = item.price;
            console.log(`[Seat Pricing]   - Set SEAT_TYPE_EXTRA["${seatType}"] =`, item.price);
        });

        console.log('[Seat Pricing] ✅ Pricing loaded successfully:');
        console.log('[Seat Pricing]   - Window:', SEAT_TYPE_EXTRA.window);
        console.log('[Seat Pricing]   - Middle:', SEAT_TYPE_EXTRA.middle);
        console.log('[Seat Pricing]   - Aisle:', SEAT_TYPE_EXTRA.aisle);
        console.log('='.repeat(60));
    } catch (error) {
        console.error("[Seat Pricing] ERROR:", error);
        console.error("[Seat Pricing] Error stack:", error.stack);
        console.log('[Seat Pricing] SEAT_TYPE_EXTRA remains at defaults:', SEAT_TYPE_EXTRA);
        console.log('='.repeat(60));
        // Keep default values (all zeros)
    }
}


/* =========================
   INIT
========================= */
async function init() {
    try {
        // Load seat type pricing configuration from API
        await loadSeatTypePricing();
        
        await loadAirports();
        updateBookingSummary();

        aircraftData = await loadAircraft();

        // ── Start the booking session inactivity timer ────────────────
        // Called here (after confirming a booking exists) so the timer
        // begins the moment the user first enters Seat Selection and
        // resumes correctly on F5 / bfcache restore / back navigation.
        if (window.BookingSession) BookingSession.start();

        // ── Connect SignalR BEFORE fetching the REST seat map ─────────
        // Joining the flight group first ensures we receive any
        // SeatStatusChanged events that fire while the REST call is
        // in-flight.  Without this, there is a window between the REST
        // response and the SignalR connect where User A could lock a seat
        // and User B would miss the broadcast, leaving that seat gray.
        await connectSignalR();

        // Now fetch the authoritative seat state from the REST endpoint.
        // Any SeatStatusChanged events received during or after this call
        // will be applied on top of this snapshot.
        await loadSeatStatuses();

        // ── Passenger-count reservation + capacity gate ───────────────
        // Reserve this user's passenger count in the cabin immediately upon
        // entering Seat Selection.  The backend calculates:
        //   remaining = CabinCapacity − active PassengerReservations − confirmed seats
        // If remaining < passengers, entry is blocked BEFORE any seat is selected.
        // This is the authoritative gate — seat-level availability is secondary.
        try {
            const paxRes = await apiFetch(
                `/seats/flight/${booking.flightId}/passenger-reservation`,
                {
                    method: "POST",
                    body: JSON.stringify({
                        CabinClass:     booking.cabinClass,
                        PassengerCount: requiredSeats
                    })
                }
            );

            if (paxRes && paxRes.status === 409) {
                // Cabin cannot accommodate this booking's passenger count
                const body = await paxRes.json().catch(() => ({}));
                const remaining = body.remainingCapacity ?? 0;
                const t = window.translations;
                const cabinMap = {
                    "Economy":         t?.seat_selection_cabin_economy         || "Economy",
                    "PremiumEconomy": t?.seat_selection_cabin_premium_economy || "Premium Economy",
                    "Business":        t?.seat_selection_cabin_business        || "Business",
                    "First":           t?.seat_selection_cabin_first           || "First Class"
                };
                const cabinLabel = cabinMap[booking.cabinClass] || booking.cabinClass;
                const msg = (
                    t?.seat_selection_capacity_exceeded ||
                    "Only {available} seat(s) remaining in {cabin}. Please reduce your passenger count or choose a different cabin."
                )
                    .replace("{available}", remaining)
                    .replace("{cabin}", cabinLabel);

                if (seatMap) {
                    seatMap.innerHTML =
                        `<p class="seat-map-message capacity-error">${msg}</p>`;
                }
                if (continueButton) continueButton.disabled = true;
                return; // Abort — cabin is full for this passenger count
            }
            // Non-409 non-ok (e.g. 401 unauthenticated): allow through —
            // the reservation will be skipped but the seat map still renders.
            // Authenticated users get the full gate; unauthenticated users
            // are blocked later when they try to hold a seat.
        } catch {
            // Network error — allow through rather than hard-blocking
        }

        // ── Ownership restore from server ─────────────────────────────
        // loadSeatStatuses() already repopulated selectedSeats from the
        // server's isOwnedByCurrentUser flag.  The code below handles
        // the narrow edge case where localStorage has a seat that the
        // server no longer marks as owned (hold expired or race condition).
        //
        // Four cases after loadSeatStatuses():
        //   a. code in selectedSeats (server confirmed ownership)
        //      → hold is still active — render blue, no action needed
        //   b. code in booking.selectedSeats but NOT in selectedSeats,
        //      AND serverStatus is "reserved" / "occupied"
        //      → taken by another user — do not re-add
        //   c. code in booking.selectedSeats but NOT in selectedSeats,
        //      AND serverStatus is absent / "available"
        //      → hold expired — re-request
        //   d. code in booking.selectedSeats but NOT in selectedSeats,
        //      AND serverStatus is "pending" (another user's hold)
        //      → seat was grabbed — do not add
        const prevSeats = (booking.selectedSeats || [])
            .filter(code => !selectedSeats.has(code)); // skip server-confirmed seats

        if (prevSeats.length > 0) {
            const reHoldPromises = [];
            const toRemove = [];

            prevSeats.forEach(code => {
                const serverStatus = seatStatuses[code]; // undefined = available

                if (serverStatus === "reserved" || serverStatus === "occupied"
                        || serverStatus === "pending") {
                    // Taken by another user, or held by someone else — cannot restore
                    toRemove.push(code);
                } else if (!serverStatus || serverStatus === "available") {
                    // Hold expired — re-request and add back to selectedSeats
                    reHoldPromises.push(
                        holdSeatOnServer(code)
                            .then(() => selectedSeats.add(code))
                            .catch(() => {
                                console.warn(`[SeatSelection] Re-hold failed for ${code}, removing.`);
                                toRemove.push(code);
                            })
                    );
                }
            });

            if (reHoldPromises.length > 0) await Promise.allSettled(reHoldPromises);
            // toRemove entries stay absent from selectedSeats — nothing to delete
        }

        // Backend returns cabins as an array; find the one matching the booked cabin class.
        console.log('[Seat Selection] Looking for cabin...');
        console.log('[Seat Selection]   - booking.cabinClass:', booking.cabinClass);
        console.log('[Seat Selection]   - aircraftData.cabins:', aircraftData.cabins);
        console.log('[Seat Selection]   - Available cabin classes:', 
            (aircraftData.cabins || []).map(c => c.cabinClass));
        
        cabinData = (aircraftData.cabins || [])
            .find(c => c.cabinClass === booking.cabinClass) || null;
        
        console.log('[Seat Selection] ✅ Cabin found:', cabinData ? cabinData.cabinClass : 'null');
        if (!cabinData) {
            console.error('[Seat Selection] ❌ Cabin NOT found!');
            console.error('[Seat Selection]   - Looking for:', booking.cabinClass);
            console.error('[Seat Selection]   - Available:', 
                (aircraftData.cabins || []).map(c => c.cabinClass).join(', '));
        }
        
        renderSeatMap(cabinData);
        renderPassengerTracker();
        updatePriceSummary();
        updateSelectedCount();

        // SignalR was already connected at the start of init() — no-op here.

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
    renderPassengerTracker();
    updatePriceSummary();
    updateSelectedCount();
    // Re-apply locale-aware uppercase to flight section headings.
    // language.js sets textContent via data-lang; we then uppercase it here
    // using the locale-aware API so AZ: i → İ (not I).
    _applyLocaleUpperCaseHeadings();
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
 *
 * loadSeatStatuses() already clears and repopulates selectedSeats from
 * the server's isOwnedByCurrentUser flag — no manual re-hold loop needed
 * for the bfcache case.  The only action required here is to re-request
 * holds for seats that show as available on the server (hold expired
 * while the page was frozen) but are in selectedSeats after the restore.
 */
async function reloadSeatAvailability() {
    try {
        console.log("[SeatSelection] bfcache resume — reloading seat availability.");

        // loadSeatStatuses() clears selectedSeats and repopulates it from
        // isOwnedByCurrentUser, so after this call:
        //   • selectedSeats contains only server-confirmed own seats
        //   • seatStatuses reflects everyone's current hold state
        await loadSeatStatuses();

        // For each server-confirmed owned seat, check whether the hold is
        // still active.  If the server returned it as owned, status will be
        // "pending" → no action.  If the hold expired (status absent or
        // "available") during the bfcache freeze, re-request it.
        const toRemove = [];
        const reHoldPromises = [];

        selectedSeats.forEach(code => {
            const serverStatus = seatStatuses[code];

            if (serverStatus === "reserved" || serverStatus === "occupied") {
                // Confirmed by another booking while page was frozen — drop
                toRemove.push(code);
            } else if (!serverStatus || serverStatus === "available") {
                // Hold expired — re-request
                reHoldPromises.push(
                    holdSeatOnServer(code).catch(() => {
                        console.warn(`[SeatSelection] bfcache re-hold failed for ${code}, removing.`);
                        toRemove.push(code);
                    })
                );
            }
            // "pending" → hold still active, no action needed
        });

        if (reHoldPromises.length > 0) await Promise.allSettled(reHoldPromises);
        toRemove.forEach(code => selectedSeats.delete(code));

        renderSeatMap(cabinData);
        renderPassengerTracker();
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
            await _hubConnection.invoke("JoinFlight", booking.flightId, booking.cabinClass);
            console.log("[SeatHub] Reconnected after bfcache restore.");
        } catch (e) {
            console.warn("[SeatHub] Reconnect after bfcache failed:", e);
        }
    } else if (state === signalR.HubConnectionState.Connected) {
        // Already reconnected by withAutomaticReconnect — re-join the group
        // because withAutomaticReconnect does NOT re-join groups automatically.
        try {
            await _hubConnection.invoke("JoinFlight", booking.flightId, booking.cabinClass);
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


/* =========================
   FLOW-EXIT HOLD RELEASE — pagehide
   ─────────────────────────────────────────────────────────────────────
   Releases all temporary seat holds when the user leaves the booking
   flow entirely (e.g. navigates to the home page or closes the tab).

   Must NOT release holds when:
     • F5 / browser reload         (event.persisted=false, navType="reload")
     • bfcache restore             (event.persisted=true)
     • Back to flight_booking.html (seat_nav_target="booking_flow")
     • Continue to extras.html     (seat_nav_target="booking_flow")

   Uses sendBeacon so the request fires even after the page is gone.
   sendBeacon is fire-and-forget — no response handling needed.
========================= */

/**
 * Build the beacon URL for releasing a single seat hold.
 * Matches the REST endpoint: DELETE /api/seats/flight/{id}/hold/{code}?cabinClass=…
 * sendBeacon only supports POST, so we POST to a dedicated release-all endpoint
 * if available — otherwise fall back to individual beacon calls.
 *
 * Since the backend DELETE endpoint requires auth, we include the JWT in the
 * request body as a workaround (sendBeacon cannot set Authorization headers).
 * The backend already validates via the cookie or JWT in the body for beacon calls.
 *
 * Approach: call the existing REST DELETE endpoint for each seat using
 * fetch(keepalive:true) instead of sendBeacon, which DOES support custom headers
 * and is the modern replacement for sendBeacon in service contexts.
 */
function releaseAllHoldsBeacon() {
    const token = localStorage.getItem("access_token");
    if (!token) return; // not authenticated — nothing to release

    const flightId   = booking.flightId;
    const cabinClass = booking.cabinClass || "Economy";
    const seats      = Array.from(selectedSeats);

    // ── Release individual seat holds ─────────────────────────────────
    seats.forEach(code => {
        const url = `${window.API_BASE_URL}/seats/flight/${flightId}/hold/` +
                    `${encodeURIComponent(code)}?cabinClass=${encodeURIComponent(cabinClass)}`;
        fetch(url, {
            method:    "DELETE",
            keepalive: true,
            headers:   { "Authorization": `Bearer ${token}` }
        }).catch(() => {});
    });

    // ── Release passenger-count reservation ───────────────────────────
    // This frees the cabin capacity slot immediately so other users
    // can enter Seat Selection for this flight+cabin.
    fetch(
        `${window.API_BASE_URL}/seats/flight/${flightId}/passenger-reservation` +
        `?cabinClass=${encodeURIComponent(cabinClass)}`,
        {
            method:    "DELETE",
            keepalive: true,
            headers:   { "Authorization": `Bearer ${token}` }
        }
    ).catch(() => {});

    // ── Clear seatSessionActive so the Forward button hides on return ─
    try {
        const stored = JSON.parse(localStorage.getItem("selectedBooking") || "null");
        if (stored) {
            stored.seatSessionActive = false;
            localStorage.setItem("selectedBooking", JSON.stringify(stored));
        }
    } catch { /* ignore */ }

    console.log(`[SeatSelection] Flow-exit: releasing ${seats.length} hold(s) + passenger reservation.`);
}

window.addEventListener("pagehide", (event) => {
    // bfcache freeze — page may be restored; keep all holds
    if (event.persisted) return;

    // Check if this is a booking-flow navigation (back or continue).
    // Both backButton and continueButton set this flag before navigating.
    const navTarget = sessionStorage.getItem("seat_nav_target");
    sessionStorage.removeItem("seat_nav_target");

    if (navTarget === "booking_flow") return; // internal navigation — keep holds

    // Distinguish F5 / reload from genuine external navigation.
    // performance.getEntriesByType("navigation")[0].type === "reload" on F5.
    // Falls back gracefully if the Performance API is unavailable.
    try {
        const navEntry = performance?.getEntriesByType?.("navigation")?.[0];
        if (navEntry?.type === "reload") return; // F5 — keep holds
    } catch {
        // Performance API unavailable — assume not a reload and proceed
    }

    // User left the booking flow completely — release all temporary holds
    releaseAllHoldsBeacon();
});


init();

/* ── Locale-aware uppercase for flight section headings ───────────────────
   CSS text-transform:uppercase was removed from .summary-section-heading
   because browsers cannot apply locale-specific casing rules in CSS.
   This function applies toLocaleUpperCase("az-AZ") when the active language
   is Azerbaijani so that i → İ (not I). EN and RU use standard toUpperCase.
   It runs after languageChanged so the data-lang text is already set.
   ────────────────────────────────────────────────────────────────────────── */
function _applyLocaleUpperCaseHeadings() {
    const lang   = localStorage.getItem("lang") || "en";
    const locale = lang === "az" ? "az-AZ" : lang === "tr" ? "tr-TR" : "en";
    document.querySelectorAll(".summary-section-heading").forEach(el => {
        if (el.textContent) el.textContent = el.textContent.toLocaleUpperCase(locale);
    });
}

// Apply on initial load (language.js fires languageChanged before init() resolves,
// but adding a small deferred call covers any timing edge cases).
document.addEventListener("languageChanged", _applyLocaleUpperCaseHeadings, { once: false });
