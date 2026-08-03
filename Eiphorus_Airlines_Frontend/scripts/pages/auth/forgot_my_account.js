/**
 * forgot_my_account.js
 * Silent error handling - no user-facing messages.
 */

const form    = document.getElementById("forgotForm");
const video   = document.getElementById("forgotVideo");
const goLogin = document.getElementById("goLogin");

const API_BASE = "http://localhost:5123/api";

/* =========================
   INIT
========================= */
document.addEventListener("DOMContentLoaded", () => {
    initVideo();
    initFormSubmit();
    initGoLogin();
});

/* =========================
   VIDEO
========================= */
function initVideo() {
    if (!video) return;
    video.src = "../../assets/videos/hostess/forgot_1.mp4";
    video.muted = true;
    video.playsInline = true;
    video.play().catch(() => {});
    video.onended = () => { video.pause(); video.currentTime = video.duration; };
}

async function playTransition(src, callback) {
    if (!video) { callback?.(); return; }
    try {
        video.pause();
        video.currentTime = 0;
        video.src = src;
        await video.play();
        const fb = setTimeout(() => callback?.(), 6000);
        video.onended = () => { clearTimeout(fb); callback?.(); };
    } catch { callback?.(); }
}

/* =========================
   FORM SUBMIT
========================= */
function initFormSubmit() {
    if (!form) return;

    form.addEventListener("submit", async e => {
        e.preventDefault();

        const emailVal = document.getElementById("identifier")?.value.trim();

        // Silent validation - just don't proceed if invalid
        if (!emailVal || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(emailVal)) {
            return;
        }

        const submitBtn = form.querySelector("button[type=submit]");
        submitBtn.disabled = true;

        try {
            await fetch(`${API_BASE}/auth/forgot-password`, {
                method:  "POST",
                headers: { "Content-Type": "application/json" },
                body:    JSON.stringify({ email: emailVal })
            });

            // Generate a unique session ID for this reset request
            const resetSessionId = `reset_${Date.now()}_${Math.random().toString(36).substr(2, 9)}`;
            sessionStorage.setItem("currentResetSessionId", resetSessionId);
            sessionStorage.removeItem("passwordResetCompleted"); // Clear old completion flag

            // Silent success - proceed to check_email
            const REDIRECT = `check_email.html?email=${encodeURIComponent(emailVal)}&sid=${resetSessionId}`;
            if (video) {
                video.pause();
                video.src = "../../assets/videos/hostess/forgot_2.mp4";
                const onEnd = () => {
                    video.removeEventListener("ended", onEnd);
                    window.location.href = REDIRECT;
                };
                video.addEventListener("ended", onEnd);
                video.play().catch(() => {
                    video.removeEventListener("ended", onEnd);
                    window.location.href = REDIRECT;
                });
            } else {
                window.location.href = REDIRECT;
            }

        } catch {
            // Silent error - just re-enable button
            submitBtn.disabled = false;
        }
    });
}

/* =========================
   BACK TO SIGN IN
========================= */
function initGoLogin() {
    if (!goLogin) return;
    goLogin.addEventListener("click", e => {
        e.preventDefault();
        playTransition(
            "../../assets/videos/hostess/forgot_2.mp4",
            () => window.location.href = "back_to_sign_in.html"
        );
    });
}
