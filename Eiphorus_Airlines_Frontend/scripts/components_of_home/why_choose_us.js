/* =========================
   WHY CHOOSE US - DYNAMIC AIRPORT COUNT
========================= */

/**
 * Fetch and display the actual number of airports from the backend.
 * Updates the "120+ Destinations" card with real data.
 */
async function loadAirportsCount() {
    const airportsCountElement = document.getElementById("airportsCount");
    
    if (!airportsCountElement) return;

    try {
        // Fetch all airports from the backend
        const airports = await AirportsAPI.getAll();
        
        if (!airports || !Array.isArray(airports)) {
            // Fallback if API fails
            airportsCountElement.textContent = "-";
            return;
        }

        const count = airports.length;
        
        // Display only the number, without "+" suffix
        airportsCountElement.textContent = count.toString();
        
    } catch (error) {
        console.error("Failed to load airports count:", error);
        airportsCountElement.textContent = "-";
    }
}

/* =========================
   INIT
========================= */

// Load airports count on page load
document.addEventListener("DOMContentLoaded", () => {
    loadAirportsCount();
});

// Reload airports count when language changes (in case data is language-specific)
document.addEventListener("languageChanged", () => {
    loadAirportsCount();
});
