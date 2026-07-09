const form = document.getElementById("resetForm");
const video = document.getElementById("resetVideo");
const password = document.getElementById("newPassword");
const confirmPassword = document.getElementById("confirmPassword");
const toggles = document.querySelectorAll(".toggle-password");

/* =========================
   INTRO VIDEO
========================= */

/* =========================
   INTRO VIDEO
========================= */

const PAUSE_TIME = 0.4;

if (video) {

    video.src = "../../assets/videos/hostess/reset_1.mp4";
    video.load();

    video.addEventListener("loadedmetadata", () => {

        video.currentTime = 0;

        const stopAtPauseTime = () => {

            if (video.currentTime >= PAUSE_TIME) {

                video.pause();
                video.currentTime = PAUSE_TIME;

                video.removeEventListener("timeupdate", stopAtPauseTime);

            }

        };

        video.addEventListener("timeupdate", stopAtPauseTime);

        video.play().catch(() => {});

    });

}

/* =========================
   PASSWORD TOGGLE
========================= */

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

/* =========================
   RESET PASSWORD
========================= */

if (form && video) {

    form.addEventListener("submit", (e) => {

        e.preventDefault();

        if (password.value !== confirmPassword.value) {

            alert("Passwords do not match.");
            return;

        }

        const handleEnd = () => {

            video.removeEventListener("ended", handleEnd);

            window.location.href = "back_to_sign_in.html";

        };

        video.addEventListener("ended", handleEnd);

        video.play().catch(() => {

            video.removeEventListener("ended", handleEnd);

            window.location.href = "back_to_sign_in.html";

        });

    });

}