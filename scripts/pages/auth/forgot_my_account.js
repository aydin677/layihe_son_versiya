const form = document.getElementById("forgotForm");
const video = document.getElementById("forgotVideo");
const goLogin = document.getElementById("goLogin");

/* =========================
   INIT
========================= */

document.addEventListener("DOMContentLoaded", () => {

    initVideo();
    initFormSubmit();
    initGoLogin();

});

/* =========================
   INTRO VIDEO
========================= */

function initVideo() {

    if (!video) return;

    video.src = "../../assets/videos/hostess/forgot_1.mp4";
    video.muted = true;
    video.playsInline = true;

    video.play().catch(() => {});

    video.onended = () => {

        video.pause();
        video.currentTime = video.duration;

    };

}

/* =========================
   PLAY TRANSITION VIDEO
========================= */

async function playTransition(videoPath, callback) {

    if (!video) {
        callback?.();
        return;
    }

    try {

        video.pause();
        video.currentTime = 0;

        video.src = videoPath;

        await video.play();

        const fallback = setTimeout(() => {
            callback?.();
        }, 6000);

        video.onended = () => {

            clearTimeout(fallback);
            callback?.();

        };

    } catch (err) {

        console.log(err);
        callback?.();

    }

}

/* =========================
   CONTINUE
========================= */

function initFormSubmit() {

    if (!form) return;

    form.addEventListener("submit", (e) => {

        e.preventDefault();

        if (!form.reportValidity()) return;

        playTransition(
            "../../assets/videos/hostess/forgot_2.mp4",
            () => {
                window.location.href = "reset_password.html";
            }
        );

    });

}

/* =========================
   BACK TO SIGN IN
========================= */

function initGoLogin() {

    if (!goLogin) return;

    goLogin.addEventListener("click", (e) => {

        e.preventDefault();

        playTransition(
            "../../assets/videos/hostess/forgot_2.mp4",
            () => {
                window.location.href = "back_to_sign_in.html";
            }
        );

    });

}