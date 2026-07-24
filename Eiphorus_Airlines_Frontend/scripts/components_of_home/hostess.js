/* =========================
   HOSTESS VIDEO
========================= */

export function initHostessVideo() {

    const section = document.querySelector(".hostess-section");
    const video = document.querySelector(".hostess-video");

    if (!section || !video) return;

    let played = false;

    function checkVideo() {

        const rect = section.getBoundingClientRect();

        // Section ekrandadır
        const inView =
            rect.top < window.innerHeight &&
            rect.bottom > 0;

        // Section tamamilə ekrandan çıxıb
        const outOfView =
            rect.bottom <= 0 ||
            rect.top >= window.innerHeight;

        if (inView && !played) {

            played = true;

            video.currentTime = 0;

            video.play().catch(() => {});

        }

        if (outOfView) {

            played = false;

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