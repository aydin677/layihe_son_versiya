/* =========================
   LAST UPDATED DATE
========================= */

const lastUpdated = document.getElementById("lastUpdated");

if (lastUpdated) {

    const t = window.translations || {};

    const label = t.legal_last_updated || "Last updated";

    lastUpdated.textContent = `${label}: January 2026`;

}
