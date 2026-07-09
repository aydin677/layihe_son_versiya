/* =========================
   HOSTESS VIDEO
========================= */

export function initHostessVideo() {

    const section = document.querySelector(".hostess-section");
    const video = document.querySelector(".hostess-video");

    if (!section || !video) return;

    function checkVideo() {

        const rect = section.getBoundingClientRect();

        const visible =
            rect.top < window.innerHeight * 0.7 &&
            rect.bottom > window.innerHeight * 0.3;

        if (visible) {

            if (video.paused) {

                video.currentTime = 0;

                video.play().catch(() => {});

            }

        } else {

            video.pause();

            video.currentTime = 0;

        }

    }

    video.pause();

    video.currentTime = 0;

    window.addEventListener("scroll", checkVideo, { passive: true });

    window.addEventListener("resize", checkVideo);

    window.addEventListener("load", checkVideo);

    checkVideo();

    video.addEventListener("ended", () => {

        video.pause();

    });

}