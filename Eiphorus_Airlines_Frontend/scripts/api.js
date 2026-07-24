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
    if (res.status === 401 && Auth.getRefreshToken()) {
        const refreshed = await tryRefreshToken();
        if (refreshed) {
            headers["Authorization"] = `Bearer ${Auth.getToken()}`;
            res = await fetch(url, { ...options, headers });
        } else {
            Auth.logout();
            redirectToLogin();
            return null;
        }
    }

    return res;
}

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
    }
};

window.AuthAPI = AuthAPI;

// ─── Airports API ─────────────────────────────────────────────────────────────

const AirportsAPI = {
    async getAll() {
        try {
            const res = await apiFetch("/airports");
            if (!res || !res.ok) return [];
            return await res.json();
        } catch {
            return [];
        }
    }
};

window.AirportsAPI = AirportsAPI;

// ─── Flights API ──────────────────────────────────────────────────────────────

const FlightsAPI = {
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
            const flights = await res.json();
            return { ok: true, flights };
        } catch {
            return { ok: false, error: "Network error.", flights: [] };
        }
    },

    async getById(id) {
        try {
            const res = await apiFetch(`/flights/${id}`);
            if (!res || !res.ok) return null;
            return await res.json();
        } catch {
            return null;
        }
    }
};

window.FlightsAPI = FlightsAPI;

// ─── Seats API ────────────────────────────────────────────────────────────────

const SeatsAPI = {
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
                const data = await res?.json();
                return { ok: false, error: data?.message || "Cancel failed." };
            }
            return { ok: true };
        } catch {
            return { ok: false, error: "Network error." };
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
