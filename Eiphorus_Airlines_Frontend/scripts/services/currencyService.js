/**
 * Currency Service
 * =================
 * Centralised currency handling for ALL booking flow pages.
 *
 * Architecture:
 *  - Backend is the single source of exchange rates (GET /api/exchange-rates).
 *  - All flight prices are stored in USD in the database.
 *  - This service converts USD → display currency for rendering only.
 *  - Converted prices are NEVER stored as source data.
 *  - Frontend NEVER contacts an external exchange provider directly.
 *
 * Rate priority:
 *   1. Rates fetched from backend API (loaded on init, no caching)
 *   2. Static fallback constants (used only if backend is unreachable)
 *
 * Usage:
 *   await CurrencyService.init();        // call once on DOMContentLoaded
 *   CurrencyService.format(120);         // "$120.00" or "₼204.00" etc.
 *   CurrencyService.setCurrent("AZN");   // persists to localStorage, fires event
 */

const CurrencyService = (() => {

    // ── Constants ─────────────────────────────────────────────────────────

    const STORAGE_KEY = "selected_currency";
    const DEFAULT     = "USD";

    /** UI metadata for each supported currency. */
    const CURRENCIES = {
        USD: { code: "USD", symbol: "$",  labelKey: "currency_usd" },
        AZN: { code: "AZN", symbol: "₼", labelKey: "currency_azn" },
        EUR: { code: "EUR", symbol: "€",  labelKey: "currency_eur" }
    };

    /**
     * Last-resort fallback rates used ONLY when the backend is unreachable.
     * These values are never used for business logic — they exist solely to
     * prevent a blank UI if the API is down during development.
     */
    const EMERGENCY_FALLBACK = {
        USD: 1.0,
        AZN: 1.70,
        EUR: 0.92
    };

    // ── Internal state ────────────────────────────────────────────────────

    /** Active exchange rates: { USD: 1, AZN: 1.70, EUR: 0.92, ... } */
    let _rates       = { ...EMERGENCY_FALLBACK };
    let _initialized = false;

    // ── Rate loading ──────────────────────────────────────────────────────

    /**
     * Load exchange rates from the backend.
     * Falls back to EMERGENCY_FALLBACK if the backend is unavailable.
     * Always fetches fresh rates - no caching to ensure admin changes are reflected immediately.
     */
    async function _loadRates() {
        try {
            // ExchangeRatesAPI is defined in api.js and must be loaded before this file
            if (typeof ExchangeRatesAPI !== "undefined") {
                const data = await ExchangeRatesAPI.get();

                if (data && data.usdToAzn != null && data.usdToEur != null) {
                    // Backend returns: { usdToAzn: 1.7000, usdToEur: 0.8600, updatedAt: "..." }
                    _rates = {
                        USD: 1.0,
                        AZN: Number(data.usdToAzn),
                        EUR: Number(data.usdToEur)
                    };

                    console.info(
                        `[CurrencyService] Rates loaded from backend. ` +
                        `AZN: ${_rates.AZN}, EUR: ${_rates.EUR}. ` +
                        `Updated: ${data.updatedAt}`
                    );
                    _initialized = true;
                    return;
                }
            }
        } catch (e) {
            console.warn("[CurrencyService] Backend rate fetch failed:", e);
        }

        // Backend unreachable — use emergency fallback
        console.warn(
            "[CurrencyService] Using emergency fallback rates. " +
            "Check that backend is running and /api/exchange-rates is accessible."
        );
        _rates       = { ...EMERGENCY_FALLBACK };
        _initialized = true;
    }

    // ── Public API ────────────────────────────────────────────────────────

    /**
     * Initialise the service.
     * Must be called once on DOMContentLoaded before any price is rendered.
     * Always fetches fresh rates to ensure admin changes are reflected.
     */
    async function init() {
        await _loadRates();
    }

    /**
     * Reload exchange rates from backend.
     * Call this after admin updates rates to refresh display immediately.
     */
    async function reload() {
        _initialized = false;
        await _loadRates();
        // Notify all components that rates have changed
        window.dispatchEvent(new CustomEvent("currencyChanged", { 
            detail: { currency: getCurrent(), ratesUpdated: true } 
        }));
    }

    /** @returns {string} Active currency code, e.g. "USD" */
    function getCurrent() {
        const saved = localStorage.getItem(STORAGE_KEY);
        return saved && CURRENCIES[saved] ? saved : DEFAULT;
    }

    /**
     * Set the active display currency and notify all listening components.
     * @param {string} code - e.g. "AZN"
     */
    function setCurrent(code) {
        if (!CURRENCIES[code]) return;
        localStorage.setItem(STORAGE_KEY, code);
        window.dispatchEvent(new CustomEvent("currencyChanged", { detail: { currency: code } }));
    }

    /** @returns {{ code, symbol, labelKey }} */
    function getMeta(code = null) {
        return CURRENCIES[code || getCurrent()];
    }

    /** @returns {Array} All supported currency objects */
    function getAll() {
        return Object.values(CURRENCIES);
    }

    /**
     * Convert a USD amount to the current (or specified) display currency.
     * Always converts FROM USD — never from another display currency.
     * @param {number} usdAmount   - Source amount in USD
     * @param {string} [targetCode]
     * @returns {number}
     */
    function convert(usdAmount, targetCode = null) {
        const code = targetCode || getCurrent();
        const rate = _rates[code] ?? 1;
        return usdAmount * rate;
    }

    /**
     * Format a USD amount as a localised display string.
     * @param {number} usdAmount
     * @param {string} [targetCode]
     * @returns {string} e.g. "$120.00" | "₼204.00" | "€110.40"
     */
    function format(usdAmount, targetCode = null) {
        const code      = targetCode || getCurrent();
        const meta      = CURRENCIES[code];
        const converted = convert(usdAmount, code);
        return `${meta.symbol}${converted.toFixed(2)}`;
    }

    /**
     * Format a per-passenger unit price AND the total for a flight card.
     * Both values are always derived from the USD base — never from each other.
     * @param {number} usdUnitPrice  - Per-passenger USD price
     * @param {number} passengers
     * @param {string} [targetCode]
     * @returns {{ unit: string, total: string, symbol: string, code: string }}
     */
    function formatTotal(usdUnitPrice, passengers = 1, targetCode = null) {
        const code   = targetCode || getCurrent();
        const meta   = CURRENCIES[code];
        const unit   = convert(usdUnitPrice, code);
        const total  = unit * passengers;
        return {
            unit:   `${meta.symbol}${unit.toFixed(2)}`,
            total:  `${meta.symbol}${total.toFixed(2)}`,
            symbol: meta.symbol,
            code
        };
    }

    /**
     * Format a USD amount using a booking's immutable exchange rate snapshot.
     * Used for displaying historical booking prices that must never change.
     * 
     * @param {number} usdAmount - Amount in USD
     * @param {Object} booking - Booking object with exchangeRateAZN and exchangeRateEUR
     * @param {string} [targetCode] - Target currency code (defaults to current selection)
     * @returns {string} Formatted price string
     */
    function formatWithSnapshot(usdAmount, booking, targetCode = null) {
        const code = targetCode || getCurrent();
        const meta = CURRENCIES[code];
        
        if (!meta) return `$${usdAmount.toFixed(2)}`;
        
        // Use USD as-is
        if (code === "USD") {
            return `${meta.symbol}${usdAmount.toFixed(2)}`;
        }
        
        // Use booking's immutable snapshot for historical rates
        let rate = 1;
        if (code === "AZN" && booking.exchangeRateAZN != null) {
            rate = booking.exchangeRateAZN;
        } else if (code === "EUR" && booking.exchangeRateEUR != null) {
            rate = booking.exchangeRateEUR;
        } else {
            // Fallback to current rates if snapshot is missing (shouldn't happen for new bookings)
            rate = _rates[code] ?? 1;
            console.warn(`[CurrencyService] Missing exchange rate snapshot for ${code}, using current rate`);
        }
        
        const converted = usdAmount * rate;
        return `${meta.symbol}${converted.toFixed(2)}`;
    }

    /**
     * Build the selectedBooking price snapshot.
     * Call this when the user clicks "Select Flight".
     * Stores the USD base alongside the current display values so
     * downstream pages always recalculate from USD, never from each other.
     *
     * @param {number} usdBasePrice  - Raw price from backend (USD)
     * @returns {{ basePrice, baseCurrency, selectedCurrency, displayPrice, displayCurrency }}
     */
    function buildPriceSnapshot(usdBasePrice) {
        const code         = getCurrent();
        const displayPrice = convert(usdBasePrice, code);
        return {
            basePrice:       usdBasePrice,
            baseCurrency:    "USD",
            selectedCurrency: code,
            displayPrice:    parseFloat(displayPrice.toFixed(2)),
            displayCurrency: code
        };
    }

    /**
     * True if rates were fetched from a live provider via the backend.
     * False if emergency fallback values are in use.
     */
    function isLive() {
        return _initialized;
    }

    // ── Public object ─────────────────────────────────────────────────────

    return {
        init,
        reload,
        getCurrent, setCurrent,
        getMeta, getAll,
        convert, format, formatTotal,
        formatWithSnapshot,
        buildPriceSnapshot,
        isLive
    };

})();

window.CurrencyService = CurrencyService;
