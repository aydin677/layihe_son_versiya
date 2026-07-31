/**
 * Booking Session — inactivity lifecycle manager
 * =================================================
 * A single booking session spans Seat Selection → Extras → Checkout.
 * It is identified by { flightId, cabinClass } stored on selectedBooking.
 *
 * The session expires after INACTIVITY_MS of no meaningful user action.
 * The timer is based on a localStorage timestamp so it survives page
 * navigation, F5 reloads, and bfcache restores without resetting.
 *
 * On expiry the module:
 *   1. Releases all temporary seat holds via keepalive fetch.
 *   2. Releases the cabin passenger reservation via keepalive fetch.
 *   3. Clears selectedBooking from localStorage.
 *   4. Sets sessionStorage.sessionExpired = "1" so flight_booking.js
 *      can show the timeout modal after the redirect.
 *   5. Redirects to flight_booking.html.
 *
 * Public API
 * ----------
 *   BookingSession.start()         — begin / resume timer (call on page load)
 *   BookingSession.stop()          — cancel timer (call after payment success)
 *   BookingSession.resetActivity() — record user activity (call on interactions)
 *
 * None of the following resets or destroys the session:
 *   F5, browser back/forward, bfcache restore, navigation between
 *   seat_selection ↔ extras ↔ checkout ↔ flight_booking.
 */

(function () {
    'use strict';

    const INACTIVITY_MS  = 5 * 60 * 1000;   // 5 minutes
    const CHECK_INTERVAL = 30 * 1000;        // check every 30 s
    const LS_ACTIVITY    = "bookingSession_lastActivity";
    const SS_EXPIRED     = "sessionExpired";

    let _intervalId = null;

    // ── Path helpers ──────────────────────────────────────────────────

    /**
     * Return the relative path to flight_booking.html from the current page.
     * Works from any depth inside pages/ because we always go up to pages/
     * then down to flight_booking/flight_booking.html.
     */
    function flightBookingUrl() {
        const path = window.location.pathname.toLowerCase();
        if (path.includes("/pages/flight_booking/"))
            return "flight_booking.html";                              // already here
        if (path.includes("/pages/services/extras/"))
            return "../../../pages/flight_booking/flight_booking.html";
        if (path.includes("/pages/services/"))
            return "../../pages/flight_booking/flight_booking.html";  // seat_selection, my_bookings, etc.
        if (path.includes("/pages/check_out/"))
            return "../../pages/flight_booking/flight_booking.html";
        // fallback
        return "../../pages/flight_booking/flight_booking.html";
    }

    // ── Core expiry logic ─────────────────────────────────────────────

    function expire() {
        _stop();

        const stored = JSON.parse(localStorage.getItem("selectedBooking") || "null");
        const token  = localStorage.getItem("access_token");

        if (stored && token) {
            const flightId   = stored.flightId;
            const cabinClass = encodeURIComponent(stored.cabinClass || "Economy");
            const seats      = Array.isArray(stored.selectedSeats) ? stored.selectedSeats : [];
            const base       = window.API_BASE_URL || "http://localhost:5123/api";
            const headers    = { "Authorization": `Bearer ${token}` };

            // Release individual seat holds
            seats.forEach(code => {
                fetch(
                    `${base}/seats/flight/${flightId}/hold/${encodeURIComponent(code)}?cabinClass=${cabinClass}`,
                    { method: "DELETE", keepalive: true, headers }
                ).catch(() => {});
            });

            // Release cabin passenger reservation
            fetch(
                `${base}/seats/flight/${flightId}/passenger-reservation?cabinClass=${cabinClass}`,
                { method: "DELETE", keepalive: true, headers }
            ).catch(() => {});
        }

        // ── Wipe ALL temporary booking state from localStorage ────────
        // selectedBooking contains: flightId, selectedSeats, passengers_data,
        // extras, seatExtraTotal, extrasBaseTotal, payment, seatSessionActive.
        // Removing it destroys the entire session snapshot in one operation.
        localStorage.removeItem("selectedBooking");

        // pendingBooking is a pre-auth copy of selectedBooking written by
        // flight_booking.js when the user clicks "Select Flight" while logged out.
        // If it still exists at timeout, login.js would restore it into
        // selectedBooking after the user logs in — reviving a dead session.
        // Clear it here so the dead session cannot be resurrected.
        localStorage.removeItem("pendingBooking");

        // Clear the activity timestamp (the timer key).
        localStorage.removeItem(LS_ACTIVITY);

        // Mark as expired for the flight_booking.js timeout modal.
        sessionStorage.setItem(SS_EXPIRED, "1");

        // Redirect to flight booking
        window.location.href = flightBookingUrl();
    }

    function _check() {
        const raw = localStorage.getItem(LS_ACTIVITY);
        if (!raw) return; // timer not active on this session

        // Only check if there is an active booking session
        const stored = JSON.parse(localStorage.getItem("selectedBooking") || "null");
        if (!stored?.flightId) {
            _stop();
            return;
        }

        const elapsed = Date.now() - parseInt(raw, 10);
        if (elapsed >= INACTIVITY_MS) {
            expire();
        }
    }

    function _stop() {
        if (_intervalId !== null) {
            clearInterval(_intervalId);
            _intervalId = null;
        }
    }

    // ── Public API ────────────────────────────────────────────────────

    const BookingSession = {
        /**
         * Start or resume the inactivity timer.
         * Call this once on page load for every booking-flow page.
         * Safe to call multiple times — clears any previous interval.
         */
        start() {
            // Only run if there is an active booking session
            const stored = JSON.parse(localStorage.getItem("selectedBooking") || "null");
            if (!stored?.flightId) return;

            // Initialise timestamp if not set (first entry to seat selection)
            if (!localStorage.getItem(LS_ACTIVITY)) {
                localStorage.setItem(LS_ACTIVITY, String(Date.now()));
            }

            _stop(); // clear any existing interval before starting a new one
            _intervalId = setInterval(_check, CHECK_INTERVAL);

            // Also check immediately in case the tab was inactive for a long time
            _check();
        },

        /**
         * Stop the inactivity timer (call after successful payment).
         * Also clears the activity timestamp.
         */
        stop() {
            _stop();
            localStorage.removeItem(LS_ACTIVITY);
        },

        /**
         * Record meaningful user activity and reset the inactivity clock.
         * Call this from: seat clicks, extras selection, checkout interactions,
         * any booking navigation button press.
         */
        resetActivity() {
            const stored = JSON.parse(localStorage.getItem("selectedBooking") || "null");
            if (!stored?.flightId) return;
            localStorage.setItem(LS_ACTIVITY, String(Date.now()));
        },

        /**
         * True if the previous session expired (set in sessionStorage by expire()).
         * Consumed by flight_booking.js to show the timeout modal.
         */
        wasExpired() {
            return sessionStorage.getItem(SS_EXPIRED) === "1";
        },

        /**
         * Clear the expired flag after the user has acknowledged the modal.
         */
        clearExpiredFlag() {
            sessionStorage.removeItem(SS_EXPIRED);
        }
    };

    window.BookingSession = BookingSession;
})();
