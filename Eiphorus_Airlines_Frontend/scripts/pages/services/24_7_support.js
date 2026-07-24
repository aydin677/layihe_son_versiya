/* =========================
   FAQ ACCORDION
========================= */

const faqItems = document.querySelectorAll(".faq-item");

faqItems.forEach(item => {

    const btn = item.querySelector(".faq-question");

    if (!btn) return;

    btn.addEventListener("click", () => {

        const isOpen = item.classList.contains("open");

        // Tüm diğerlerini kapat
        faqItems.forEach(i => i.classList.remove("open"));

        // Tıklananı toggle et
        if (!isOpen) item.classList.add("open");

    });

});

/* =========================
   LIVE CHAT BUTTON
========================= */

const liveChatBtn = document.getElementById("liveChatBtn");

if (liveChatBtn) {

    liveChatBtn.addEventListener("click", () => {

        const t = window.translations || {};

        alert(t.support_live_cta || "Live chat coming soon.");

    });

}

/* =========================
   CONTACT FORM
========================= */

const supportForm    = document.getElementById("supportForm");
const supportSuccess = document.getElementById("supportSuccess");

if (supportForm) {

    supportForm.addEventListener("submit", async e => {

        e.preventDefault();

        const t = window.translations || {};

        const name    = document.getElementById("supportName")?.value.trim();
        const email   = document.getElementById("supportEmail")?.value.trim();
        const subject = document.getElementById("supportSubject")?.value.trim();
        const message = document.getElementById("supportMessage")?.value.trim();

        if (!name || !email || !subject || !message) return;

        // TODO: API entegrasyonu — POST /api/contact
        // const res = await fetch(`${window.API_BASE_URL}/contact`, {
        //     method: "POST",
        //     headers: { "Content-Type": "application/json" },
        //     body: JSON.stringify({ fullName: name, email, subject, message })
        // });

        // Şimdilik başarılı göster
        supportForm.reset();

        if (supportSuccess) {
            supportSuccess.classList.remove("hidden");

            setTimeout(() => {
                supportSuccess.classList.add("hidden");
            }, 5000);
        }

    });

}
