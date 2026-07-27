/**
 * Seat Service
 * =============
 * Seat selection and reservation logic.
 * Uses SeatsAPI for backend communication.
 */

const SeatService = {
    /**
     * Get available seats for a flight and cabin class.
     * @param {number} flightId - Flight ID
     * @param {string} cabinClass - Cabin class
     * @returns {{ success: boolean, seats: Array, error?: string }}
     */
    async getAvailableSeats(flightId, cabinClass) {
        if (!flightId || !cabinClass) {
            return { success: false, seats: [], error: "Flight ID and cabin class are required." };
        }

        const seats = await SeatsAPI.getAvailability(flightId, cabinClass);
        
        if (!seats || seats.length === 0) {
            return { success: false, seats: [], error: "No seats available for this flight." };
        }

        return { success: true, seats };
    },

    /**
     * Check if a specific seat is available.
     * @param {number} seatId - Seat ID
     * @param {number} flightId - Flight ID
     * @returns {boolean} True if available
     */
    async isSeatAvailable(seatId, flightId) {
        const result = await SeatsAPI.checkAvailable(seatId, flightId);
        return result.available;
    },

    /**
     * Reserve seats for passengers.
     * @param {number} flightId - Flight ID
     * @param {number} bookingId - Booking ID
     * @param {Array} seatSelections - Array of { seatId, passengerName }
     * @returns {{ success: boolean, reservations: Array, errors: Array }}
     */
    async reserveSeats(flightId, bookingId, seatSelections) {
        const reservations = [];
        const errors = [];

        for (const selection of seatSelections) {
            const result = await SeatsAPI.reserve({
                flightId,
                bookingId,
                seatId: selection.seatId,
                passengerName: selection.passengerName
            });

            if (result.ok) {
                reservations.push(result.data);
            } else {
                errors.push({
                    seatId: selection.seatId,
                    error: result.error
                });
            }
        }

        return {
            success: errors.length === 0,
            reservations,
            errors
        };
    },

    /**
     * Group seats by row for display.
     * @param {Array} seats - Seat list
     * @returns {Object} Seats grouped by row number
     */
    groupSeatsByRow(seats) {
        const grouped = {};
        
        seats.forEach(seat => {
            if (!grouped[seat.row]) {
                grouped[seat.row] = [];
            }
            grouped[seat.row].push(seat);
        });

        // Sort seats in each row by letter
        Object.keys(grouped).forEach(row => {
            grouped[row].sort((a, b) => a.letter.localeCompare(b.letter));
        });

        return grouped;
    },

    /**
     * Get seat map layout for visualization.
     * @param {Array} seats - Seat list
     * @returns {Array} Seat map with rows and aisles
     */
    getSeatMapLayout(seats) {
        const grouped = this.groupSeatsByRow(seats);
        const rows = Object.keys(grouped).sort((a, b) => parseInt(a) - parseInt(b));
        
        return rows.map(rowNum => ({
            row: parseInt(rowNum),
            seats: grouped[rowNum],
            hasAisle: this.hasAisle(grouped[rowNum])
        }));
    },

    /**
     * Determine if a row has an aisle (for seat layout visualization).
     * @param {Array} rowSeats - Seats in a row
     * @returns {boolean} True if aisle exists
     */
    hasAisle(rowSeats) {
        // Typically aisle is after C or D in narrow-body, after D or E in wide-body
        const letters = rowSeats.map(s => s.letter).sort();
        return letters.length > 3;
    },

    /**
     * Calculate total seat price for selections.
     * @param {Array} seatSelections - Selected seats with pricing
     * @returns {number} Total price
     */
    calculateTotalSeatPrice(seatSelections) {
        return seatSelections.reduce((total, seat) => {
            return total + (seat.extraPrice || 0);
        }, 0);
    },

    /**
     * Get seat type display name.
     * @param {string} seatType - Seat type enum value
     * @returns {string} Display name
     */
    getSeatTypeLabel(seatType) {
        const labels = {
            "Standard": "Standard",
            "ExtraLegroom": "Extra Legroom",
            "Window": "Window",
            "Aisle": "Aisle",
            "Middle": "Middle",
            "Emergency": "Emergency Exit"
        };
        return labels[seatType] || seatType;
    },

    /**
     * Get seat status color for UI.
     * @param {Object} seat - Seat object
     * @returns {string} Color class or hex color
     */
    getSeatStatusColor(seat) {
        if (seat.isReserved || seat.status === "Reserved") {
            return "#dc3545"; // Red - Reserved
        }
        if (seat.status === "Occupied") {
            return "#6c757d"; // Gray - Occupied
        }
        if (!seat.isAvailable || seat.status === "Blocked") {
            return "#ffc107"; // Yellow - Blocked/Unavailable
        }
        return "#28a745"; // Green - Available
    },

    /**
     * Validate seat selection for number of passengers.
     * @param {Array} selectedSeats - Selected seats
     * @param {number} passengerCount - Number of passengers
     * @returns {{ valid: boolean, message: string }}
     */
    validateSeatSelection(selectedSeats, passengerCount) {
        if (selectedSeats.length === 0) {
            return { valid: false, message: "Please select at least one seat." };
        }

        if (selectedSeats.length < passengerCount) {
            return {
                valid: false,
                message: `Please select ${passengerCount} seat(s). Currently selected: ${selectedSeats.length}`
            };
        }

        if (selectedSeats.length > passengerCount) {
            return {
                valid: false,
                message: `You can only select ${passengerCount} seat(s). Currently selected: ${selectedSeats.length}`
            };
        }

        return { valid: true, message: "Seat selection is valid." };
    },

    /**
     * Save selected seats to sessionStorage.
     * @param {Array} seats - Selected seats
     */
    saveSelectedSeats(seats) {
        sessionStorage.setItem("selected_seats", JSON.stringify(seats));
    },

    /**
     * Get selected seats from sessionStorage.
     * @returns {Array} Selected seats
     */
    getSelectedSeats() {
        const data = sessionStorage.getItem("selected_seats");
        return data ? JSON.parse(data) : [];
    },

    /**
     * Clear selected seats from sessionStorage.
     */
    clearSelectedSeats() {
        sessionStorage.removeItem("selected_seats");
    }
};

// Make available globally
window.SeatService = SeatService;
