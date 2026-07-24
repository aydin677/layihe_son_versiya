/* =========================
   FILTER
========================= */

const filterBtns = document.querySelectorAll(".filter-btn");
const cards      = document.querySelectorAll(".dest-card");
const noResults  = document.getElementById("destNoResults");

function applyFilter(filter) {

    let visible = 0;

    cards.forEach(card => {

        const region = card.dataset.region;

        const show = filter === "all" || region === filter;

        card.classList.toggle("hidden", !show);

        if (show) visible++;

    });

    // No-results mesajı
    if (noResults) {
        noResults.classList.toggle("visible", visible === 0);
    }

}

filterBtns.forEach(btn => {

    btn.addEventListener("click", () => {

        filterBtns.forEach(b => b.classList.remove("active"));
        btn.classList.add("active");

        applyFilter(btn.dataset.filter);

    });

});

// Sayfa açılışında tümü göster
applyFilter("all");
