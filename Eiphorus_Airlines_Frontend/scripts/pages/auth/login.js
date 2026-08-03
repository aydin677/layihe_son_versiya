const form         = document.getElementById("loginForm");
const toggle       = document.querySelector(".toggle-password");
const password     = document.getElementById("password");
const forgotLink   = document.getElementById("forgotAccount");
const video        = document.getElementById("loginVideo");
const registerLink = document.getElementById("goRegister");
const backButton   = document.getElementById("backButton");

const API_BASE = "http://localhost:5123/api";

/* =========================
   VIDEO INIT
========================= */

if (video) {
    video.pause();
    video.currentTime = 0;
}

/* =========================
   PASSWORD TOGGLE
========================= */

if (toggle && password) {
    const icon = toggle.querySelector("img");
    toggle.addEventListener("click", () => {
        if (password.type === "password") {
            password.type = "text";
            icon.src = "../../assets/images/icons/eye-closed.svg";
        } else {
            password.type = "password";
            icon.src = "../../assets/images/icons/eye.svg";
        }
    });
}

/* =========================
   FORGOT ACCOUNT FLOW
========================= */

if (forgotLink && video) {
    forgotLink.addEventListener("click", e => {
        e.preventDefault();
        video.currentTime = 0;
        const onEnd = () => {
            video.removeEventListener("ended", onEnd);
            window.location.href = "forgot_my_account.html";
        };
        video.addEventListener("ended", onEnd);
        video.play().catch(() => {
            video.removeEventListener("ended", onEnd);
            window.location.href = "forgot_my_account.html";
        });
    });
}

/* =========================
   REGISTER FLOW
========================= */

if (registerLink && video) {
    registerLink?.addEventListener("click", e => {
        e.preventDefault();
        
        // Preserve returnUrl if coming from auth flow
        const params = new URLSearchParams(window.location.search);
        const returnUrl = params.get("returnUrl");
        const targetUrl = returnUrl 
            ? `register.html?returnUrl=${encodeURIComponent(returnUrl)}`
            : "register.html";
        
        video.currentTime = 0;
        const onEnd = () => {
            video.removeEventListener("ended", onEnd);
            window.location.href = targetUrl;
        };
        video.addEventListener("ended", onEnd);
        video.play().catch(() => {
            video.removeEventListener("ended", onEnd);
            window.location.href = targetUrl;
        });
    });
}

/* =========================
   BACK BUTTON
========================= */

if (backButton) {
    backButton.addEventListener("click", e => {
        e.preventDefault();
        history.back();
    });
}

/* =========================
   ERROR DISPLAY
========================= */

function showError(msg) {
    let el = document.getElementById("loginError");
    if (!el) {
        el = document.createElement("p");
        el.id = "loginError";
        el.style.cssText = "color:#e63946; font-size:13px; margin:8px 0 0; text-align:center;";
        form.appendChild(el);
    }
    el.textContent = msg;
}

function clearError() {
    const el = document.getElementById("loginError");
    if (el) el.textContent = "";
}

/* =========================
   LOGIN SUBMIT
========================= */

if (form) {
    form.addEventListener("submit", async e => {
        e.preventDefault();
        clearError();

        const t = window.translations || {};

        const participantNumber = document.getElementById("participantNumber")?.value.trim();
        const pwd = password?.value;

        if (!participantNumber || !pwd) {
            showError(t.fill_all_fields || "Please fill all fields.");
            return;
        }

        const submitBtn = form.querySelector("button[type=submit]");
        const originalText = submitBtn.textContent;
        submitBtn.disabled = true;
        submitBtn.textContent = "…";

        try {
            const res = await fetch(`${API_BASE}/auth/login`, {
                method:  "POST",
                headers: { "Content-Type": "application/json" },
                body:    JSON.stringify({ participantNumber, password: pwd })
            });

            const data = await res.json();

            if (!res.ok) {
                // Always use localized message for auth failures, ignore backend English message
                const errorMessage = res.status === 401 
                    ? (t.invalid_credentials || "Invalid participant number or password.")
                    : (data.message || t.network_error || "An error occurred.");
                showError(errorMessage);
                return;
            }

            // Token ve kullanıcı bilgisini sakla
            localStorage.setItem("access_token",  data.token);
            localStorage.setItem("refresh_token", data.refreshToken);
            localStorage.setItem("token_expires", data.expiresAt);
            localStorage.setItem("current_user",  JSON.stringify({
                participantNumber: data.participantNumber,
                fullName:          data.fullName,
                email:             data.email
            }));

            // Remember me: participant number'ı sakla
            const remember = document.getElementById("rememberMe");
            if (remember?.checked) {
                localStorage.setItem("remembered_participant", data.participantNumber);
            } else {
                localStorage.removeItem("remembered_participant");
            }

            // ── CHECK FOR ADMIN ROLE ────────────────────────────────────────
            // Parse JWT to check if user is admin
            function parseJwt(token) {
                try {
                    const base64Url = token.split('.')[1];
                    const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
                    const jsonPayload = decodeURIComponent(atob(base64).split('').map(c => {
                        return '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2);
                    }).join(''));
                    return JSON.parse(jsonPayload);
                } catch (e) {
                    return null;
                }
            }

            const payload = parseJwt(data.token);
            const userRole = payload ? 
                (payload["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"] || payload.role) 
                : null;

            // If user is Admin, redirect to admin panel
            if (userRole === "Admin") {
                window.location.href = "../admin_panel/admin_panel.html";
                return;
            }

            // ── RESTORE PENDING BOOKING ────────────────────────────────────
            // If user came from the Select Flight auth checkpoint, restore
            // the saved booking so the redirect goes straight to seat selection.
            const pendingBooking = localStorage.getItem("pendingBooking");
            if (pendingBooking) {
                localStorage.setItem("selectedBooking", pendingBooking);
                localStorage.removeItem("pendingBooking");
            }

            // Redirect: returnUrl if present (e.g. seat_selection), else home
            const params    = new URLSearchParams(window.location.search);
            const returnUrl = params.get("returnUrl");
            window.location.href = returnUrl
                ? decodeURIComponent(returnUrl)
                : "../home/home.html";

        } catch {
            showError(t.network_error || "Network error. Please try again.");
        } finally {
            submitBtn.disabled = false;
            submitBtn.textContent = originalText;
        }
    });

    // Remember me: sayfa açılınca participant number'ı doldur
    document.addEventListener("DOMContentLoaded", () => {
        const remembered = localStorage.getItem("remembered_participant");
        const pnInput = document.getElementById("participantNumber");
        const rememberBox = document.getElementById("rememberMe");
        if (remembered && pnInput) {
            pnInput.value = remembered;
            if (rememberBox) rememberBox.checked = true;
        }
    });
}

/* =========================
   PARTICIPANT NUMBER — LIVE FORMAT ENFORCEMENT
   ─────────────────────────────────────────────────────────────────────
   Format: EP-########  (exactly 11 chars: "EP-" + 8 digits)

   Typing rules:
   • All input is uppercased immediately.
   • First two chars must be "E" then "P".  Any other letter/symbol at
     positions 0-1 is stripped.
   • As soon as the typed chars reach "EP", the hyphen is auto-inserted
     so the field shows "EP-" without the user having to type it.
   • After the hyphen only digits are accepted; any non-digit is stripped.
   • Total length is capped at 11 (EP- + 8 digits).
   • Pasting a fully valid "EP-########" is accepted unchanged.
   • An invalid format on blur shows the localized error; a valid one
     (or empty field) clears it.
========================= */
(function attachParticipantNumberHandler() {
    const inp = document.getElementById("participantNumber");
    if (!inp) return;

    /** Canonical format check — returns true only for EP-########. */
    const VALID_RE = /^EP-\d{8}$/;

    /**
     * Normalise raw input to the canonical EP-######## form.
     * Handles both character-by-character typing and full pastes.
     *
     * Algorithm:
     *   1. Uppercase everything.
     *   2. If the value already matches EP-######## → keep as-is (valid paste).
     *   3. Strip all non-alphanumeric characters then rebuild:
     *      • prefix must start with E, then P (strip anything else at those
     *        positions so the user cannot embed letters elsewhere).
     *      • after EP, allow only up to 8 digits.
     *   4. Auto-insert the hyphen as soon as the prefix "EP" is complete.
     */
    function normalise(raw) {
        const up = raw.toUpperCase();

        // Accept a fully valid pasted value unchanged
        if (VALID_RE.test(up)) return up;

        // Strip everything except E, P (only at prefix positions) and digits
        // Work with the pure alphanumeric content (no hyphens yet)
        const alphanumeric = up.replace(/[^A-Z0-9]/g, "");

        let prefix = "";
        let digits = "";
        let idx    = 0;

        // Position 0: must be 'E'
        if (idx < alphanumeric.length) {
            if (alphanumeric[idx] === "E") { prefix += "E"; idx++; }
            else if (/\d/.test(alphanumeric[idx])) {
                // User typed a digit before the prefix — discard
            } else {
                idx++; // non-E, non-digit letter → skip
            }
        }

        // Position 1: must be 'P' (only evaluated if we have 'E' already)
        if (prefix === "E" && idx < alphanumeric.length) {
            if (alphanumeric[idx] === "P") { prefix += "P"; idx++; }
            else {
                // Wrong second letter or digit — discard it, keep 'E' so user
                // can correct without losing the first char
                idx++;
            }
        }

        // Remaining characters after the EP prefix: digits only, max 8
        while (idx < alphanumeric.length && digits.length < 8) {
            if (/\d/.test(alphanumeric[idx])) digits += alphanumeric[idx];
            idx++;
        }

        // Assemble
        if (prefix.length < 2) return prefix;          // "E" or "" — still typing prefix
        return "EP-" + digits;                          // auto-hyphen inserted
    }

    function getErrEl() {
        let el = document.getElementById("error_participantNumber");
        if (!el) {
            el = document.createElement("span");
            el.id = "error_participantNumber";
            el.style.cssText = "color:#e63946; font-size:12px; display:block; margin-top:2px;";
            inp.parentElement?.after(el);
        }
        return el;
    }

    function showFmtError() {
        const msg = window.translations?.error_participant_number_format
                 || "Participant number must be in the format EP-XXXXXXXX.";
        getErrEl().textContent = msg;
        inp.style.boxShadow = "0 0 0 2px #e63946";
    }

    function clearFmtError() {
        getErrEl().textContent = "";
        inp.style.boxShadow = "";
    }

    inp.addEventListener("input", () => {
        const before = inp.value;
        const fixed  = normalise(before);

        if (fixed !== before) {
            inp.value = fixed;
            // Always place the cursor at the end of the normalised value.
            // This is critical when "EP" is auto-expanded to "EP-": the
            // pre-normalisation cursor position (2) would land between "P"
            // and "-", causing subsequent digits to insert in the wrong
            // direction.  Placing at fixed.length (3) puts the cursor
            // immediately after the hyphen, ready for digit entry.
            inp.setSelectionRange(fixed.length, fixed.length);
        }

        // Show format error only once the user has typed something
        if (fixed && !VALID_RE.test(fixed)) {
            showFmtError();
        } else {
            clearFmtError();
        }
    });

    inp.addEventListener("blur", () => {
        const val = inp.value.trim();
        if (!val) { clearFmtError(); return; }
        if (!VALID_RE.test(val)) showFmtError();
        else clearFmtError();
    });
}());
