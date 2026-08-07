/* =========================
   DESTINATIONS - CARD NAVIGATION
========================= */

document.addEventListener("DOMContentLoaded", () => {

    // Get all destination cards
    const destinationCards = document.querySelectorAll('.destination-card');

    // Add click handler to each card
    destinationCards.forEach(card => {
        card.style.cursor = 'pointer';
        
        card.addEventListener('click', () => {
            window.location.href = 'http://127.0.0.1:5500/Eiphorus_Airlines_Frontend/pages/destinations/destinations.html';
        });
    });

});
