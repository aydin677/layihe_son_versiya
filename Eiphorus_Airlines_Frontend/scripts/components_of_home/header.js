/* =========================
   ELEMENTS
========================= */

const header = document.getElementById("header");

const languageDropdown =
    document.querySelector(".language-dropdown");

const languageButton =
    document.getElementById("langToggle");

/* =========================
   HEADER SCROLL
========================= */

function updateHeader() {

    if (!header) return;

    header.classList.toggle(

        "scrolled",

        window.scrollY > 20

    );

}

window.addEventListener(

    "scroll",

    updateHeader,

    { passive: true }

);

updateHeader();

/* =========================
   LANGUAGE DROPDOWN
========================= */

if (languageDropdown && languageButton) {

    languageButton.addEventListener("click", function (event) {

        event.stopPropagation();

        languageDropdown.classList.toggle("active");

    });

}

/* =========================
   CLOSE DROPDOWN
========================= */

document.addEventListener("click", function (event) {

    if (!languageDropdown) return;

    if (!languageDropdown.contains(event.target)) {

        languageDropdown.classList.remove("active");

    }

});

/* =========================
   CLOSE ON ESC
========================= */

document.addEventListener("keydown", function (event) {

    if (event.key === "Escape") {

        languageDropdown?.classList.remove("active");

    }

});

/* =========================
   MOBILE MENU
========================= */

const menuToggle = document.getElementById("menuToggle");
const navbar = document.querySelector(".navbar");

if (menuToggle && navbar) {

    menuToggle.addEventListener("click", () => {

        menuToggle.classList.toggle("active");
        navbar.classList.toggle("active");

    });

    navbar.querySelectorAll("a").forEach(link => {

        link.addEventListener("click", () => {

            navbar.classList.remove("active");
            menuToggle.classList.remove("active");

        });

    });

}

/* =========================
   AUTH STATE — NAVBAR
========================= */

const signInBtn        = document.getElementById("signInBtn");
const accountDropdown  = document.getElementById("accountDropdown");
const accountToggle    = document.getElementById("accountToggle");
const accountMenu      = document.getElementById("accountMenu");
const accountFullName  = document.getElementById("accountFullName");
const accountPN        = document.getElementById("accountParticipantNumber");
const logoutBtn        = document.getElementById("logoutBtn");

// Mobile elements
const mobileSignInBtn  = document.getElementById("mobileSignInBtn");
const mobileAccountBtn = document.getElementById("mobileAccountBtn");
const mobileAccountName= document.getElementById("mobileAccountName");
const mobileLogoutBtn  = document.getElementById("mobileLogoutBtn");

/**
 * Check whether the stored token is still valid (not expired).
 * Mirrors the same logic used in flight_booking.js / api.js.
 */
function isAuthValid() {
    // Prefer the Auth helper from api.js when available
    if (window.Auth) {
        return window.Auth.isLoggedIn() && !window.Auth.isTokenExpired();
    }
    // Inline fallback
    const token = localStorage.getItem("access_token");
    if (!token) return false;
    const exp = localStorage.getItem("token_expires");
    return exp ? new Date(exp) > new Date() : false;
}

/**
 * Read the stored user object.
 * Returns null when not present.
 */
function getStoredUser() {
    if (window.Auth) return window.Auth.getUser();
    const raw = localStorage.getItem("current_user");
    return raw ? JSON.parse(raw) : null;
}

/**
 * Switch the navbar between the unauthenticated (login button)
 * and authenticated (account dropdown) states.
 * Safe to call multiple times — idempotent.
 */
function updateNavbarAuthState() {

    const authenticated = isAuthValid();
    const user          = authenticated ? getStoredUser() : null;

    if (authenticated && user) {

        // ── Desktop ──────────────────────────────────────────────────
        if (signInBtn)       signInBtn.style.display       = "none";
        if (accountDropdown) accountDropdown.style.display = "";

        // Populate user info
        if (accountFullName) {
            accountFullName.textContent = user.fullName || "";
        }
        if (accountPN) {
            accountPN.textContent = user.participantNumber || "";
        }

        // ── Mobile ───────────────────────────────────────────────────
        if (mobileSignInBtn)  mobileSignInBtn.style.display  = "none";
        if (mobileAccountBtn) {
            mobileAccountBtn.style.display = "";
            if (mobileAccountName) {
                mobileAccountName.textContent = user.fullName || "";
            }
        }
        if (mobileLogoutBtn) mobileLogoutBtn.style.display = "";

    } else {

        // ── Desktop ──────────────────────────────────────────────────
        if (signInBtn)       signInBtn.style.display       = "";
        if (accountDropdown) accountDropdown.style.display = "none";

        // Ensure dropdown is closed
        accountDropdown?.classList.remove("active");

        // ── Mobile ───────────────────────────────────────────────────
        if (mobileSignInBtn)  mobileSignInBtn.style.display  = "";
        if (mobileAccountBtn) mobileAccountBtn.style.display = "none";
        if (mobileLogoutBtn)  mobileLogoutBtn.style.display  = "none";

    }
}

/* ── Account dropdown toggle ─────────────────────────────── */

if (accountToggle && accountDropdown) {

    accountToggle.addEventListener("click", function (e) {

        e.stopPropagation();

        const isOpen = accountDropdown.classList.toggle("active");
        accountToggle.setAttribute("aria-expanded", String(isOpen));

        // Close language dropdown when account opens
        languageDropdown?.classList.remove("active");

    });

}

/* ── Make user name clickable (navigate to My Account) ───── */

if (accountFullName) {
    accountFullName.style.cursor = "pointer";
    accountFullName.addEventListener("click", function (e) {
        e.stopPropagation();
        window.location.href = "../my_account/my_account.html";
    });
}

if (mobileAccountBtn) {
    mobileAccountBtn.style.cursor = "pointer";
    mobileAccountBtn.addEventListener("click", function (e) {
        e.stopPropagation();
        window.location.href = "../my_account/my_account.html";
    });
}

/* ── Close account dropdown on outside click ─────────────── */

document.addEventListener("click", function (e) {

    if (!accountDropdown) return;

    if (!accountDropdown.contains(e.target)) {

        accountDropdown.classList.remove("active");
        accountToggle?.setAttribute("aria-expanded", "false");

    }

});

/* ── Close all dropdowns on Escape ─────────────────────────── */
// (extends the existing ESC handler already present above)
document.addEventListener("keydown", function (e) {

    if (e.key === "Escape") {

        accountDropdown?.classList.remove("active");
        accountToggle?.setAttribute("aria-expanded", "false");

    }

});

/* ── Logout ─────────────────────────────────────────────── */

function performLogout() {

    // Clear auth data from localStorage (session only — no DB change)
    if (window.Auth) {
        window.Auth.logout();
    } else {
        localStorage.removeItem("access_token");
        localStorage.removeItem("refresh_token");
        localStorage.removeItem("token_expires");
        localStorage.removeItem("current_user");
    }

    // Update navbar immediately
    updateNavbarAuthState();

    // Close the dropdown
    accountDropdown?.classList.remove("active");

}

if (logoutBtn) {
    logoutBtn.addEventListener("click", performLogout);
}

if (mobileLogoutBtn) {
    mobileLogoutBtn.addEventListener("click", () => {
        performLogout();
        // Also close mobile menu
        navbar?.classList.remove("active");
        menuToggle?.classList.remove("active");
    });
}

/* ── Re-apply translations to dynamic elements on lang change */

document.addEventListener("languageChanged", function () {

    // data-lang attributes on the static elements are already re-applied
    // by applyLanguage() in language.js.
    // The user name / participant number are not translated — no action needed.

});

/* ── Initial render ─────────────────────────────────────── */

// Run immediately; also re-run after language is ready in case
// api.js Auth object is not yet available at script parse time.
updateNavbarAuthState();

document.addEventListener("languageChanged", updateNavbarAuthState);

/* =========================
   RESERVED
========================= */

// Hamburger menu
// Sticky navigation
// Mobile navigation
// will be added later.