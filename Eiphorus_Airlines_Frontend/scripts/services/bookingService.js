/**
 * Booking Service
 * ===============
 * Booking workflow management and validation.
 * Uses BookingsAPI for backend communication.
 */

const BookingService = {
    /**
     * Create a new booking.
     * @param {Object} bookingData - Complete booking information
     * @returns {{ success: boolean, booking?: Object, error?: string }}
     */
    async createBooking(bookingData) {
        // Validate booking data
        const validation = this.validateBookingData(bookingData);
        if (!validation.valid) {
            return { success: false, error: validation.message };
        }

        // Call API
        const result = await BookingsAPI.create(bookingData);
        
        if (!result.ok) {
            return { success: false, error: result.error };
        }

        // Save booking reference for confirmation page
        this.saveBookingReference(result.data.bookingReference);

        return { success: true, booking: result.data };
    },

    /**
     * Get user's bookings.
     * @returns {Array} Booking list
     */
    async getMyBookings() {
        return await BookingsAPI.getMyBookings();
    },

    /**
     * Get booking by reference number.
     * @param {string} reference - Booking reference
     * @returns {Object|null} Booking details
     */
    async getBookingByReference(reference) {
        if (!reference) return null;
        return await BookingsAPI.getByReference(reference);
    },

    /**
     * Cancel a booking.
     * @param {string} reference - Booking reference
     * @returns {{ success: boolean, error?: string }}
     */
    async cancelBooking(reference) {
        if (!reference) {
            return { success: false, error: "Booking reference is required." };
        }

        const result = await BookingsAPI.cancel(reference);
        
        if (!result.ok) {
            return { success: false, error: result.error };
        }

        return { success: true };
    },

    /**
     * Validate booking data before submission.
     * @param {Object} bookingData - Booking data to validate
     * @returns {{ valid: boolean, message: string }}
     */
    validateBookingData(bookingData) {
        // Check flight
        if (!bookingData.flightId) {
            return { valid: false, message: "Flight information is missing." };
        }

        // Check passengers
        if (!bookingData.passengers || bookingData.passengers.length === 0) {
            return { valid: false, message: "At least one passenger is required." };
        }

        // Validate each passenger
        for (let i = 0; i < bookingData.passengers.length; i++) {
            const passenger = bookingData.passengers[i];
            
            if (!passenger.firstName || !passenger.lastName) {
                return { valid: false, message: `Passenger ${i + 1}: First name and last name are required.` };
            }

            if (!passenger.dateOfBirth) {
                return { valid: false, message: `Passenger ${i + 1}: Date of birth is required.` };
            }

            if (!passenger.nationality) {
                return { valid: false, message: `Passenger ${i + 1}: Nationality is required.` };
            }

            if (!passenger.documentType || !passenger.documentNumber) {
                return { valid: false, message: `Passenger ${i + 1}: Travel document information is required.` };
            }
        }

        // Check contact information
        if (!bookingData.contactEmail) {
            return { valid: false, message: "Contact email is required." };
        }

        if (!bookingData.contactPhone) {
            return { valid: false, message: "Contact phone is required." };
        }

        return { valid: true, message: "Booking data is valid." };
    },

    /**
     * Calculate total booking price.
     * @param {Object} flight - Flight object
     * @param {Array} passengers - Passenger list
     * @param {Array} selectedSeats - Selected seats with pricing
     * @param {Array} selectedExtras - Selected extras with pricing
     * @returns {{ basePrice: number, seatsPrice: number, extrasPrice: number, total: number }}
     */
    calculateTotalPrice(flight, passengers, selectedSeats = [], selectedExtras = []) {
        const passengerCount = passengers.length;
        const basePricePerPerson = flight.price || 0;
        const basePrice = basePricePerPerson * passengerCount;

        const seatsPrice = selectedSeats.reduce((sum, seat) => {
            return sum + (seat.extraPrice || 0);
        }, 0);

        const extrasPrice = selectedExtras.reduce((sum, extra) => {
            return sum + (extra.price || 0) * (extra.quantity || 1);
        }, 0);

        return {
            basePrice,
            seatsPrice,
            extrasPrice,
            total: basePrice + seatsPrice + extrasPrice,
            currency: flight.currency || "USD"
        };
    },

    /**
     * Build complete booking request object.
     * @param {Object} flight - Selected flight
     * @param {Array} passengers - Passenger information
     * @param {Object} contact - Contact information
     * @param {Array} selectedSeats - Selected seats
     * @param {Array} selectedExtras - Selected extras
     * @returns {Object} Booking request
     */
    buildBookingRequest(flight, passengers, contact, selectedSeats = [], selectedExtras = []) {
        return {
            flightId: flight.id,
            cabinClass: flight.cabinClass || "Economy",
            passengers: passengers.map(p => ({
                firstName: p.firstName,
                lastName: p.lastName,
                dateOfBirth: p.dateOfBirth,
                gender: p.gender,
                nationality: p.nationality,
                documentType: p.documentType,
                documentNumber: p.documentNumber,
                documentExpiryDate: p.documentExpiryDate
            })),
            contactEmail: contact.email,
            contactPhone: contact.phone,
            contactCountryCode: contact.countryCode || "+1",
            selectedSeats: selectedSeats.map(s => s.id),
            selectedExtras: selectedExtras.map(e => ({
                extraOptionId: e.id,
                quantity: e.quantity || 1
            })),
            specialRequests: contact.specialRequests || null
        };
    },

    /**
     * Save booking reference to sessionStorage.
     * @param {string} reference - Booking reference
     */
    saveBookingReference(reference) {
        sessionStorage.setItem("booking_reference", reference);
    },

    /**
     * Get booking reference from sessionStorage.
     * @returns {string|null} Booking reference
     */
    getBookingReference() {
        return sessionStorage.getItem("booking_reference");
    },

    /**
     * Clear booking reference from sessionStorage.
     */
    clearBookingReference() {
        sessionStorage.removeItem("booking_reference");
    },

    /**
     * Save booking workflow data to sessionStorage.
     * @param {string} step - Workflow step (search, seats, extras, checkout)
     * @param {Object} data - Step data
     */
    saveWorkflowData(step, data) {
        const key = `booking_${step}`;
        sessionStorage.setItem(key, JSON.stringify(data));
    },

    /**
     * Get booking workflow data from sessionStorage.
     * @param {string} step - Workflow step
     * @returns {Object|null} Step data
     */
    getWorkflowData(step) {
        const key = `booking_${step}`;
        const data = sessionStorage.getItem(key);
        return data ? JSON.parse(data) : null;
    },

    /**
     * Clear all booking workflow data.
     */
    clearWorkflowData() {
        const keys = ["search", "flight", "seats", "extras", "checkout", "passengers", "contact"];
        keys.forEach(key => {
            sessionStorage.removeItem(`booking_${key}`);
        });
        sessionStorage.removeItem("selected_flight");
        sessionStorage.removeItem("selected_seats");
        sessionStorage.removeItem("booking_reference");
    },

    /**
     * Format booking reference for display.
     * @param {string} reference - Booking reference
     * @returns {string} Formatted reference
     */
    formatBookingReference(reference) {
        if (!reference) return "N/A";
        // Format as XXX-XXXX for better readability
        return reference.replace(/(.{3})(.{4})/, "$1-$2");
    },

    /**
     * Generate passenger summary text.
     * @param {Array} passengers - Passenger list
     * @returns {string} Summary (e.g., "2 Adults, 1 Child")
     */
    getPassengerSummary(passengers) {
        if (!passengers || passengers.length === 0) return "No passengers";
        
        const adults = passengers.filter(p => p.type === "Adult" || !p.type).length;
        const children = passengers.filter(p => p.type === "Child").length;
        const infants = passengers.filter(p => p.type === "Infant").length;

        const parts = [];
        if (adults > 0) parts.push(`${adults} Adult${adults > 1 ? 's' : ''}`);
        if (children > 0) parts.push(`${children} Child${children > 1 ? 'ren' : ''}`);
        if (infants > 0) parts.push(`${infants} Infant${infants > 1 ? 's' : ''}`);

        return parts.join(", ");
    }
};

// Make available globally
window.BookingService = BookingService;
