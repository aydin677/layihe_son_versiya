let translations = {};
let currentLang = localStorage.getItem("lang") || "az";

/* =========================
   PAGE LANGUAGE FILE
========================= */

function getLanguageFile() {

    const path = window.location.pathname.toLowerCase();


    if (path.includes("/pages/auth/"))
        return {
            folder: "auth",
            file: "auth"
        };


    if (path.includes("/pages/errors/"))
        return {
            folder: "errors",
            file: "errors"
        };


    if (path.includes("/pages/home/"))
        return {
            folder: "home",
            file: "home"
        };


    if (path.includes("/pages/flight_booking/"))
        return {
            folder: "flight_booking",
            file: "flight_booking"
        };


    if (path.includes("/pages/destinations/"))
        return {
            folder: "destinations",
            file: "destinations"
        };


    if (path.includes("/pages/check_out/"))
        return {
            folder: "check_out",
            file: "check_out"
        };


    if (path.includes("/pages/my_account/"))
        return {
            folder: "my_account",
            file: "my_account"
        };


    if (path.includes("/pages/admin_panel/"))
        return {
            folder: "admin_panel",
            file: "admin_panel"
        };


    if (path.includes("/pages/services/")) {


        const parts =
            path.split("/").filter(Boolean);



        const fileName =
            parts[parts.length - 1]
                .replace(".html", "");



        const parentFolder =
            parts[parts.length - 2];


        if (parentFolder === "extras") {

            return {

                folder: "services/extras",

                file: "extras"

            };

        }


        return {

            folder: "services",

            file: fileName

        };

    }



    if (path.includes("/pages/legal/")) {

        const legalParts = path.split("/").filter(Boolean);
        const legalFile = legalParts[legalParts.length - 1].replace(".html", "");

        // privacy_policy, cookie_policy, terms_and_conditions — kendi dosyasını yükle
        // Diğer legal sayfaları için fallback: legal.json
        const knownLegalFiles = ["privacy_policy", "cookie_policy", "terms_and_conditions"];

        return {
            folder: "legal",
            file: knownLegalFiles.includes(legalFile) ? legalFile : "legal"
        };

    }



    return {
        folder: "home",
        file: "home"
    };

}

/* =========================
   LOAD LANGUAGE
========================= */

async function loadLanguage(lang) {

    try {

        const page = getLanguageFile();


        let languagePath = "../../data/languages";


        const currentPath =
            window.location.pathname.toLowerCase();


        if (currentPath.includes("/pages/services/extras/")) {

            languagePath = "../../../data/languages";

        }


        const pageRes = await fetch(
            `${languagePath}/${lang}/${page.folder}/${page.file}.json`
        );


        const pageData = await pageRes.json();

        translations = {};

        // home.json içində imports varsa onları da yüklə

        if (pageData.imports) {

            for (const file of pageData.imports) {

                const res = await fetch(
                    `${languagePath}/${lang}/${file}.json`
                );

                const data = await res.json();

                translations = {

                    ...translations,

                    ...data

                };

            }

        }

        // ən sonda home.json özü üstün gəlsin

        translations = {

            ...translations,

            ...pageData

        };

        window.translations = translations;

        currentLang = lang;
        localStorage.setItem("lang", lang);

        applyLanguage();
        await applyPageTitle(lang, languagePath);
        highlightActiveLang(lang);

        // Chatbot ve diğer componentlere dil değişimini bildir
        document.dispatchEvent(new CustomEvent("languageChanged", { detail: { lang } }));

        if (typeof loadCountries === "function") {

            await loadCountries(lang);

        }

        if (typeof loadBookingAirports === "function") {

            await loadBookingAirports();

        }

        if (typeof updateBookingSummary === "function") {

            updateBookingSummary();

        }

        if (typeof renderFlights === "function" &&
            typeof displayedFlights !== "undefined") {

            renderFlights();

        }

    }

    catch (err) {

        console.error("Language load error:", err);

    }

}

/* =========================
   APPLY LANGUAGE (FIXED CORE)
========================= */

function applyLanguage() {

    document.querySelectorAll("[data-lang]").forEach(el => {

        const key = el.getAttribute("data-lang");

        if (!translations.hasOwnProperty(key)) return;

        if (el.tagName === "OPTION") return;

        // For elements that may contain line breaks, use innerHTML
        // and convert \n to <br> tags
        if (translations[key].includes("\n")) {
            el.innerHTML = translations[key].replace(/\n/g, "<br>");
        } else {
            el.textContent = translations[key];
        }

    });

    document.querySelectorAll("[data-lang-placeholder]").forEach(el => {

        const key = el.getAttribute("data-lang-placeholder");

        if (!translations.hasOwnProperty(key)) return;

        el.placeholder = translations[key];

    });

    document.querySelectorAll("option[data-lang]").forEach(option => {

        const key = option.getAttribute("data-lang");

        if (!translations.hasOwnProperty(key)) return;

        option.textContent = translations[key];

    });

    document.querySelectorAll("select").forEach(select => {

        const placeholderOption = select.querySelector("option[value='']");

        if (!placeholderOption) return;

        let key = null;

        if (select.id === "gender") key = "gender";
        if (select.id === "documentType") key = "document_type";
        if (select.id === "citizenship") key = "citizenship";
        if (select.id === "countryCode") key = "country_code";

        if (key && translations.hasOwnProperty(key)) {
            placeholderOption.textContent = translations[key];
        }

    });

}

/* =========================
   APPLY PAGE TITLE
========================= */

async function applyPageTitle(lang, languagePath) {
    try {
        const res = await fetch(`${languagePath}/${lang}/titles_of_pages/titles_of_pages.json`);
        const titles = await res.json();
        
        const path = window.location.pathname.toLowerCase();
        let titleKey = null;
        
        // Path-dən title key-ini müəyyənləşdir
        if (path.includes("/home.html")) titleKey = "home";
        else if (path.includes("/admin_panel.html")) titleKey = "admin_panel";
        else if (path.includes("/login.html")) titleKey = "login";
        else if (path.includes("/register.html")) titleKey = "register";
        else if (path.includes("/verify_email.html")) titleKey = "verify_email";
        else if (path.includes("/check_email.html")) titleKey = "check_email";
        else if (path.includes("/confirm_email.html")) titleKey = "confirm_email";
        else if (path.includes("/forgot_my_account.html")) titleKey = "forgot_my_account";
        else if (path.includes("/reset_password.html")) titleKey = "reset_password";
        else if (path.includes("/back_to_sign_in.html")) titleKey = "back_to_sign_in";
        else if (path.includes("/my_account.html")) titleKey = "my_account";
        else if (path.includes("/destinations.html")) titleKey = "destinations";
        else if (path.includes("/flight_booking.html")) titleKey = "flight_booking";
        else if (path.includes("/check_out.html")) titleKey = "check_out";
        else if (path.includes("/seat_selection.html")) titleKey = "seat_selection";
        else if (path.includes("/check_in.html")) titleKey = "check_in";
        else if (path.includes("/24_7_support.html")) titleKey = "24_7_support";
        else if (path.includes("/extras.html")) titleKey = "extras";
        else if (path.includes("/privacy_policy.html")) titleKey = "privacy_policy";
        else if (path.includes("/terms_and_conditions.html")) titleKey = "terms_and_conditions";
        else if (path.includes("/cookie_policy.html")) titleKey = "cookie_policy";
        else if (path.includes("/404.html")) titleKey = "404";
        else if (path.includes("/invalid_reset_link.html")) titleKey = "invalid_reset_link";
        else if (path.includes("/invalid_verify_email.html")) titleKey = "invalid_verify_email";
        
        if (titleKey && titles[titleKey]) {
            document.title = `${titles[titleKey]} | Eiphorus Airlines`;
        }
    } catch (err) {
        console.error("Page title load error:", err);
    }
}

/* =========================
   SELECT PLACEHOLDER FIX
========================= */

function fixSelectPlaceholders() {

    const citizenship = document.querySelector("#citizenship option[disabled][selected]");
    const countryCode = document.querySelector("#countryCode option[disabled][selected]");

    if (citizenship && translations.citizenship) {
        citizenship.textContent = translations.citizenship;
    }

    if (countryCode && translations.country_code) {
        countryCode.textContent = translations.country_code;
    }

}

/* =========================
   ACTIVE LANGUAGE UI
========================= */

function highlightActiveLang(lang) {

    document.querySelectorAll("[data-lang-btn]").forEach(btn => {

        const isActive =

            btn.getAttribute("data-lang-btn") === lang;

        btn.classList.toggle("active", isActive);

    });

    const currentLanguage =
        document.getElementById("currentLanguage");

    if (currentLanguage) {

        currentLanguage.textContent =
            lang.toUpperCase();

    }

}

/* =========================
   INIT
========================= */

document.addEventListener("DOMContentLoaded", () => {

    loadLanguage(currentLang);

    document.querySelectorAll("[data-lang-btn]").forEach(btn => {

        btn.addEventListener("click", () => {

            loadLanguage(btn.dataset.langBtn);

        });

    });

});

/* =========================
   BACK / FORWARD CACHE (bfcache) RESTORE
   ─────────────────────────────────────────────────────────────────────
   When the browser restores a page from the back-forward cache,
   DOMContentLoaded does NOT fire again — the page wakes up exactly as
   it was frozen.  If the user changed language on a later page, the
   restored page still renders the old language.

   pageshow fires on EVERY page display, including bfcache restores.
   event.persisted is true only for a cached restore (not a fresh load).
   On a fresh load DOMContentLoaded already handled initialisation, so
   we only act when persisted === true.

   We re-read "lang" from localStorage so the restored page always
   reflects whatever the user last selected, regardless of which page
   they were on when they made the change.
========================= */

window.addEventListener("pageshow", (event) => {

    if (!event.persisted) return;   // fresh load — DOMContentLoaded already ran

    const latestLang = localStorage.getItem("lang") || "az";
    loadLanguage(latestLang);

});