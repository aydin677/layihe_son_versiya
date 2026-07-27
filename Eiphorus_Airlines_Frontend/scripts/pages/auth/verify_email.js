/* =========================
   EMAIL VERIFICATION WAITING PAGE
========================= */

const API_BASE = "http://localhost:5123/api";

const emailDisplay = document.getElementById("emailDisplay");
const resendBtn = document.getElementById("resendBtn");

// Get email from URL parameter
const params = new URLSearchParams(window.location.search);
const email = params.get("email");

// Display email
if (emailDisplay && email) {
    emailDisplay.textContent = email;
} else if (emailDisplay) {
    emailDisplay.textContent = "your email address";
}

// Resend verification email
if (resendBtn) {
    resendBtn.addEventListener("click", async () => {
        if (!email) {
            alert("Email address not found. Please register again.");
            return;
        }

        const originalText = resendBtn.textContent;
        resendBtn.disabled = true;
        resendBtn.textContent = "...";

        try {
            const res = await fetch(`${API_BASE}/auth/resend-verification`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ email })
            });

            const data = await res.json();

            if (res.ok) {
                const t = window.translations || {};
                resendBtn.textContent = t.verify_email_resent || "✓ Email Sent!";
                setTimeout(() => {
                    resendBtn.textContent = originalText;
                    resendBtn.disabled = false;
                }, 3000);
            } else {
                alert(data.message || "Failed to resend email. Please try again.");
                resendBtn.disabled = false;
                resendBtn.textContent = originalText;
            }
        } catch (error) {
            alert("Network error. Please check your connection.");
            resendBtn.disabled = false;
            resendBtn.textContent = originalText;
        }
    });
}


