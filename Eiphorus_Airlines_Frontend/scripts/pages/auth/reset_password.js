/**
 * reset_password.js
 * URL: reset_password.html?email=...&token=...
 *
 * Password validation UI: register.js ile AYNI kurallar ve checklist.
 * Başarı sonrası → back_to_sign_in.html
 */

const API_BASE = "http://localhost:5123/api";

const form = document.getElementById("resetForm");
const newPasswordInp = document.getElementById("newPassword");
const confirmPwdInp = document.getElementById("confirmPassword");
const toggles = document.querySelectorAll(".toggle-password");
const video = document.getElementById("resetVideo");

// ─── URL parametrelerini al ───────────────────────────────
const params = new URLSearchParams(window.location.search);
const EMAIL = params.get("email") || "";
const TOKEN = params.get("token") || "";

function t(key, fallback = "") {
    return window.translations?.[key] ?? fallback;
}

/* =========================
   VIDEO
========================= */
let videoPausedPosition = 0;
const INTRO_END_TIME = 0.4; // (lazım olsa dəyiş)

if (video) {
    video.src = "../../assets/videos/hostess/reset_password.mp4";
    video.muted = true;
    video.playsInline = true;
    video.load();

    video.addEventListener("loadedmetadata", () => {
        video.currentTime = 0;

        video.play().then(() => {
            const stopIntro = () => {
                if (video.currentTime >= INTRO_END_TIME) {
                    video.pause();
                    videoPausedPosition = video.currentTime;
                    video.removeEventListener("timeupdate", stopIntro);
                }
            };

            video.addEventListener("timeupdate", stopIntro);
        }).catch(() => { });
    });
}

/* =========================
   PASSWORD TOGGLE — register.js ile aynı
========================= */
toggles.forEach(toggle => {
    const icon = toggle.querySelector("img");
    toggle.addEventListener("click", () => {
        const inp = toggle.previousElementSibling;
        if (!inp) return;
        inp.type = inp.type === "password" ? "text" : "password";
        icon.src = inp.type === "password"
            ? "../../assets/images/icons/eye.svg"
            : "../../assets/images/icons/eye-closed.svg";
    });
});

/* =========================
   PASSWORD RULES — register.js ile AYNI
========================= */
const SPECIAL_RE = /[!@#$%^&*()\-_+=]/;
const RULES = [
    { id: "rule-length", test: v => v.length >= 8 },
    { id: "rule-upper", test: v => /[A-Z]/.test(v) },
    { id: "rule-lower", test: v => /[a-z]/.test(v) },
    { id: "rule-digit", test: v => /\d/.test(v) },
    { id: "rule-special", test: v => SPECIAL_RE.test(v) }
];

function updateRules(val) {
    RULES.forEach(rule => {
        const li = document.getElementById(rule.id);
        if (!li) return;
        const pass = rule.test(val);
        li.classList.toggle("rule-pass", pass);
        li.classList.toggle("rule-fail", val.length > 0 && !pass);
        const icon = pass ? "✓" : "☐";
        const span = li.querySelector("span");
        if (span) {
            const langAttr = span.getAttribute("data-lang");
            li.innerHTML = `${icon} <span${langAttr ? ` data-lang="${langAttr}"` : ""}>${span.textContent}</span>`;
        }
    });
}

function allRulesPass(val) {
    return RULES.every(r => r.test(val));
}

/* =========================
   REAL-TIME VALIDATION
========================= */
newPasswordInp?.addEventListener("input", () => {
    updateRules(newPasswordInp.value);
    if (confirmPwdInp?.value) checkMatch();
});

confirmPwdInp?.addEventListener("input", checkMatch);
confirmPwdInp?.addEventListener("blur", checkMatch);

function checkMatch() {
    const el = document.getElementById("errorPasswordMatch");
    if (!el) return;
    if (!confirmPwdInp.value) { el.textContent = ""; return; }
    if (newPasswordInp.value !== confirmPwdInp.value) {
        el.textContent = t("passwords_do_not_match", "Passwords do not match.");
        confirmPwdInp.classList.add("input-error");
        confirmPwdInp.classList.remove("input-ok");
    } else {
        el.textContent = "";
        confirmPwdInp.classList.remove("input-error");
        confirmPwdInp.classList.add("input-ok");
    }
}

/* =========================
   INVALID LINK CHECK
========================= */
document.addEventListener("DOMContentLoaded", () => {
    if (!EMAIL || !TOKEN) {
        const el = document.getElementById("errorFormGlobal");
        if (el) {
            el.textContent = t(
                "error_invalid_reset_link",
                "Invalid or expired reset link. Please request a new one."
            );
        }
        form?.querySelectorAll("input, button[type=submit]")
            .forEach(el => { el.disabled = true; });
    }
});

/* =========================
   FORM SUBMIT
========================= */
if (form) {
    form.addEventListener("submit", async e => {
        e.preventDefault();

        const globalEl = document.getElementById("errorFormGlobal");
        if (globalEl) globalEl.textContent = "";

        const newPwd = newPasswordInp?.value || "";
        const confPwd = confirmPwdInp?.value || "";

        if (!allRulesPass(newPwd)) {
            updateRules(newPwd);
            if (globalEl) globalEl.textContent = t("error_password_rules", "Password must meet all requirements.");
            return;
        }

        if (newPwd !== confPwd) {
            checkMatch();
            return;
        }

        const submitBtn = form.querySelector("button[type=submit]");
        const origText = submitBtn.textContent;
        submitBtn.disabled = true;
        submitBtn.textContent = "…";

        try {
            const res = await fetch(`${API_BASE}/auth/reset-password`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({
                    email: EMAIL,
                    token: decodeURIComponent(TOKEN),
                    newPassword: newPwd,
                    confirmPassword: confPwd
                })
            });

            const data = await res.json();

            if (!res.ok) {
                if (globalEl) globalEl.textContent =
                    data.message || t("error_reset_failed", "Password reset failed. The link may have expired.");
                return;
            }

            // Password reset success → continue video first
            if (video) {
                video.currentTime = videoPausedPosition;

                video.play().then(() => {

                    video.addEventListener("ended", () => {
                        window.location.href = "back_to_sign_in.html";
                    }, { once: true });

                }).catch(() => {
                    window.location.href = "back_to_sign_in.html";
                });

            } else {
                window.location.href = "back_to_sign_in.html";
            }

        } catch {
            if (globalEl) globalEl.textContent = t("network_error", "Network error. Please try again.");
        } finally {
            submitBtn.disabled = false;
            submitBtn.textContent = origText;
        }
    });
}
