/**
 * Airport Service
 * ===============
 * Airport data management and search functionality.
 * Uses AirportsAPI for backend communication.
 * Supports multilingual airport names (AZ, EN, RU).
 */

const AirportService = {
    // Cache for airport data (per language)
    _airportCache: {},
    _cacheTimestamps: {},
    _cacheDuration: 1000 * 60 * 30, // 30 minutes

    /**
     * Get all airports (with caching and language support).
     * @param {boolean} forceRefresh - Force refresh from API
     * @param {string} lang - Language code (az, en, ru). Defaults to localStorage lang
     * @returns {Array} Airport list
     */
    async getAllAirports(forceRefresh = false, lang = null) {
        const language = lang || localStorage.getItem("lang") || "en";

        // Check cache
        if (!forceRefresh && this._airportCache[language] && this._isCacheValid(language)) {
            return this._airportCache[language];
        }

        // Fetch from API with language parameter
        const airports = await AirportsAPI.getAll(language);
        
        // Update cache for this language
        this._airportCache[language] = airports;
        this._cacheTimestamps[language] = Date.now();

        return airports;
    },

    /**
     * Check if cache is still valid for a language.
     * @param {string} lang - Language code
     * @returns {boolean} True if cache is valid
     */
    _isCacheValid(lang) {
        if (!this._cacheTimestamps[lang]) return false;
        return (Date.now() - this._cacheTimestamps[lang]) < this._cacheDuration;
    },

    /**
     * Search airports by code, name, city, or country.
     * @param {string} query - Search query
     * @param {string} lang - Language code
     * @returns {Array} Matching airports
     */
    async searchAirports(query, lang = null) {
        if (!query || query.trim().length === 0) {
            return await this.getAllAirports(false, lang);
        }

        const airports = await this.getAllAirports(false, lang);
        const searchTerm = query.toLowerCase().trim();

        return airports.filter(airport => {
            return (
                airport.code.toLowerCase().includes(searchTerm) ||
                airport.name.toLowerCase().includes(searchTerm) ||
                airport.city.toLowerCase().includes(searchTerm) ||
                airport.country.toLowerCase().includes(searchTerm)
            );
        });
    },

    /**
     * Get airport by IATA code.
     * @param {string} code - Airport IATA code
     * @param {string} lang - Language code
     * @returns {Object|null} Airport details
     */
    async getAirportByCode(code, lang = null) {
        if (!code) return null;
        
        const language = lang || localStorage.getItem("lang") || "en";
        return await AirportsAPI.getByCode(code, language);
    },

    /**
     * Get airports by country.
     * @param {string} country - Country name
     * @param {string} lang - Language code
     * @returns {Array} Airports in the country
     */
    async getAirportsByCountry(country, lang = null) {
        if (!country) return [];
        
        const airports = await this.getAllAirports(false, lang);
        return airports.filter(a => 
            a.country.toLowerCase() === country.toLowerCase()
        );
    },

    /**
     * Get popular airports (top destinations).
     * @param {number} limit - Number of airports to return
     * @param {string} lang - Language code
     * @returns {Array} Popular airports
     */
    async getPopularAirports(limit = 10, lang = null) {
        const airports = await this.getAllAirports(false, lang);
        
        // In a real system, this would be based on booking statistics
        // For now, return airports from major cities
        const majorCities = [
            "Istanbul", "İstanbul", "Стамбул",  // Different language variations
            "London", "Лондон",
            "Paris", "Париж",
            "New York", "Nyu-York", "Нью-Йорк",
            "Dubai", "Dubay", "Дубай",
            "Singapore", "Sinqapur", "Сингапур",
            "Tokyo", "Tokio", "Токио",
            "Los Angeles", "Los Anceles", "Лос-Анджелес",
            "Frankfurt", "Франкфурт",
            "Amsterdam", "Амстердам"
        ];

        return airports
            .filter(a => majorCities.some(city => a.city.toLowerCase().includes(city.toLowerCase())))
            .slice(0, limit);
    },

    /**
     * Format airport display string.
     * @param {Object} airport - Airport object
     * @param {string} format - Format type (short, medium, long)
     * @returns {string} Formatted airport string
     */
    formatAirportDisplay(airport, format = "medium") {
        if (!airport) return "N/A";

        switch (format) {
            case "short":
                return airport.code;
            case "medium":
                return `${airport.code} - ${airport.city}`;
            case "long":
                return `${airport.name} (${airport.code}) - ${airport.city}, ${airport.country}`;
            default:
                return `${airport.code} - ${airport.city}`;
        }
    },

    /**
     * Get distance between two airports (approximate).
     * Note: This is a simplified calculation. Real implementation would use actual coordinates.
     * @param {Object} airport1 - First airport
     * @param {Object} airport2 - Second airport
     * @returns {number} Distance in kilometers (approximate)
     */
    calculateDistance(airport1, airport2) {
        // This is a placeholder. In a real system, you would use the Haversine formula
        // with actual latitude/longitude coordinates from the airport data.
        return 1000; // Placeholder value
    },

    /**
     * Group airports by country.
     * @param {string} lang - Language code
     * @returns {Object} Airports grouped by country
     */
    async getAirportsByCountryGroups(lang = null) {
        const airports = await this.getAllAirports(false, lang);
        const grouped = {};

        airports.forEach(airport => {
            if (!grouped[airport.country]) {
                grouped[airport.country] = [];
            }
            grouped[airport.country].push(airport);
        });

        // Sort airports within each country by city name
        Object.keys(grouped).forEach(country => {
            grouped[country].sort((a, b) => a.city.localeCompare(b.city));
        });

        return grouped;
    },

    /**
     * Validate airport code format.
     * @param {string} code - Airport code
     * @returns {boolean} True if valid IATA format
     */
    isValidIATACode(code) {
        if (!code) return false;
        // IATA codes are 3 uppercase letters
        return /^[A-Z]{3}$/.test(code.toUpperCase());
    },

    /**
     * Clear airport cache (for all languages or specific language).
     * @param {string} lang - Optional: clear only specific language cache
     */
    clearCache(lang = null) {
        if (lang) {
            delete this._airportCache[lang];
            delete this._cacheTimestamps[lang];
        } else {
            this._airportCache = {};
            this._cacheTimestamps = {};
        }
    },

    /**
     * Reload airports when language changes.
     * @param {string} newLang - New language code
     */
    async onLanguageChange(newLang) {
        // Force refresh airports in the new language
        return await this.getAllAirports(true, newLang);
    }
};

// Make available globally
window.AirportService = AirportService;
