/* =========================
   ELEMENTS
========================= */

const video = document.getElementById("hostessVideo");

/* =========================
   INIT
========================= */

function initVideo() {

    if (!video) return;

    video.addEventListener("ended", () => {

        video.pause();

    });

}

/* =========================
   START
========================= */

document.addEventListener("DOMContentLoaded", () => {

    initVideo();

});