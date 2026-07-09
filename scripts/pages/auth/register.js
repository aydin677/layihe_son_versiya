const form = document.getElementById("registerForm");
const video = document.getElementById("registerVideo");
const goLogin = document.getElementById("goLogin");

const password = document.getElementById("password");
const confirmPassword = document.getElementById("confirmPassword");
const toggles = document.querySelectorAll(".toggle-password");

const citizenship = document.getElementById("citizenship");
const countryCode = document.getElementById("countryCode");

/* =========================
   INIT (ONLY ONCE)
========================= */

document.addEventListener("DOMContentLoaded", () => {

    initVideo();
    initPasswordToggle();

    initGoLogin();
    initFormSubmit();

});

/* =========================
   VIDEO (NO FLICKER FIX)
========================= */

function initVideo() {

    if (!video) return;

    video.src = "../../assets/videos/hostess/register_1.mp4";
    video.muted = true;
    video.playsInline = true;

    video.play().catch(() => { });

    video.onended = () => {
        video.currentTime = video.duration;
    };
}

/* =========================
   SMOOTH VIDEO SWITCH
========================= */

async function playVideo(src, callback) {

    if (!video) return callback?.();

    try {

        video.pause();

        // IMPORTANT: avoid load() flicker
        video.src = src;

        await video.play();

        const fallback = setTimeout(() => {
            callback?.();
        }, 6000);

        video.onended = () => {
            clearTimeout(fallback);
            callback?.();
        };

    } catch (err) {
        console.log("Video error:", err);
        callback?.();
    }
}

/* =========================
   COUNTRIES LOAD
========================= */

async function loadCountries(lang = "az") {

    if (!citizenship || !countryCode) return;

    const selectedCitizenship = citizenship.value;
    const selectedCountryCode = countryCode.value;

    citizenship.innerHTML = "";
    countryCode.innerHTML = "";

    const languageFiles = {
        az: "countries_az.json",
        en: "countries_en.json",
        ru: "countries_ru.json"
    };

    const [namesRes, codesRes] = await Promise.all([
        fetch(`../../data/countries/${languageFiles[lang]}`),
        fetch(`../../data/countries/countries.json`)
    ]);

    const names = await namesRes.json();
    const codes = await codesRes.json();

    const phoneMap = {};

    codes.forEach(item => {
        phoneMap[item.code] = item.phone_code;
    });

    const placeholder1 = document.createElement("option");
    placeholder1.value = "";
    placeholder1.disabled = true;
    placeholder1.selected = true;
    placeholder1.textContent =
        translations?.citizenship || "Vətəndaşlıq";

    citizenship.appendChild(placeholder1);

    const placeholder2 = document.createElement("option");
    placeholder2.value = "";
    placeholder2.disabled = true;
    placeholder2.selected = true;
    placeholder2.textContent =
        translations?.country_code || "Ölkə kodu";

    countryCode.appendChild(placeholder2);

    const sorted = Object.entries(names).sort((a, b) =>
        a[1].localeCompare(b[1], lang)
    );

    sorted.forEach(([code, name]) => {

        const countryOption = document.createElement("option");
        countryOption.value = code;
        countryOption.textContent = name;
        citizenship.appendChild(countryOption);

        const codeOption = document.createElement("option");
        codeOption.value = code;
        codeOption.textContent = `${phoneMap[code] || ""} - ${name}`;
        countryCode.appendChild(codeOption);

    });

    /* =========================
   RESTORE SELECTED VALUES
========================= */

    if (selectedCitizenship) {
        citizenship.value = selectedCitizenship;
    }

    if (selectedCountryCode) {
        countryCode.value = selectedCountryCode;
    }
}



/* =========================
   PASSWORD TOGGLE
========================= */

function initPasswordToggle() {

    toggles.forEach(toggle => {

        const icon = toggle.querySelector("img");

        toggle.addEventListener("click", () => {

            const input = toggle.previousElementSibling;

            if (!input) return;

            if (input.type === "password") {

                input.type = "text";
                icon.src = "../../assets/images/icons/eye-closed.svg";

            } else {

                input.type = "password";
                icon.src = "../../assets/images/icons/eye.svg";

            }

        });

    });

}

/* =========================
   LOGIN VIDEO FLOW
========================= */

function initGoLogin() {

    if (!goLogin) return;

    goLogin.addEventListener("click", (e) => {
        e.preventDefault();

        playVideo(
            "../../assets/videos/hostess/register_2.mp4",
            () => window.location.href = "back_to_sign_in.html"
        );
    });
}

/* =========================
   FORM SUBMIT
========================= */

function initFormSubmit() {

    if (!form) return;

    form.addEventListener("submit", (e) => {
        e.preventDefault();

        if (password.value !== confirmPassword.value) {
            alert("Passwords do not match");
            return;
        }

        playVideo(
            "../../assets/videos/hostess/register_2.mp4",
            () => window.location.href = "back_to_sign_in.html"
        );
    });
}