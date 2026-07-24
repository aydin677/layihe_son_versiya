/**
 * forgot_my_account.js
 * E-posta gönderimi sadece email alır.
 * Backend generic mesaj döner — hesap var/yok bilgisi sızdırılmaz.
 */

const form    = document.getElementById("forgotForm");
const video   = document.getElementById("forgotVideo");
const goLogin = document.getElementById("goLogin");

const API_BASE = "http://localhost:5123/api";

function t(key, fallback = "") {
    return window.translations?.[key] ?? fallback;
}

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
   HELPERS
========================= */
function showMsg(text, isError = true) {
    const el = document.getElementById("forgotMsg");
    if (!el) return;
    el.textContent   = text;
    el.style.display = "block";
    el.style.background = isError ? "#ffeef0" : "#eaffea";
    el.style.color      = isError ? "#e63946"  : "#2e7d32";
}

function setFieldError(id, msg) {
    const el = document.getElementById(id);
    if (el) el.textContent = msg;
}

/* =========================
   FORM SUBMIT
========================= */
function initFormSubmit() {
    if (!form) return;

    form.addEventListener("submit", async e => {
        e.preventDefault();

        const emailVal = document.getElementById("identifier")?.value.trim();

        // Sadece e-posta formatı kontrolü
        if (!emailVal || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(emailVal)) {
            setFieldError("errorEmail", t("error_email_format", "Please enter a valid email address."));
            return;
        }
        setFieldError("errorEmail", "");

        const submitBtn = form.querySelector("button[type=submit]");
        const origText  = submitBtn.textContent;
        submitBtn.disabled    = true;
        submitBtn.textContent = "…";

        try {
            await fetch(`${API_BASE}/auth/forgot-password`, {
                method:  "POST",
                headers: { "Content-Type": "application/json" },
                body:    JSON.stringify({ email: emailVal })
            });

            // Her durumda aynı mesaj — hesap varlığı sızdırılmaz
            showMsg(
                t("forgot_success", "If this account exists, a reset link has been sent to your email."),
                false
            );

            // Butonu devre dışı bırak — tekrar gönderim engelle
            submitBtn.disabled = true;

            // forgot_2.mp4 → bitince check_email.html
            const REDIRECT = "check_email.html";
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
            showMsg(t("network_error", "Network error. Please try again."));
        } finally {
            submitBtn.textContent = origText;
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
