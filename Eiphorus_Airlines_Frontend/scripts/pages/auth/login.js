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
    registerLink.addEventListener("click", e => {
        e.preventDefault();
        video.currentTime = 0;
        const onEnd = () => {
            video.removeEventListener("ended", onEnd);
            window.location.href = "register.html";
        };
        video.addEventListener("ended", onEnd);
        video.play().catch(() => {
            video.removeEventListener("ended", onEnd);
            window.location.href = "register.html";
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
                showError(data.message || t.invalid_credentials || "Invalid participant number or password.");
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

            // Başarı → hemen yönlendir
            window.location.href = "../home/home.html";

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
