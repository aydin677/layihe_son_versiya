/**
 * Eiphorus Airlines — Frontend API Client
 * =========================================
 * Tüm backend iletişimi bu dosya üzerinden yapılır.
 * Hiçbir sayfada doğrudan fetch kullanılmaz.
 *
 * Base URL: http://localhost:5028
 * Swagger:  http://localhost:5028/swagger
 */

// ─── Config ──────────────────────────────────────────────────────────────────

const API_BASE_URL = "http://localhost:5123/api";

// Global olarak da erişilebilir
window.API_BASE_URL = API_BASE_URL;

// ─── Token Helpers ────────────────────────────────────────────────────────────

const Auth = {
    /** Access token'ı localStorage'a kaydet */
    saveTokens(accessToken, refreshToken, expiresAt) {
        localStorage.setItem("access_token",  accessToken);
        localStorage.setItem("refresh_token", refreshToken);
        localStorage.setItem("token_expires", expiresAt);
    },

    /** Access token al */
    getToken() {
        return localStorage.getItem("access_token") || null;
    },

    /** Refresh token al */
    getRefreshToken() {
        return localStorage.getItem("refresh_token") || null;
    },

    /** Token süresi geçmiş mi? */
    isTokenExpired() {
        const exp = localStorage.getItem("token_expires");
        if (!exp) return true;
        return new Date(exp) <= new Date();
    },

    /** Kullanıcı bilgilerini localStorage'a kaydet */
    saveUser(user) {
        localStorage.setItem("current_user", JSON.stringify(user));
    },

    /** Kullanıcı bilgilerini al */
    getUser() {
        const raw = localStorage.getItem("current_user");
        return raw ? JSON.parse(raw) : null;
    },

    /** Giriş yapılmış mı? */
    isLoggedIn() {
        return !!this.getToken() && !!this.getUser();
    },

    /** Çıkış yap — tüm auth verisini temizle */
    logout() {
        localStorage.removeItem("access_token");
        localStorage.removeItem("refresh_token");
        localStorage.removeItem("token_expires");
        localStorage.removeItem("current_user");
    }
};

window.Auth = Auth;

// ─── Core Fetch ───────────────────────────────────────────────────────────────

/**
 * Temel fetch wrapper. Token'ı otomatik ekler.
 * 401 aldığında refresh dener, başarısız olursa login'e yönlendirir.
 */
async function apiFetch(endpoint, options = {}) {
    const url = `${API_BASE_URL}${endpoint}`;

    const headers = {
        "Content-Type": "application/json",
        ...options.headers
    };

    const token = Auth.getToken();
    if (token) {
        headers["Authorization"] = `Bearer ${token}`;
    }

    let res = await fetch(url, { ...options, headers });

    // Token süresi dolmuşsa refresh dene
    console.log("[TRACE-B] apiFetch", url.replace(API_BASE_URL, ""), "→ HTTP", res.status);
    if (res.status === 401 && Auth.getRefreshToken()) {
        console.log("[TRACE-C] 401 received — calling tryRefreshToken()");
        const refreshed = await tryRefreshToken();
        console.log("[TRACE-C] tryRefreshToken returned:", refreshed);
        if (refreshed) {
            headers["Authorization"] = `Bearer ${Auth.getToken()}`;
            res = await fetch(url, { ...options, headers });
        } else {
            console.log("[TRACE-D] tryRefreshToken FAILED → Auth.logout() + redirectToLogin()");
            Auth.logout();
            redirectToLogin();
            return null;
        }
    }

    return res;
}

// Expose apiFetch globally for admin panel and other pages
window.apiFetch = apiFetch;

/** Refresh token ile yeni access token al */
async function tryRefreshToken() {
    const refreshToken = Auth.getRefreshToken();
    if (!refreshToken) return false;

    try {
        const res = await fetch(`${API_BASE_URL}/auth/refresh`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ refreshToken })
        });

        if (!res.ok) return false;

        const data = await res.json();
        Auth.saveTokens(data.token, data.refreshToken, data.expiresAt);
        Auth.saveUser({
            participantNumber: data.participantNumber,
            fullName:          data.fullName,
            email:             data.email
        });
        return true;
    } catch {
        return false;
    }
}

/** Sayfanın konumuna göre login URL'i hesapla */
function redirectToLogin() {
    const path = window.location.pathname;
    const depth = (path.match(/\//g) || []).length;
    const prefix = depth >= 3 ? "../../" : depth >= 2 ? "../" : "";
    window.location.href = `${prefix}pages/auth/login.html`;
}

// ─── Auth API ─────────────────────────────────────────────────────────────────

const AuthAPI = {
    /**
     * Giriş yap.
     * @returns {{ ok: boolean, data?: AuthResponse, error?: string }}
     */
    async login(participantNumber, password) {
        try {
            const res = await fetch(`${API_BASE_URL}/auth/login`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ participantNumber, password })
            });

            const data = await res.json();

            if (!res.ok) {
                return { ok: false, error: data.message || "Login failed." };
            }

            Auth.saveTokens(data.token, data.refreshToken, data.expiresAt);
            Auth.saveUser({
                participantNumber: data.participantNumber,
                fullName:          data.fullName,
                email:             data.email
            });

            return { ok: true, data };
        } catch (err) {
            return { ok: false, error: "Network error. Please try again." };
        }
    },

    /**
     * Kayıt ol.
     * @returns {{ ok: boolean, data?: AuthResponse, error?: string }}
     */
    async register(payload) {
        try {
            const res = await fetch(`${API_BASE_URL}/auth/register`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(payload)
            });

            const data = await res.json();

            if (!res.ok) {
                return { ok: false, error: data.message || "Registration failed." };
            }

            Auth.saveTokens(data.token, data.refreshToken, data.expiresAt);
            Auth.saveUser({
                participantNumber: data.participantNumber,
                fullName:          data.fullName,
                email:             data.email
            });

            return { ok: true, data };
        } catch (err) {
            return { ok: false, error: "Network error. Please try again." };
        }
    },

    /**
     * Şifremi unuttum — e-posta gönderir.
     * @returns {{ ok: boolean, error?: string }}
     */
    async forgotPassword(email) {
        try {
            const res = await fetch(`${API_BASE_URL}/auth/forgot-password`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ email })
            });

            if (!res.ok) {
                const data = await res.json();
                return { ok: false, error: data.message || "Request failed." };
            }

            return { ok: true };
        } catch {
            return { ok: false, error: "Network error. Please try again." };
        }
    },

    /**
     * Şifre sıfırla.
     * @returns {{ ok: boolean, error?: string }}
     */
    async resetPassword(email, token, newPassword, confirmNewPassword) {
        try {
            const res = await fetch(`${API_BASE_URL}/auth/reset-password`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ email, token, newPassword, confirmNewPassword })
            });

            if (!res.ok) {
                const data = await res.json();
                return { ok: false, error: data.message || "Reset failed." };
            }

            return { ok: true };
        } catch {
            return { ok: false, error: "Network error. Please try again." };
        }
    },

    /** Çıkış yap */
    logout() {
        Auth.logout();
        redirectToLogin();
    },

    /**
     * Get the authenticated user's profile (name as recorded on document).
     * Requires a valid JWT token in localStorage.
     * GET /api/auth/me
     * @returns {{ ok: boolean, data?: UserProfileResponse, error?: string }}
     */
    async getMe() {
        try {
            const res = await apiFetch("/auth/me");
            if (!res) return { ok: false, error: "Not authenticated." };
            if (!res.ok) return { ok: false, error: "Failed to load profile." };
            const data = await res.json();
            return { ok: true, data };
        } catch {
            return { ok: false, error: "Network error. Please try again." };
        }
    }
};

window.AuthAPI = AuthAPI;

// ─── Airports API ─────────────────────────────────────────────────────────────

const AirportsAPI = {
    /**
     * Get all airports with localization support.
     * @param {string} lang - Language code: 'az', 'en', 'ru' (default: 'en')
     * @returns {Array} Localized airport list
     */
    async getAll(lang = null) {
        try {
            // Get language from localStorage if not provided
            const language = lang || localStorage.getItem("lang") || "en";
            const res = await apiFetch(`/airports?lang=${language}`);
            if (!res || !res.ok) return [];
            return await res.json();
        } catch {
            return [];
        }
    },

    /**
     * Get airport by code with localization support.
     * @param {string} code - IATA airport code (e.g., 'GYD')
     * @param {string} lang - Language code: 'az', 'en', 'ru' (default: 'en')
     * @returns {Object|null} Localized airport details
     */
    async getByCode(code, lang = null) {
        try {
            const language = lang || localStorage.getItem("lang") || "en";
            const res = await apiFetch(`/airports/${code}?lang=${language}`);
            if (!res || !res.ok) return null;
            return await res.json();
        } catch {
            return null;
        }
    }
};

window.AirportsAPI = AirportsAPI;

// ─── Aircraft API ─────────────────────────────────────────────────────────────

const AircraftAPI = {
    /**
     * Get all aircraft models with cabin configurations.
     * @returns {Array} Aircraft list with cabin details and seat layouts
     */
    async getAll() {
        try {
            const res = await apiFetch("/aircrafts");
            if (!res || !res.ok) return [];
            return await res.json();
        } catch {
            return [];
        }
    },

    /**
     * Get aircraft by ID.
     * @param {number} id - Aircraft ID
     * @returns {Object|null} Aircraft details with cabins
     */
    async getById(id) {
        try {
            const res = await apiFetch(`/aircrafts/${id}`);
            if (!res || !res.ok) return null;
            return await res.json();
        } catch {
            return null;
        }
    },

    /**
     * Get aircraft by model name.
     * @param {string} model - Aircraft model (e.g., "airbus-a320")
     * @returns {Object|null} Aircraft details with cabins
     */
    async getByModel(model) {
        try {
            const res = await apiFetch(`/aircrafts/model/${encodeURIComponent(model)}`);
            if (!res || !res.ok) return null;
            return await res.json();
        } catch {
            return null;
        }
    }
};

window.AircraftAPI = AircraftAPI;

// ─── Currency API ─────────────────────────────────────────────────────────────

const CurrencyAPI = {
    /**
     * Fetch USD-based exchange rates from the backend.
     * The backend caches these from an external provider so the frontend
     * never contacts the provider directly and no API keys are exposed.
     *
     * @returns {{ baseCurrency: string, rates: Object, lastUpdatedUtc: string, isLive: boolean } | null}
     */
    async getRates() {
        try {
            const res = await apiFetch("/currency/rates");
            if (!res || !res.ok) return null;
            return await res.json();
        } catch {
            return null;
        }
    }
};

window.CurrencyAPI = CurrencyAPI;

// ─── Flights API ──────────────────────────────────────────────────────────────

const FlightsAPI = {
    /**
     * Search for flights with comprehensive filtering.
     * Returns only bookable flights (Scheduled/Delayed status, future dates, available seats).
     * @param {Object} searchRequest - { from, to, departureDate, returnDate?, passengers, cabinClass }
     * @returns {{ ok: boolean, flights: Array, error?: string }}
     */
    async search(searchRequest) {
        try {
            const res = await apiFetch("/flights/search", {
                method: "POST",
                body: JSON.stringify(searchRequest)
            });
            if (!res || !res.ok) {
                const err = await res?.json();
                return { ok: false, error: err?.message || "Search failed.", flights: [] };
            }
            // Backend returns ApiResponse<T>: { success, message, data: [...] }
            const body = await res.json();
            const flights = Array.isArray(body) ? body : (body.data ?? []);
            return { ok: true, flights };
        } catch {
            return { ok: false, error: "Network error.", flights: [] };
        }
    },

    /**
     * Get flight details by ID.
     * @param {number} id - Flight ID
     * @returns {Object|null} Flight details with aircraft, airports, and availability
     */
    async getById(id) {
        try {
            const res = await apiFetch(`/flights/${id}`);
            if (!res || !res.ok) return null;
            return await res.json();
        } catch {
            return null;
        }
    },

    /**
     * Get flights by date and route.
     * @param {string} flightDate - Flight date (YYYY-MM-DD)
     * @param {string} from - Departure airport code
     * @param {string} to - Arrival airport code
     * @returns {Array} Flights for the specified date and route
     */
    async getByDateAndRoute(flightDate, from, to) {
        try {
            const params = new URLSearchParams({ flightDate, from, to });
            const res = await apiFetch(`/flights/route?${params}`);
            if (!res || !res.ok) return [];
            return await res.json();
        } catch {
            return [];
        }
    },

    /**
     * Check seat availability for a specific flight.
     * @param {number} flightId - Flight ID
     * @param {number} passengers - Number of passengers
     * @returns {{ available: boolean, availableSeats: number, totalSeats: number }}
     */
    async checkAvailability(flightId, passengers) {
        try {
            const res = await apiFetch(`/flights/${flightId}/availability?passengers=${passengers}`);
            if (!res || !res.ok) return { available: false, availableSeats: 0, totalSeats: 0 };
            return await res.json();
        } catch {
            return { available: false, availableSeats: 0, totalSeats: 0 };
        }
    }
};

window.FlightsAPI = FlightsAPI;

// ─── Seats API ────────────────────────────────────────────────────────────────

const SeatsAPI = {
    /**
     * Get all seats for a flight and cabin class.
     * @param {number} flightId - Flight ID
     * @param {string} cabinClass - Cabin class (Economy, Business, etc.)
     * @returns {Array} Seat list with status and pricing
     */
    async getByFlight(flightId, cabinClass) {
        try {
            const res = await apiFetch(
                `/seats/flight/${flightId}?cabinClass=${encodeURIComponent(cabinClass)}`
            );
            if (!res || !res.ok) return [];
            return await res.json();
        } catch {
            return [];
        }
    },

    /**
     * Get seat availability for a flight.
     * Shows which seats are available, reserved, or occupied.
     * @param {number} flightId - Flight ID
     * @param {string} cabinClass - Optional cabin class filter
     * @returns {Array} Seat availability with isAvailable and isReserved flags
     */
    async getAvailability(flightId, cabinClass = null) {
        try {
            const url = cabinClass 
                ? `/seats/flight/${flightId}/availability?cabinClass=${encodeURIComponent(cabinClass)}`
                : `/seats/flight/${flightId}/availability`;
            const res = await apiFetch(url);
            if (!res || !res.ok) return [];
            return await res.json();
        } catch {
            return [];
        }
    },

    /**
     * Check if a specific seat is available.
     * @param {number} seatId - Seat ID
     * @param {number} flightId - Flight ID
     * @returns {{ available: boolean, seatId: number, flightId: number }}
     */
    async checkAvailable(seatId, flightId) {
        try {
            const res = await apiFetch(`/seats/${seatId}/available?flightId=${flightId}`);
            if (!res || !res.ok) return { available: false, seatId, flightId };
            return await res.json();
        } catch {
            return { available: false, seatId, flightId };
        }
    },

    /**
     * Reserve a seat for a booking.
     * @param {Object} reserveRequest - { flightId, bookingId, seatId, passengerName }
     * @returns {{ ok: boolean, data?: Object, error?: string }}
     */
    async reserve(reserveRequest) {
        try {
            const res = await apiFetch("/seats/reserve", {
                method: "POST",
                body: JSON.stringify(reserveRequest)
            });
            if (!res || !res.ok) {
                const err = await res?.json();
                return { ok: false, error: err?.error || "Reservation failed." };
            }
            const data = await res.json();
            return { ok: true, data };
        } catch {
            return { ok: false, error: "Network error." };
        }
    }
};

window.SeatsAPI = SeatsAPI;

// ─── Extras API ───────────────────────────────────────────────────────────────

const ExtrasAPI = {
    async getAll() {
        try {
            const res = await apiFetch("/extras");
            if (!res || !res.ok) return [];
            return await res.json();
        } catch {
            return [];
        }
    },

    async getByCategory(category) {
        try {
            const res = await apiFetch(`/extras/category/${encodeURIComponent(category)}`);
            if (!res || !res.ok) return [];
            return await res.json();
        } catch {
            return [];
        }
    }
};

window.ExtrasAPI = ExtrasAPI;

// ─── Bookings API ─────────────────────────────────────────────────────────────

const BookingsAPI = {
    async create(bookingRequest) {
        try {
            const res = await apiFetch("/bookings", {
                method: "POST",
                body: JSON.stringify(bookingRequest)
            });
            if (!res) return { ok: false, error: "Not authenticated." };
            const data = await res.json();
            if (!res.ok) return { ok: false, error: data.message || "Booking failed." };
            return { ok: true, data };
        } catch {
            return { ok: false, error: "Network error." };
        }
    },

    async getMyBookings() {
        try {
            const res = await apiFetch("/bookings/my");
            if (!res || !res.ok) return [];
            return await res.json();
        } catch {
            return [];
        }
    },

    async getByReference(ref) {
        try {
            const res = await apiFetch(`/bookings/${encodeURIComponent(ref)}`);
            if (!res || !res.ok) return null;
            return await res.json();
        } catch {
            return null;
        }
    },

    async cancel(reference) {
        try {
            const res = await apiFetch(`/bookings/${encodeURIComponent(reference)}`, {
                method: "DELETE"
            });
            if (!res || !res.ok) {
                const data = await res?.json().catch(() => ({}));
                return { ok: false, error: data?.message || "Cancel failed." };
            }
            return { ok: true };
        } catch {
            return { ok: false, error: "Network error." };
        }
    },

    /**
     * Hide a cancelled or completed-flight booking from the user's account view.
     * DELETE /api/bookings/{reference}/delete
     * The server retains the existing hide behavior.
     */
    async hardDelete(reference) {
        try {
            const res = await apiFetch(`/bookings/${encodeURIComponent(reference)}/delete`, {
                method: "DELETE"
            });
            if (!res || !res.ok) {
                // 404 means booking already deleted — treat as success for idempotency
                if (res?.status === 404) return { ok: true, alreadyDeleted: true };
                const data = await res?.json().catch(() => ({}));
                return { ok: false, error: data?.message || "Delete failed." };
            }
            return { ok: true };
        } catch {
            return { ok: false, error: "Network error." };
        }
    },

    /**
     * Perform online check-in for a confirmed booking.
     * POST /api/bookings/{reference}/checkin
     * Sets booking status to CheckedIn.
     */
    async checkIn(reference) {
        try {
            const res = await apiFetch(`/bookings/${encodeURIComponent(reference)}/checkin`, {
                method: "POST"
            });
            if (!res || !res.ok) {
                const data = await res?.json();
                return { ok: false, error: data?.message || "Check-in failed." };
            }
            return { ok: true };
        } catch {
            return { ok: false, error: "Network error." };
        }
    },

    /**
     * Get cancellation eligibility and refund amount for a booking.
     * GET /api/bookings/{reference}/cancellation-eligibility
     */
    async getCancellationEligibility(reference) {
        try {
            const res = await apiFetch(
                `/bookings/${encodeURIComponent(reference)}/cancellation-eligibility`
            );
            if (!res || !res.ok) return null;
            return await res.json();
        } catch {
            return null;
        }
    }
};

window.BookingsAPI = BookingsAPI;

// ─── Countries API ────────────────────────────────────────────────────────────

const CountriesAPI = {
    async getAll() {
        try {
            const res = await apiFetch("/countries");
            if (!res || !res.ok) return [];
            return await res.json();
        } catch {
            return [];
        }
    }
};

window.CountriesAPI = CountriesAPI;

// ─── Contact API ──────────────────────────────────────────────────────────────

const ContactAPI = {
    async send(payload) {
        try {
            const res = await fetch(`${API_BASE_URL}/contact`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(payload)
            });
            if (!res.ok) {
                const data = await res.json();
                return { ok: false, error: data.message || "Send failed." };
            }
            return { ok: true };
        } catch {
            return { ok: false, error: "Network error." };
        }
    }
};

window.ContactAPI = ContactAPI;

// ─── Exchange Rates API ───────────────────────────────────────────────────────

const ExchangeRatesAPI = {
    async get() {
        try {
            const res = await fetch(`${API_BASE_URL}/exchange-rates`);
            if (!res || !res.ok) return null;
            return await res.json();
        } catch {
            return null;
        }
    },

    async update(rates) {
        try {
            const res = await apiFetch("/exchange-rates", {
                method: "PUT",
                body: JSON.stringify(rates)
            });
            if (!res || !res.ok) {
                const data = await res?.json().catch(() => ({}));
                return { ok: false, error: data?.message || "Update failed." };
            }
            return { ok: true };
        } catch {
            return { ok: false, error: "Network error." };
        }
    }
};

window.ExchangeRatesAPI = ExchangeRatesAPI;

// ─── Chat API ─────────────────────────────────────────────────────────────────

const ChatAPI = {
    async send(message, conversationId = null, preferredLanguage = null) {
        try {
            // Anonim kullanıcılar için session ID üret / al
            let sessionId = sessionStorage.getItem("chat_session_id");
            if (!sessionId) {
                sessionId = crypto.randomUUID();
                sessionStorage.setItem("chat_session_id", sessionId);
            }

            const payload = {
                message,
                sessionId,
                conversationId,
                preferredLanguage: preferredLanguage || localStorage.getItem("lang") || "en"
            };

            const res = await apiFetch("/chat", {
                method: "POST",
                body: JSON.stringify(payload)
            });

            if (!res || !res.ok) return { ok: false, error: "Chat error." };
            const data = await res.json();
            return { ok: true, data };
        } catch {
            return { ok: false, error: "Network error." };
        }
    }
};

window.ChatAPI = ChatAPI;


// ══════════════════════════════════════════════════════════════════════════
// USER ACCOUNT MANAGEMENT
// ══════════════════════════════════════════════════════════════════════════

window.AccountAPI = {
    /**
     * Verify if the provided password matches the user's current password.
     * POST /api/auth/verify-password
     * Used for real-time validation without changing the password.
     */
    async verifyPassword(password) {
        try {
            const res = await apiFetch("/auth/verify-password", {
                method: "POST",
                body: JSON.stringify({ password })
            });
            if (!res || !res.ok) {
                return { ok: false, valid: false };
            }
            const data = await res.json();
            return { ok: true, valid: data.valid };
        } catch {
            return { ok: false, valid: false };
        }
    },

    /**
     * Change the authenticated user's password.
     * POST /api/auth/change-password
     */
    async changePassword(currentPassword, newPassword) {
        try {
            const res = await apiFetch("/auth/change-password", {
                method: "POST",
                body: JSON.stringify({ currentPassword, newPassword })
            });
            if (!res || !res.ok) {
                const data = await res?.json().catch(() => ({}));
                return { ok: false, error: data?.message || "Password change failed." };
            }
            return { ok: true };
        } catch {
            return { ok: false, error: "Network error." };
        }
    },

    /**
     * Permanently delete the authenticated user's account.
     * DELETE /api/auth/delete-account
     * Deletes Waiting/Cancelled bookings; anonymizes CheckedIn bookings.
     */
    async deleteAccount() {
        try {
            const res = await apiFetch("/auth/delete-account", {
                method: "DELETE"
            });
            if (!res || !res.ok) {
                const data = await res?.json().catch(() => ({}));
                return { ok: false, error: data?.message || "Account deletion failed." };
            }
            return { ok: true };
        } catch {
            return { ok: false, error: "Network error." };
        }
    }
};
