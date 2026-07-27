/**
 * Flight Service
 * ================
 * High-level flight operations and business logic.
 * Uses FlightsAPI for backend communication.
 *
 * Backend FlightResponse DTO shape (camelCase):
 *   flight.id, flight.airline, flight.flightNumber, flight.flightDate
 *   flight.route.from, flight.route.to
 *   flight.schedule.departureTime, flight.schedule.arrivalTime, flight.schedule.durationMinutes
 *   flight.prices.currency, flight.prices.economy, flight.prices.premiumEconomy,
 *                           flight.prices.business, flight.prices.first
 *   flight.aircraft          — plain string (model name)
 *   flight.stops, flight.status, flight.selectedClassPrice
 *   flight.availableSeats, flight.totalSeats
 */

const FlightService = {

    // ── Search ────────────────────────────────────────────────────────────

    /**
     * Search for flights.
     * @param {Object} criteria - { from, to, departureDate, returnDate?, passengers, cabinClass, tripType }
     * @returns {{ success: boolean, flights: Array, error?: string }}
     */
    async searchFlights(criteria) {
        if (!criteria.from || !criteria.to) {
            return { success: false, flights: [], error: "Departure and arrival airports are required." };
        }
        if (!criteria.departureDate) {
            return { success: false, flights: [], error: "Departure date is required." };
        }
        if (criteria.from === criteria.to) {
            return { success: false, flights: [], error: "Departure and arrival airports must be different." };
        }

        const passengers = parseInt(criteria.passengers) || 1;

        // Field names must match backend FlightSearchRequest DTO exactly
        const searchRequest = {
            fromCode:      criteria.from.toUpperCase(),
            toCode:        criteria.to.toUpperCase(),
            departureDate: criteria.departureDate,
            returnDate:    criteria.returnDate || null,
            passengers:    passengers,
            travelClass:   criteria.cabinClass || "Economy",
            tripType:      criteria.tripType   || "one-way"
        };

        console.log("FINAL SEARCH PAYLOAD:", searchRequest);

        const result = await FlightsAPI.search(searchRequest);

        if (!result.ok) {
            return { success: false, flights: [], error: result.error };
        }

        const sortedFlights = this.sortFlightsByTime(result.flights);
        return { success: true, flights: sortedFlights };
    },

    // ── Price helpers ─────────────────────────────────────────────────────

    /**
     * Get the per-passenger base price (USD) for a cabin class.
     * Reads from flight.prices.* nested object returned by backend.
     * @param {Object} flight - FlightResponse object
     * @param {string} cabinClass - "Economy" | "Premium Economy" | "Business" | "First"
     * @returns {number} Price in USD, 0 if not available
     */
    getFlightPrice(flight, cabinClass = "Economy") {
        const p = flight.prices;
        if (!p) return 0;

        const priceMap = {
            "Economy":         p.economy,
            "Premium Economy": p.premiumEconomy,
            "Business":        p.business,
            "First":           p.first
        };

        return Number(priceMap[cabinClass] ?? p.economy ?? 0);
    },

    /**
     * Get the base currency code from a flight object.
     * @param {Object} flight
     * @returns {string} e.g. "USD"
     */
    getFlightCurrency(flight) {
        return flight.prices?.currency || "USD";
    },

    // ── Sort / filter ─────────────────────────────────────────────────────

    /**
     * Sort flights by departure time (ascending).
     * Reads flight.schedule.departureTime ("HH:mm").
     */
    sortFlightsByTime(flights) {
        return [...flights].sort((a, b) => {
            const tA = a.schedule?.departureTime || "00:00";
            const tB = b.schedule?.departureTime || "00:00";
            return tA.localeCompare(tB);
        });
    },

    /**
     * Filter flights by price range (using selected cabin class).
     */
    filterByPrice(flights, cabinClass, minPrice, maxPrice) {
        return flights.filter(f => {
            const price = this.getFlightPrice(f, cabinClass);
            return price >= minPrice && price <= maxPrice;
        });
    },

    // ── Formatting ────────────────────────────────────────────────────────

    /**
     * Format duration minutes into a localised abbreviated string.
     * Reads abbreviation keys from window.translations (set by language.js):
     *   flight_results_hour_short   → "h" | "s" | "ч"
     *   flight_results_minute_short → "m" | "d" | "м"
     * Falls back to "h" / "m" if translations are not loaded yet.
     *
     * Examples:
     *   150 min, EN → "2h 30m"
     *   150 min, AZ → "2s 30d"
     *   150 min, RU → "2ч 30м"
     *   120 min, EN → "2h"
     *
     * @param {number} minutes
     * @returns {string}  Empty string when minutes is falsy.
     */
    formatDuration(minutes) {
        if (!minutes || minutes <= 0) return "";

        const t  = window.translations || {};
        const hU = t.flight_results_hour_short   || "h";
        const mU = t.flight_results_minute_short || "m";

        const h = Math.floor(minutes / 60);
        const m = minutes % 60;

        return m > 0 ? `${h}${hU} ${m}${mU}` : `${h}${hU}`;
    },

    // ── Availability ──────────────────────────────────────────────────────

    /**
     * Check seat availability via backend.
     */
    async checkSeatAvailability(flightId, passengers) {
        const result = await FlightsAPI.checkAvailability(flightId, passengers);
        if (result.available) {
            return { available: true,  message: `${result.availableSeats} seats available` };
        }
        return {
            available: false,
            message: `Only ${result.availableSeats} seats available for ${passengers} passengers`
        };
    },

    // ── Session storage ───────────────────────────────────────────────────

    /**
     * Save selected flight to sessionStorage for the rest of the booking flow.
     * Stores the raw API object so downstream pages can read all fields.
     * @param {Object} flight - Full FlightResponse from backend
     * @param {string} cabinClass - Selected cabin class
     */
    saveSelectedFlight(flight, cabinClass) {
        const flightData = {
            // Identity
            id:           flight.id,
            flightNumber: flight.flightNumber,
            airline:      flight.airline,
            flightDate:   flight.flightDate,
            status:       flight.status,

            // Route — flight.route.from / flight.route.to
            routeFrom: flight.route?.from || "",
            routeTo:   flight.route?.to   || "",

            // Schedule — flight.schedule.*
            departureTime:   flight.schedule?.departureTime   || "",
            arrivalTime:     flight.schedule?.arrivalTime     || "",
            durationMinutes: flight.schedule?.durationMinutes || 0,

            // Aircraft — plain string
            aircraft: flight.aircraft || "",

            // Prices — keep full prices object for currency conversion
            prices:    flight.prices || {},
            cabinClass: cabinClass,
            selectedPrice: this.getFlightPrice(flight, cabinClass),

            // Seats
            availableSeats: flight.availableSeats,
            totalSeats:     flight.totalSeats
        };

        sessionStorage.setItem("selected_flight", JSON.stringify(flightData));
    },

    /** Get selected flight from sessionStorage. */
    getSelectedFlight() {
        const raw = sessionStorage.getItem("selected_flight");
        return raw ? JSON.parse(raw) : null;
    },

    /** Clear selected flight. */
    clearSelectedFlight() {
        sessionStorage.removeItem("selected_flight");
    },

    /** Get flight details by ID. */
    async getFlightDetails(flightId) {
        if (!flightId) return null;
        return await FlightsAPI.getById(flightId);
    }
};

window.FlightService = FlightService;
