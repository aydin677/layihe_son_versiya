/**
 * contact.js
 * Contact form functionality with authentication check and validation
 */

const API_BASE = "http://localhost:5123/api";

// Get form elements
const contactForm = document.querySelector(".contact-form");
const fullNameInput = document.getElementById("full-name");
const emailInput = document.getElementById("email");
const subjectInput = document.getElementById("subject");
const messageInput = document.getElementById("message");

// Character limits
const SUBJECT_MAX_LENGTH = 30;
const MESSAGE_MAX_LENGTH = 200;

let currentUser = null;
let isLoggedIn = false;

/**
 * Get translation function
 */
function t(key, fallback = "") {
    return window.translations?.[key] ?? fallback;
}

/**
 * Check if user is authenticated using the Auth helper
 */
function isAuthValid() {
    if (window.Auth) {
        return window.Auth.isLoggedIn() && !window.Auth.isTokenExpired();
    }
    // Fallback
    const token = localStorage.getItem("access_token");
    if (!token) return false;
    const exp = localStorage.getItem("token_expires");
    return exp ? new Date(exp) > new Date() : false;
}

/**
 * Get stored user from localStorage
 */
function getStoredUser() {
    if (window.Auth) {
        return window.Auth.getUser();
    }
    // Fallback
    const raw = localStorage.getItem("current_user");
    return raw ? JSON.parse(raw) : null;
}

/**
 * Check authentication status and setup form
 */
function checkAuthStatus() {
    const authenticated = isAuthValid();
    const user = authenticated ? getStoredUser() : null;

    if (authenticated && user) {
        currentUser = user;
        isLoggedIn = true;
        setupLoggedInMode();
    } else {
        isLoggedIn = false;
        setupGuestMode();
    }
}

/**
 * Setup form for guest users (non-editable)
 */
function setupGuestMode() {
    // Make all fields non-editable
    fullNameInput.readOnly = true;
    emailInput.readOnly = true;
    subjectInput.readOnly = true;
    messageInput.readOnly = true;

    // Clear any values
    fullNameInput.value = "";
    emailInput.value = "";
    subjectInput.value = "";
    messageInput.value = "";

    // Add click handlers to show message
    const fields = [fullNameInput, emailInput, subjectInput, messageInput];
    fields.forEach(field => {
        const clickHandler = (e) => showMustSignInMessage(e);
        field.removeEventListener("click", clickHandler);
        field.removeEventListener("focus", clickHandler);
        field.addEventListener("click", clickHandler);
        field.addEventListener("focus", clickHandler);
    });

    // Prevent form submission
    contactForm.removeEventListener("submit", handleLoggedInSubmit);
    contactForm.removeEventListener("submit", handleGuestSubmit);
    contactForm.addEventListener("submit", handleGuestSubmit);
}

/**
 * Setup form for logged-in users
 */
function setupLoggedInMode() {
    // Auto-fill name and email (read-only)
    // currentUser structure from Auth.getUser() has: fullName, email, participantNumber
    fullNameInput.value = currentUser.fullName || "";
    fullNameInput.readOnly = true;

    emailInput.value = currentUser.email || "";
    emailInput.readOnly = true;

    // Make subject and message editable
    subjectInput.readOnly = false;
    messageInput.readOnly = false;

    // Add maxlength attributes
    subjectInput.setAttribute("maxlength", SUBJECT_MAX_LENGTH);
    messageInput.setAttribute("maxlength", MESSAGE_MAX_LENGTH);

    // Remove guest event listeners from editable fields
    [subjectInput, messageInput].forEach(field => {
        const clickHandler = (e) => showMustSignInMessage(e);
        field.removeEventListener("click", clickHandler);
        field.removeEventListener("focus", clickHandler);
    });

    // Add character counter for message
    addCharacterCounter();

    // Handle form submission
    contactForm.removeEventListener("submit", handleGuestSubmit);
    contactForm.removeEventListener("submit", handleLoggedInSubmit);
    contactForm.addEventListener("submit", handleLoggedInSubmit);
}

/**
 * Show "must sign in" message for guest users
 */
function showMustSignInMessage(e) {
    e.preventDefault();
    
    // Create or get existing message element
    let messageEl = document.querySelector(".contact-auth-message");
    
    if (!messageEl) {
        messageEl = document.createElement("div");
        messageEl.className = "contact-auth-message";
        messageEl.style.cssText = `
            color: #d32f2f;
            background-color: #ffebee;
            padding: 12px 16px;
            border-radius: 8px;
            margin-top: 12px;
            font-size: 14px;
            text-align: center;
            border: 1px solid #ef9a9a;
        `;
        contactForm.appendChild(messageEl);
    }
    
    messageEl.textContent = t("contact_must_sign_in", "You must be signed in to send a message.");
    
    // Auto-hide after 5 seconds
    setTimeout(() => {
        if (messageEl.parentNode) {
            messageEl.remove();
        }
    }, 5000);
}

/**
 * Handle form submission for guest users
 */
function handleGuestSubmit(e) {
    e.preventDefault();
    showMustSignInMessage(e);
}

/**
 * Handle form submission for logged-in users
 */
async function handleLoggedInSubmit(e) {
    e.preventDefault();

    const subject = subjectInput.value.trim();
    const message = messageInput.value.trim();

    // Validation
    if (!subject || !message) {
        return;
    }

    if (subject.length > SUBJECT_MAX_LENGTH) {
        return;
    }

    if (message.length > MESSAGE_MAX_LENGTH) {
        return;
    }

    // Disable submit button
    const submitBtn = contactForm.querySelector("button[type=submit]");
    submitBtn.disabled = true;

    try {
        const token = window.Auth ? window.Auth.getToken() : localStorage.getItem("access_token");
        
        const response = await fetch(`${API_BASE}/contact`, {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "Authorization": `Bearer ${token}`
            },
            body: JSON.stringify({
                fullName: fullNameInput.value,
                email: emailInput.value,
                subject: subject,
                message: message
            })
        });

        if (response.ok) {
            // Clear subject and message
            subjectInput.value = "";
            messageInput.value = "";
            
            // Update counter
            const counter = messageInput.closest(".contact-field")?.querySelector(".char-counter");
            if (counter) {
                counter.textContent = `0/${MESSAGE_MAX_LENGTH}`;
                counter.style.color = "#666";
            }
            
            // Show success modal
            showSuccessModal();
        } else {
            // Silent error - just re-enable button
            submitBtn.disabled = false;
        }
    } catch (error) {
        // Silent error - just re-enable button
        submitBtn.disabled = false;
    }
}

/**
 * Add character counter for message field
 */
function addCharacterCounter() {
    const messageField = messageInput.closest(".contact-field");
    
    let counter = messageField.querySelector(".char-counter");
    if (!counter) {
        counter = document.createElement("div");
        counter.className = "char-counter";
        counter.style.cssText = `
            text-align: right;
            font-size: 12px;
            color: #666;
            margin-top: 4px;
        `;
        messageField.appendChild(counter);
    }

    function updateCounter() {
        const remaining = MESSAGE_MAX_LENGTH - messageInput.value.length;
        counter.textContent = `${messageInput.value.length}/${MESSAGE_MAX_LENGTH}`;
        
        if (remaining < 20) {
            counter.style.color = "#d32f2f";
        } else {
            counter.style.color = "#666";
        }
    }

    messageInput.addEventListener("input", updateCounter);
    updateCounter();
}

/**
 * Show success modal
 */
function showSuccessModal() {
    // Create modal overlay
    const overlay = document.createElement("div");
    overlay.className = "contact-success-overlay";
    overlay.style.cssText = `
        position: fixed;
        top: 0;
        left: 0;
        width: 100%;
        height: 100%;
        background: rgba(0, 0, 0, 0.5);
        backdrop-filter: blur(5px);
        display: flex;
        justify-content: center;
        align-items: center;
        z-index: 10000;
        animation: fadeIn 0.3s ease;
    `;

    // Create modal card
    const modal = document.createElement("div");
    modal.className = "contact-success-modal";
    modal.style.cssText = `
        background: white;
        border-radius: 16px;
        padding: 40px;
        max-width: 500px;
        width: 90%;
        text-align: center;
        box-shadow: 0 10px 40px rgba(0, 0, 0, 0.2);
        animation: slideUp 0.3s ease;
    `;

    // Success icon
    const icon = document.createElement("img");
    icon.src = "../../assets/images/icons/booking-success.png";
    icon.alt = "Success";
    icon.style.cssText = `
        width: 80px;
        height: 80px;
        margin-bottom: 24px;
    `;

    // Message line 1
    const line1 = document.createElement("p");
    line1.textContent = t("contact_success_line1", "Your message has been successfully sent to eiphorus.airlines@gmail.com.");
    line1.style.cssText = `
        font-size: 16px;
        color: #333;
        margin-bottom: 12px;
        line-height: 1.6;
    `;

    // Message line 2
    const line2 = document.createElement("p");
    line2.textContent = t("contact_success_line2", "We will contact you as soon as possible.");
    line2.style.cssText = `
        font-size: 16px;
        color: #666;
        margin-bottom: 24px;
        line-height: 1.6;
    `;

    // Close button with localized text
    const closeBtn = document.createElement("button");
    const currentLang = localStorage.getItem("selectedLanguage") || "en";
    const buttonText = {
        "az": "Oldu",
        "en": "Ok",
        "ru": "ОК"
    };
    closeBtn.textContent = buttonText[currentLang] || "Ok";
    closeBtn.style.cssText = `
        background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
        color: white;
        border: none;
        border-radius: 8px;
        padding: 12px 32px;
        font-size: 16px;
        font-weight: 600;
        cursor: pointer;
        transition: transform 0.2s ease;
    `;

    closeBtn.addEventListener("mouseover", () => {
        closeBtn.style.transform = "scale(1.05)";
    });

    closeBtn.addEventListener("mouseout", () => {
        closeBtn.style.transform = "scale(1)";
    });

    closeBtn.addEventListener("click", () => {
        overlay.remove();
    });

    // Assemble modal
    modal.appendChild(icon);
    modal.appendChild(line1);
    modal.appendChild(line2);
    modal.appendChild(closeBtn);
    overlay.appendChild(modal);

    // Add animations
    const style = document.createElement("style");
    style.textContent = `
        @keyframes fadeIn {
            from { opacity: 0; }
            to { opacity: 1; }
        }
        @keyframes slideUp {
            from {
                opacity: 0;
                transform: translateY(30px);
            }
            to {
                opacity: 1;
                transform: translateY(0);
            }
        }
    `;
    document.head.appendChild(style);

    // Add to DOM
    document.body.appendChild(overlay);

    // Close on overlay click
    overlay.addEventListener("click", (e) => {
        if (e.target === overlay) {
            overlay.remove();
        }
    });

    // Enable form submission again
    const submitBtn = contactForm.querySelector("button[type=submit]");
    if (submitBtn) {
        submitBtn.disabled = false;
    }
}

/**
 * Initialize contact form
 */
document.addEventListener("DOMContentLoaded", () => {
    if (contactForm) {
        checkAuthStatus();
    }
});
