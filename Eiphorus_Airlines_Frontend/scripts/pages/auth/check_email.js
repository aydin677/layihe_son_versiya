/**
 * check_email.js
 * Password reset confirmation page with resend functionality.
 * No user-facing messages - silent error handling only.
 */

const API_BASE = "http://localhost:5123/api";

// Get email and session ID from URL parameters
const params = new URLSearchParams(window.location.search);
const email = params.get("email") || sessionStorage.getItem("resetEmail") || "";
const sessionId = params.get("sid") || "";

// Check if THIS specific reset session was completed
function isThisResetCompleted() {
    if (!sessionId) return false;
    const completedSessionId = sessionStorage.getItem("completedResetSessionId");
    return completedSessionId === sessionId;
}

// Display email
const emailDisplay = document.getElementById("emailDisplay");
if (emailDisplay && email) {
    emailDisplay.textContent = email;
    sessionStorage.setItem("resetEmail", email);
}

// Resend reset email
const resendBtn = document.getElementById("resendBtn");
if (resendBtn) {
    // Check if THIS reset session was completed
    if (isThisResetCompleted()) {
        resendBtn.disabled = true;
        resendBtn.style.opacity = "0.5";
        resendBtn.style.cursor = "not-allowed";
    } else {
        resendBtn.addEventListener("click", async () => {
            // Check again on click (in case user navigated back)
            if (isThisResetCompleted()) {
                resendBtn.disabled = true;
                resendBtn.style.opacity = "0.5";
                resendBtn.style.cursor = "not-allowed";
                return;
            }

            if (!email) {
                window.location.href = "forgot_my_account.html";
                return;
            }

            resendBtn.disabled = true;

            try {
                await fetch(`${API_BASE}/auth/forgot-password`, {
                    method: "POST",
                    headers: { "Content-Type": "application/json" },
                    body: JSON.stringify({ email })
                });

                // Silent success - just re-enable after delay
                setTimeout(() => {
                    resendBtn.disabled = false;
                }, 3000);
            } catch (error) {
                // Silent error - just re-enable button
                resendBtn.disabled = false;
            }
        });
    }
}
