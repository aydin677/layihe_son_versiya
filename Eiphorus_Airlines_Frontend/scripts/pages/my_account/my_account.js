/* =========================
   MY ACCOUNT PAGE
   ─────────────────────────────────────────────────────────────────────
   User dashboard for managing account settings and reservations.
   
   Features:
   - Rezervasiyalarım (My Bookings) - Opens reservations modal
   - Profil məlumatları (Profile Information) - Coming soon modal
   - Şifrə və təhlükəsizlik (Password & Security) - Coming soon modal
   - Hesabımı sil (Delete Account) - Coming soon modal
========================= */

/* =========================
   AUTHENTICATION CHECK
========================= */
// Redirect to login if not authenticated
function checkAuthentication() {
    // Use the same authentication check as header.js
    if (window.Auth) {
        const isValid = window.Auth.isLoggedIn() && !window.Auth.isTokenExpired();
        if (!isValid) {
            window.location.href = "../auth/login.html";
            return false;
        }
        return true;
    }
    
    // Fallback: inline check using correct localStorage keys
    const token = localStorage.getItem("access_token");
    const user = localStorage.getItem("current_user");
    
    if (!token || !user) {
        // Not authenticated - redirect to login
        window.location.href = "../auth/login.html";
        return false;
    }
    
    // Check token expiration
    const exp = localStorage.getItem("token_expires");
    if (exp && new Date(exp) <= new Date()) {
        // Token expired - redirect to login
        window.location.href = "../auth/login.html";
        return false;
    }
    
    return true;
}

/* =========================
   MODAL SYSTEM
========================= */

const modalOverlay = document.getElementById("modalOverlay");
const reservationsModal = document.getElementById("reservationsModal");
const profileModal = document.getElementById("profileModal");
const securityModal = document.getElementById("securityModal");
const deleteModal = document.getElementById("deleteModal");

/**
 * Open a specific modal
 * @param {HTMLElement} modal - The modal element to open
 */
function openModal(modal) {
    if (!modal || !modalOverlay) return;
    
    // Show overlay
    modalOverlay.classList.add("active");
    
    // Show specific modal
    modal.classList.add("active");
    
    // Prevent body scroll
    document.body.style.overflow = "hidden";
}

/**
 * Close all modals
 */
function closeModal() {
    // Hide overlay
    modalOverlay?.classList.remove("active");
    
    // Hide all modals
    document.querySelectorAll(".modal-card").forEach(modal => {
        modal.classList.remove("active");
    });
    
    // Restore body scroll
    document.body.style.overflow = "";
}

/* =========================
   CARD BUTTON HANDLERS
========================= */

// Rezervasiyalarım
const openBookingsBtn = document.getElementById("openBookingsBtn");
if (openBookingsBtn) {
    openBookingsBtn.addEventListener("click", () => {
        openModal(reservationsModal);
        loadReservations(); // Will be implemented later
    });
}

// Profil məlumatları
const openProfileBtn = document.getElementById("openProfileBtn");
if (openProfileBtn) {
    openProfileBtn.addEventListener("click", () => {
        openModal(profileModal);
    });
}

// Şifrə və təhlükəsizlik
const openSecurityBtn = document.getElementById("openSecurityBtn");
if (openSecurityBtn) {
    openSecurityBtn.addEventListener("click", () => {
        openModal(securityModal);
    });
}

// Hesabımı sil
const openDeleteBtn = document.getElementById("openDeleteBtn");
if (openDeleteBtn) {
    openDeleteBtn.addEventListener("click", () => {
        openModal(deleteModal);
    });
}

/* =========================
   CLOSE BUTTON HANDLERS
========================= */

const closeReservations = document.getElementById("closeReservations");
const closeProfile = document.getElementById("closeProfile");
const closeSecurity = document.getElementById("closeSecurity");
const closeDelete = document.getElementById("closeDelete");

if (closeReservations) closeReservations.addEventListener("click", closeModal);
if (closeProfile) closeProfile.addEventListener("click", closeModal);
if (closeSecurity) closeSecurity.addEventListener("click", closeModal);
if (closeDelete) closeDelete.addEventListener("click", closeModal);

// Close modal when clicking overlay background
if (modalOverlay) {
    modalOverlay.addEventListener("click", (e) => {
        if (e.target === modalOverlay) {
            closeModal();
        }
    });
}

// Close modal on ESC key
document.addEventListener("keydown", (e) => {
    if (e.key === "Escape") {
        closeModal();
    }
});

/* =========================
   LOAD RESERVATIONS
========================= */

/**
 * Load user reservations from storage
 * Will be implemented when reservation storage is added
 */
function loadReservations() {
    // TODO: Load reservations from localStorage
    // For now, show empty state
    const reservationsList = document.getElementById("reservationsList");
    if (!reservationsList) return;
    
    // Check if there are any reservations
    const reservations = []; // Will be: JSON.parse(localStorage.getItem("userReservations") || "[]");
    
    if (reservations.length === 0) {
        // Show empty state (already visible by default)
        return;
    }
    
    // Hide empty state, show reservation cards
    const emptyState = document.querySelector(".reservations-empty");
    if (emptyState) emptyState.style.display = "none";
    
    // Render reservation cards
    // TODO: Implement reservation card rendering
}

/* =========================
   INIT
========================= */
document.addEventListener("DOMContentLoaded", () => {
    // Check authentication before showing page
    checkAuthentication();
});
