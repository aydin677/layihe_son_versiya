/* =========================
   LAST UPDATED DATE
========================= */

function updateLastUpdatedText() {
    const lastUpdated = document.getElementById("lastUpdated");

    if (!lastUpdated) return;

    const t = window.translations || {};

    // Determine which translation key to use based on current page
    const currentPath = window.location.pathname;
    let lastUpdatedText = "Last updated: January 2026"; // fallback

    if (currentPath.includes("privacy_policy.html")) {
        lastUpdatedText = t.privacy_last_updated || "Last updated: January 2026";
    } else if (currentPath.includes("terms_and_conditions.html")) {
        lastUpdatedText = t.terms_last_updated || "Last updated: January 2026";
    } else if (currentPath.includes("cookie_policy.html")) {
        lastUpdatedText = t.cookie_last_updated || "Last updated: January 2026";
    }

    lastUpdated.textContent = lastUpdatedText;
}

// Initial update
updateLastUpdatedText();

// Listen for language changes
document.addEventListener("languageChanged", () => {
    updateLastUpdatedText();
});
