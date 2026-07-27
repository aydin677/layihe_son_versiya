/**
 * Currency Selector Component
 * ============================
 * Reusable component that renders a currency selector UI below the
 * language switch buttons on any page that shows prices.
 *
 * Usage: call CurrencySelector.init() after DOMContentLoaded.
 * The component finds the existing .lang-switch element and injects
 * a sibling .currency-switch container immediately after it.
 *
 * Depends on: CurrencyService (must be loaded first)
 */

const CurrencySelector = (() => {

    const SYMBOLS = { AZN: "₼", USD: "$", EUR: "€" };

    /**
     * Build and inject the selector into the page.
     * Safe to call multiple times — will not duplicate the element.
     */
    function init() {
        // Prevent duplicate injection
        if (document.querySelector(".currency-switch")) return;

        const langSwitch = document.querySelector(".lang-switch");
        if (!langSwitch) return; // page has no lang-switch — skip

        // ── Build container ───────────────────────────────────────────
        const container = document.createElement("div");
        container.className = "currency-switch";

        const current = CurrencyService.getCurrent();

        CurrencyService.getAll().forEach(({ code, symbol, labelKey }) => {
            const btn = document.createElement("button");
            btn.type = "button";
            btn.dataset.currencyBtn = code;
            if (code === current) btn.classList.add("active");

            // Symbol span
            const symSpan = document.createElement("span");
            symSpan.className = "currency-symbol";
            symSpan.textContent = symbol;

            // Label span — uses data-lang so language.js will translate it
            const lblSpan = document.createElement("span");
            lblSpan.setAttribute("data-lang", labelKey);
            lblSpan.textContent = window.translations?.[labelKey] || code;

            btn.appendChild(symSpan);
            btn.appendChild(lblSpan);
            container.appendChild(btn);
        });

        // ── Inject after lang-switch ──────────────────────────────────
        langSwitch.insertAdjacentElement("afterend", container);

        // ── Events ───────────────────────────────────────────────────
        container.addEventListener("click", e => {
            const btn = e.target.closest("[data-currency-btn]");
            if (!btn) return;

            const code = btn.dataset.currencyBtn;
            CurrencyService.setCurrent(code);
            _updateActiveButton(container, code);
        });

        // Re-render prices when currency changes (dispatched by CurrencyService)
        window.addEventListener("currencyChanged", () => {
            _updateActiveButton(container, CurrencyService.getCurrent());
            _refreshPricesOnPage();
        });
    }

    /** Highlight the active currency button. */
    function _updateActiveButton(container, activeCode) {
        container.querySelectorAll("[data-currency-btn]").forEach(btn => {
            btn.classList.toggle("active", btn.dataset.currencyBtn === activeCode);
        });
    }

    /**
     * Re-render price elements on the current page after a currency change.
     *
     * Price elements store the raw USD base price in data attributes:
     *   data-base-price="120"  data-passengers="1"
     *
     * The component updates their text content without triggering a full
     * page reload or re-fetching the API.
     */
    function _refreshPricesOnPage() {
        // Total price headings (e.g. "USD 360.00" → "₼ 612.00")
        document.querySelectorAll(".price-total[data-base-price]").forEach(el => {
            const base  = parseFloat(el.dataset.basePrice)  || 0;
            const pax   = parseInt(el.dataset.passengers)   || 1;
            const disp  = CurrencyService.formatTotal(base, pax);
            el.textContent = disp.total;
        });

        // Per-passenger unit price spans
        document.querySelectorAll(".price-unit[data-base-price]").forEach(el => {
            const base = parseFloat(el.dataset.basePrice) || 0;
            el.textContent = CurrencyService.format(base);
        });

        // Also re-render the full flight cards if renderFlights() is available
        // (flight_booking.js exposes window.renderFlights)
        if (typeof window.renderFlights === "function") {
            window.renderFlights();
        }
    }

    return { init };

})();

window.CurrencySelector = CurrencySelector;
