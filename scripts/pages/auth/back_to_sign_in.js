const form = document.getElementById("loginForm");
const password = document.getElementById("password");
const toggle = document.querySelector(".toggle-password");
const forgotAccount = document.getElementById("forgotAccount");
const video = document.getElementById("loginVideo");

/* =========================
   INTRO VIDEO
========================= */

if (video) {

    video.src = "../../assets/videos/hostess/login_2.mp4";
    video.load();

    video.addEventListener("loadedmetadata", () => {

        video.currentTime = 0;

        video.play().catch(() => {});

    });

    video.addEventListener("ended", () => {

        video.pause();

        // Son kadrda saxla
        video.currentTime = Math.max(video.duration - 0.05, 0);

    });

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

if (forgotAccount && video) {

    forgotAccount.addEventListener("click", (e) => {
        e.preventDefault();

        video.pause();
        video.currentTime = 0;

        // login_3 videosuna keç
        video.src = "../../assets/videos/hostess/login_3.mp4";
        video.load();

        const handleEnd = () => {
            video.removeEventListener("ended", handleEnd);
            window.location.href = "forgot_my_account.html";
        };

        video.addEventListener("ended", handleEnd);

        video.onloadedmetadata = () => {

            video.currentTime = 0;

            const playPromise = video.play();

            if (playPromise !== undefined) {
                playPromise.catch(() => {
                    video.removeEventListener("ended", handleEnd);
                    window.location.href = "forgot_my_account.html";
                });
            }

        };

    });

}

/* =========================
   LOGIN
========================= */

if (form) {

    form.addEventListener("submit", (e) => {

        e.preventDefault();

        console.log({

            participantNumber:
                document.getElementById("participantNumber").value,

            password:
                password.value

        });

        // TODO:
        // Backend login API buraya qoşulacaq.

    });

}