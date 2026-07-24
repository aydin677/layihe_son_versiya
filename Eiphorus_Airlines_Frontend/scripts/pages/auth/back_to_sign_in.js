/**
 * back_to_sign_in.js
 *
 * Login sayfasıyla tamamen aynı validation, API ve localization
 * mantığını kullanır. Kod tekrarı olmadan login akışı yeniden implement edilmiştir.
 *
 * Tek fark: video dosyaları (login_2.mp4 intro, login_3.mp4 forgot flow).
 */

const API_BASE = "http://localhost:5123/api";

const form         = document.getElementById("loginForm");
const toggle       = document.querySelector(".toggle-password");
const password     = document.getElementById("password");
const forgotLink   = document.getElementById("forgotAccount");
const video        = document.getElementById("loginVideo");

// ─── helpers ─────────────────────────────────────────────
function t(key, fallback = "") {
    return window.translations?.[key] ?? fallback;
}

// ─── Video init ───────────────────────────────────────────
if (video) {
    video.src = "../../assets/videos/hostess/login_2.mp4";
    video.muted = true;
    video.playsInline = true;
    video.load();
    video.addEventListener("loadedmetadata", () => {
        video.currentTime = 0;
        video.play().catch(() => {});
    });
    video.addEventListener("ended", () => {
        video.pause();
        video.currentTime = Math.max((video.duration || 0) - 0.05, 0);
    });
}

// ─── Password toggle ──────────────────────────────────────
if (toggle && password) {
    const icon = toggle.querySelector("img");
    toggle.addEventListener("click", () => {
        password.type = password.type === "password" ? "text" : "password";
        icon.src = password.type === "password"
            ? "../../assets/images/icons/eye.svg"
            : "../../assets/images/icons/eye-closed.svg";
    });
}

// ─── Forgot account ───────────────────────────────────────
if (forgotLink) {
    forgotLink.addEventListener("click", e => {
        e.preventDefault();
        if (video) {
            video.pause();
            video.src = "../../assets/videos/hostess/login_3.mp4";
            video.load();
            const onEnd = () => {
                video.removeEventListener("ended", onEnd);
                window.location.href = "forgot_my_account.html";
            };
            video.addEventListener("ended", onEnd);
            video.addEventListener("loadedmetadata", () => {
                video.currentTime = 0;
                video.play().catch(() => {
                    video.removeEventListener("ended", onEnd);
                    window.location.href = "forgot_my_account.html";
                });
            }, { once: true });
        } else {
            window.location.href = "forgot_my_account.html";
        }
    });
}

// ─── Inline error helpers ─────────────────────────────────
// login.js ile aynı pattern — alert() yok
function showError(msg) {
    let el = document.getElementById("loginError");
    if (!el) {
        el = document.createElement("p");
        el.id = "loginError";
        el.className = "field-error";
        el.style.cssText = "font-size:13px; margin:8px 0 0; text-align:center;";
        form?.appendChild(el);
    }
    el.textContent = msg;
}

function clearError() {
    const el = document.getElementById("loginError");
    if (el) el.textContent = "";
}

function showFieldError(inputId, msg) {
    const inp = document.getElementById(inputId);
    if (!inp) return;
    inp.style.boxShadow = msg ? "0 0 0 2px #ff6b6b" : "";

    let span = document.getElementById(`error_${inputId}`);
    if (!span) {
        span = document.createElement("span");
        span.id = `error_${inputId}`;
        span.style.cssText = "color:#ff6b6b; font-size:12px; display:block; margin-top:2px;";
        inp.parentElement?.after(span);
    }
    span.textContent = msg;
}

function clearFieldError(inputId) {
    showFieldError(inputId, "");
    const inp = document.getElementById(inputId);
    if (inp) inp.style.boxShadow = "";
}

// ─── Remember me restore ──────────────────────────────────
document.addEventListener("DOMContentLoaded", () => {
    const remembered = localStorage.getItem("remembered_participant");
    const pnInput    = document.getElementById("participantNumber");
    const rememberBox = document.getElementById("rememberMe");
    if (remembered && pnInput) {
        pnInput.value = remembered;
        if (rememberBox) rememberBox.checked = true;
    }
});

// ─── Real-time validation ─────────────────────────────────
// login.js ile aynı — participant number ve şifre boş kontrolü
document.getElementById("participantNumber")?.addEventListener("input", function () {
    if (this.value.trim()) clearFieldError("participantNumber");
});

password?.addEventListener("input", function () {
    if (this.value) clearFieldError("password");
});

// ─── Form submit — login.js ile birebir aynı API akışı ────
if (form) {
    form.addEventListener("submit", async e => {
        e.preventDefault();
        clearError();

        const participantNumber = document.getElementById("participantNumber")?.value.trim();
        const pwd = password?.value;

        // Validation — login.js ile aynı
        if (!participantNumber) {
            showFieldError("participantNumber", t("fill_all_fields", "Please fill all fields."));
            return;
        }
        if (!pwd) {
            showFieldError("password", t("fill_all_fields", "Please fill all fields."));
            return;
        }

        // Temizle
        clearFieldError("participantNumber");
        clearFieldError("password");

        const submitBtn = form.querySelector("button[type=submit]");
        const origText  = submitBtn.textContent;
        submitBtn.disabled    = true;
        submitBtn.textContent = "…";

        try {
            // login.js ile aynı API çağrısı
            const res = await fetch(`${API_BASE}/auth/login`, {
                method:  "POST",
                headers: { "Content-Type": "application/json" },
                body:    JSON.stringify({ participantNumber, password: pwd })
            });

            const data = await res.json();

            if (!res.ok) {
                // login.js ile aynı hata mesajı
                showError(
                    data.message ||
                    t("invalid_credentials", "Invalid participant number or password.")
                );
                return;
            }

            // login.js ile aynı token ve kullanıcı kaydı
            localStorage.setItem("access_token",  data.token);
            localStorage.setItem("refresh_token", data.refreshToken);
            localStorage.setItem("token_expires", data.expiresAt);
            localStorage.setItem("current_user",  JSON.stringify({
                participantNumber: data.participantNumber,
                fullName:          data.fullName,
                email:             data.email
            }));

            // Remember me
            const rememberBox = document.getElementById("rememberMe");
            if (rememberBox?.checked) {
                localStorage.setItem("remembered_participant", data.participantNumber);
            } else {
                localStorage.removeItem("remembered_participant");
            }

            // Başarı → hemen yönlendir
            window.location.href = "../home/home.html";

        } catch {
            showError(t("network_error", "Network error. Please try again."));
        } finally {
            submitBtn.disabled    = false;
            submitBtn.textContent = origText;
        }
    });
}
