/* =========================
   EMAIL CONFIRMATION HANDLER
   confirm_email.html is ONLY a verification handler — not the final page.

   Flow:
   - First click  → verify token → redirect to register.html?verified=1
   - Second click → token already used/expired → redirect to invalid_verify_email.html
   - Network error → show inline error state

   One-click protection:
   - sessionStorage flag prevents duplicate API calls on same tab load
========================= */

const API_BASE = "http://localhost:5123/api";

const loadingState = document.getElementById("loadingState");
const successState = document.getElementById("successState");
const errorState   = document.getElementById("errorState");
const errorMessage = document.getElementById("errorMessage");
const backToLoginBtn = document.getElementById("backToLoginBtn");

// URL parameters
const params = new URLSearchParams(window.location.search);
const token  = params.get("token");
const email  = params.get("email");

// t() helper — reads from window.translations (loaded by language.js)
function tl(key, fallback) {
    return window.translations?.[key] ?? fallback;
}

// ── One-click protection ──────────────────────────────────────────
// sessionStorage is per-tab: opening the same link in a new tab
// always starts fresh. Refreshing the same tab does NOT re-fire.
const LOCK_KEY = `email_verify_lock_${token}`;

function isLocked()   { return sessionStorage.getItem(LOCK_KEY) === "1"; }
function setLock()    { sessionStorage.setItem(LOCK_KEY, "1"); }
function clearLock()  { sessionStorage.removeItem(LOCK_KEY); }

// ── Classify backend error ────────────────────────────────────────
function isInvalidOrUsed(msg) {
    const m = (msg || "").toLowerCase();
    return m.includes("expired")  ||
           m.includes("already")  ||
           m.includes("invalid")  ||
           m.includes("not found");
}

// ── Redirect helpers ──────────────────────────────────────────────
const BASE = "http://127.0.0.1:5500/Eiphorus_Airlines_Frontend";

function goToSuccess() {
    window.location.href = `${BASE}/pages/auth/register.html?verified=1`;
}

function goToInvalid() {
    window.location.href = `${BASE}/pages/errors/invalid_verify_email.html`;
}

// ── Main verification ─────────────────────────────────────────────
async function verifyEmail() {
    if (!token || !email) {
        goToInvalid();
        return;
    }

    // Prevent duplicate calls on same tab load
    if (isLocked()) return;
    setLock();

    // Read context BEFORE the API call so we can pass fromSelectFlight to backend.
    // The backend only returns JWT tokens when FromSelectFlight=true.
    // Check both verificationContext (legacy) and registrationContext (always set).
    const verificationContext  = localStorage.getItem("verificationContext");
    const registrationContext  = localStorage.getItem("registrationContext");
    let fromSelectFlight = false;
    try {
        const vCtx = verificationContext ? JSON.parse(verificationContext) : null;
        const rCtx = registrationContext ? JSON.parse(registrationContext) : null;
        // Either source confirming fromSelectFlight is sufficient
        fromSelectFlight = !!(vCtx?.fromSelectFlight) || !!(rCtx?.fromSelectFlight);
    } catch { /* ignore parse errors */ }

    try {
        const res  = await fetch(`${API_BASE}/auth/confirm-email`, {
            method:  "POST",
            headers: { "Content-Type": "application/json" },
            body:    JSON.stringify({ email, token, fromSelectFlight })
        });

        const data = await res.json();

        if (!res.ok) {
            clearLock(); // allow retry only on transient errors
            if (isInvalidOrUsed(data.message)) {
                goToInvalid();
            } else {
                // Transient server/network error — show inline
                showError(tl("network_error",
                    "Network error. Please check your connection and try again."));
            }
            return;
        }

        // ── Verification successful ───────────────────────────────────────
        // For Select Flight flow the backend returns JWT tokens — store them now
        // so the user is already authenticated when they reach seat_selection.html.
        if (fromSelectFlight && data.authData?.token) {
            localStorage.setItem("access_token",  data.authData.token);
            localStorage.setItem("refresh_token", data.authData.refreshToken);
            localStorage.setItem("token_expires", data.authData.expiresAt);
            localStorage.setItem("current_user",  JSON.stringify({
                participantNumber: data.authData.participantNumber,
                fullName:          data.authData.fullName,
                email:             data.authData.email
            }));

            // Restore pending booking → selectedBooking
            const pending = localStorage.getItem("pendingBooking");
            if (pending) {
                localStorage.setItem("selectedBooking", pending);
                localStorage.removeItem("pendingBooking");
            }
        }

        // Update registrationContext with participant number from backend
        // so register.html?verified=1 can display it
        if (data.authData?.participantNumber) {
            try {
                const regCtx = registrationContext ? JSON.parse(registrationContext) : {};
                regCtx.participantNumber = data.authData.participantNumber;
                regCtx.fullName = data.authData.fullName;
                regCtx.email = data.authData.email;
                localStorage.setItem("registrationContext", JSON.stringify(regCtx));
            } catch (e) {
                // If parsing fails, create new context
                localStorage.setItem("registrationContext", JSON.stringify({
                    participantNumber: data.authData.participantNumber,
                    fullName: data.authData.fullName,
                    email: data.authData.email,
                    fromSelectFlight: fromSelectFlight
                }));
            }
        }

        // Clean up verification context
        if (verificationContext) {
            localStorage.removeItem("verificationContext");
            localStorage.removeItem("authReturnUrl");
        }

        // Brief success flash, then go to register success card
        showSuccess();
        setTimeout(goToSuccess, 1000);

    } catch (err) {
        console.error("confirm_email network error:", err);
        clearLock();
        showError(tl("network_error",
            "Network error. Please check your connection and try again."));
    }
}

function showSuccess() {
    if (loadingState) loadingState.style.display = "none";
    if (errorState)   errorState.style.display   = "none";
    if (successState) successState.style.display = "block";
}

function showError(message) {
    if (loadingState) loadingState.style.display = "none";
    if (successState) successState.style.display = "none";
    if (errorState)   errorState.style.display   = "block";
    if (errorMessage) errorMessage.textContent   = message;
}

if (backToLoginBtn) {
    backToLoginBtn.addEventListener("click", () => {
        window.location.href = `${BASE}/pages/auth/login.html`;
    });
}

// Wait for language.js translations, then verify
document.addEventListener("DOMContentLoaded", () => {
    if (window.translations && Object.keys(window.translations).length > 0) {
        verifyEmail();
    } else {
        document.addEventListener("languageChanged", verifyEmail, { once: true });
    }
});
