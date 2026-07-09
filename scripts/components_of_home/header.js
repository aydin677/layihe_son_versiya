/* =========================
   ELEMENTS
========================= */

const header = document.getElementById("header");

const languageDropdown =
    document.querySelector(".language-dropdown");

const languageButton =
    document.getElementById("langToggle");

/* =========================
   HEADER SCROLL
========================= */

function updateHeader() {

    if (!header) return;

    header.classList.toggle(

        "scrolled",

        window.scrollY > 20

    );

}

window.addEventListener(

    "scroll",

    updateHeader,

    { passive: true }

);

updateHeader();

/* =========================
   LANGUAGE DROPDOWN
========================= */

if (languageDropdown && languageButton) {

    languageButton.addEventListener("click", function (event) {

        event.stopPropagation();

        languageDropdown.classList.toggle("active");

    });

}

/* =========================
   CLOSE DROPDOWN
========================= */

document.addEventListener("click", function (event) {

    if (!languageDropdown) return;

    if (!languageDropdown.contains(event.target)) {

        languageDropdown.classList.remove("active");

    }

});

/* =========================
   CLOSE ON ESC
========================= */

document.addEventListener("keydown", function (event) {

    if (event.key === "Escape") {

        languageDropdown?.classList.remove("active");

    }

});

/* =========================
   MOBILE MENU
========================= */

const menuToggle = document.getElementById("menuToggle");
const navbar = document.querySelector(".navbar");

if (menuToggle && navbar) {

    menuToggle.addEventListener("click", () => {

        menuToggle.classList.toggle("active");
        navbar.classList.toggle("active");

    });

    navbar.querySelectorAll("a").forEach(link => {

        link.addEventListener("click", () => {

            navbar.classList.remove("active");
            menuToggle.classList.remove("active");

        });

    });

}

/* =========================
   RESERVED
========================= */

// Hamburger menu
// Sticky navigation
// Mobile navigation
// will be added later.