const form = document.getElementById("loginForm");
const toggle = document.querySelector(".toggle-password");
const password = document.getElementById("password");
const forgotAccount = document.getElementById("forgotAccount");
const video = document.getElementById("loginVideo");
const registerLink = document.getElementById("goRegister");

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

if (forgotAccount && video) {

    forgotAccount.addEventListener("click", (e) => {
        e.preventDefault();

        video.currentTime = 0;

        const handleEnd = () => {
            video.removeEventListener("ended", handleEnd);
            window.location.href = "forgot_my_account.html";
        };

        video.addEventListener("ended", handleEnd);

        const playPromise = video.play();

        if (playPromise !== undefined) {
            playPromise.catch(() => {
                video.removeEventListener("ended", handleEnd);
                window.location.href = "forgot_my_account.html";
            });
        }
    });

}

/* =========================
   LOGIN SUBMIT
========================= */

if (form) {
    form.addEventListener("submit", (e) => {
        e.preventDefault();

        console.log("Login submit");
    });
}

/* =========================
   VIDEO INIT (STOP AUTOPLAY)
========================= */

if (video) {
    video.pause();
    video.currentTime = 0;
}

/* REGISTER FLOW */
if (registerLink && video) {

    registerLink.addEventListener("click", (e) => {
        e.preventDefault();

        video.currentTime = 0;

        const handleEnd = () => {
            video.removeEventListener("ended", handleEnd);
            window.location.href = "register.html";
        };

        video.addEventListener("ended", handleEnd);

        const playPromise = video.play();

        if (playPromise !== undefined) {
            playPromise.catch(() => {
                video.removeEventListener("ended", handleEnd);
                window.location.href = "register.html";
            });
        }
    });

}

/* =========================
   BACK BUTTON
========================= */

const backButton = document.getElementById("backButton");

if (backButton) {

    backButton.addEventListener("click", (e) => {

        e.preventDefault();

        history.back();

    });

}