/* ═══════════════════════════════════════════════════════════════
   ADMIN PANEL
   ═══════════════════════════════════════════════════════════════ */

const API_BASE = "http://localhost:5123/api";

/* ═══════════════════════════════════════════════════════════════
   NUMERIC INPUT VALIDATION
   ═══════════════════════════════════════════════════════════════ */

/**
 * Prevents non-numeric input in price/rate fields
 * Blocks: letters (including 'e'), symbols (except decimal point and minus)
 * Allows: digits (0-9), decimal point (.), minus sign (-), navigation keys
 */
function preventNonNumericInput(event) {
    const key = event.key;
    const input = event.target;
    
    // Allow: Backspace, Delete, Tab, Escape, Enter, Arrow keys, Home, End
    const allowedKeys = ['Backspace', 'Delete', 'Tab', 'Escape', 'Enter', 
                         'ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 
                         'Home', 'End'];
    
    if (allowedKeys.includes(key)) {
        return; // Allow navigation keys
    }
    
    // Allow: Ctrl+A, Ctrl+C, Ctrl+V, Ctrl+X, Ctrl+Z
    if (event.ctrlKey || event.metaKey) {
        return; // Allow copy/paste/select all
    }
    
    // Block the letter 'e' and 'E' (scientific notation)
    if (key === 'e' || key === 'E') {
        event.preventDefault();
        return;
    }
    
    // Allow: digits (0-9)
    if (/^\d$/.test(key)) {
        return;
    }
    
    // Allow: decimal point (.) - but only one
    if (key === '.') {
        if (input.value.includes('.')) {
            event.preventDefault(); // Already has a decimal point
        }
        return;
    }
    
    // Allow: minus sign (-) - but only at the start
    if (key === '-') {
        if (input.selectionStart !== 0 || input.value.includes('-')) {
            event.preventDefault(); // Not at start or already has minus
        }
        return;
    }
    
    // Block everything else (letters, symbols, etc.)
    event.preventDefault();
}

/* ═══════════════════════════════════════════════════════════════
   AUTH CHECK
   ═══════════════════════════════════════════════════════════════ */

function parseJwt(token) {
    try {
        const base64Url = token.split('.')[1];
        const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
        const jsonPayload = decodeURIComponent(atob(base64).split('').map(c => {
            return '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2);
        }).join(''));
        return JSON.parse(jsonPayload);
    } catch (e) {
        return null;
    }
}

function getCabinClassTranslationKey(cabinClass) {
    const classMap = {
        'Economy': 'aircrafts_modal_class_economy',
        'PremiumEconomy': 'aircrafts_modal_class_premium_economy',
        'Business': 'aircrafts_modal_class_business',
        'First': 'aircrafts_modal_class_first'
    };
    return classMap[cabinClass] || 'aircrafts_modal_class_economy';
}

function checkAdminAccess() {
    const token = localStorage.getItem("access_token");
    
    if (!token) {
        // Not logged in - redirect to login
        window.location.href = "../auth/login.html?returnUrl=" + 
            encodeURIComponent(window.location.pathname);
        return false;
    }

    // Parse JWT to check role
    const payload = parseJwt(token);
    
    if (!payload) {
        // Invalid token
        localStorage.clear();
        window.location.href = "../auth/login.html";
        return false;
    }

    // Check if user has Admin role
    const role = payload["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"] || 
                 payload.role;
    
    if (role !== "Admin") {
        // Not an admin - redirect to home (silent, no popup)
        window.location.href = "../home/home.html";
        return false;
    }

    return true;
}

// Debounce timer for flight number validation
let flightNumberValidationTimer = null;
// Debounce timer for aircraft availability validation
let aircraftAvailabilityTimer = null;

/**
 * Enforce EA prefix and digits-only format for flight number
 */
function enforceFlightNumberFormat(event) {
    const input = event.target;
    let value = input.value;
    
    // Always ensure EA prefix
    if (!value.startsWith('EA')) {
        value = 'EA';
    }
    
    // Extract only the digits after EA
    const afterEA = value.substring(2);
    const digitsOnly = afterEA.replace(/\D/g, '');
    
    // Set the cleaned value
    const newValue = 'EA' + digitsOnly;
    
    if (input.value !== newValue) {
        input.value = newValue;
    }
    
    // Trigger validation
    debounceFlightNumberValidation();
}

/**
 * Debounced flight number validation
 * Checks if the flight number already exists in the system
 */
function debounceFlightNumberValidation() {
    clearTimeout(flightNumberValidationTimer);
    flightNumberValidationTimer = setTimeout(validateFlightNumber, 500);
}

/**
 * Validate flight number uniqueness
 */
async function validateFlightNumber() {
    const input = document.getElementById("flightNumber");
    const errorDiv = document.getElementById("flightNumberError");
    
    if (!input || !errorDiv) {
        return;
    }
    
    const flightNumber = input.value.trim();
    
    // Clear error if only EA (no digits)
    if (flightNumber === 'EA' || flightNumber.length <= 2) {
        clearValidationError("flightNumber");
        return;
    }
    
    try {
        // Check if we're in edit mode
        const modal = document.getElementById("addFlightModal");
        const isEditMode = modal?.dataset.editMode === "true";
        const originalFlightNumber = modal?.dataset.originalFlightNumber;
        
        // In edit mode, don't validate if the number hasn't changed
        if (isEditMode && originalFlightNumber && 
            flightNumber.toLowerCase() === originalFlightNumber.toLowerCase()) {
            clearValidationError("flightNumber");
            return;
        }
        
        // Fetch all flights from backend
        const response = await apiFetch("/flights");
        
        if (!response || !response.ok) {
            return; // Fail silently if we can't check
        }
        
        const responseData = await response.json();
        
        // Extract flights array from response data
        const flights = responseData.data || responseData;
        
        if (!Array.isArray(flights)) {
            console.error('Flight data is not an array:', flights);
            return;
        }
        
        // Check if flight number exists (case-insensitive)
        const exists = flights.some(flight => 
            flight.flightNumber.toLowerCase() === flightNumber.toLowerCase()
        );
        
        if (exists) {
            const message = window.translations?.flights_modal_flight_number_exists || 
                "Bu uçuş nömrəsi artıq mövcuddur.";
            showValidationError("flightNumber", message);
        } else {
            clearValidationError("flightNumber");
        }
    } catch (error) {
        console.error("Flight number validation error:", error);
        // Fail silently - don't block user if validation fails
    }
}

/**
 * Debounced aircraft availability validation
 */
function debounceAircraftAvailability() {
    console.log('[Aircraft Availability] Debounce triggered - validation will run in 300ms');
    clearTimeout(aircraftAvailabilityTimer);
    aircraftAvailabilityTimer = setTimeout(validateAircraftAvailability, 300);
}

/**
 * ═══════════════════════════════════════════════════════════════════════
 * AIRCRAFT AVAILABILITY VALIDATION
 * ═══════════════════════════════════════════════════════════════════════
 * Calls backend validation endpoint to check if aircraft is available.
 * Shows error message directly under the Aircraft field if unavailable.
 * 
 * Backend validation checks:
 * 1. Real UTC time intervals (not just calendar dates)
 * 2. Aircraft location continuity (where aircraft ends up after each flight)
 * 3. Minimum 1-hour turnaround time between flights
 * 4. For Round Trip: uses return leg arrival location as final location
 * 5. For One Way: uses outbound arrival location as final location
 * ═══════════════════════════════════════════════════════════════════════
 */
async function validateAircraftAvailability() {
    // Clear any existing errors first
    clearValidationError("flightAircraft");
    
    // Get all required form elements
    const aircraftSelect = document.getElementById("flightAircraft");
    const dateInput = document.getElementById("flightDate");
    const timeInput = document.getElementById("flightDepartureTime");
    const durationInput = document.getElementById("flightDuration");
    const departureAirportSelect = document.getElementById("flightDepartureAirport");
    const arrivalAirportSelect = document.getElementById("flightArrivalAirport");
    const tripTypeSelect = document.getElementById("flightTripType");
    
    if (!aircraftSelect || !dateInput || !timeInput || !durationInput || 
        !departureAirportSelect || !arrivalAirportSelect || !tripTypeSelect) {
        return;
    }
    
    // Get values
    const aircraftId = parseInt(aircraftSelect.value, 10);
    const flightDate = dateInput.value;
    const departureTime = timeInput.value;
    const duration = parseInt(durationInput.value, 10);
    const departureAirportId = parseInt(departureAirportSelect.value, 10);
    const arrivalAirportId = parseInt(arrivalAirportSelect.value, 10);
    const isRoundTrip = tripTypeSelect.value === "RoundTrip";
    
    // Need all required data to validate
    if (!aircraftId || !flightDate || !departureTime || !duration || 
        !departureAirportId || !arrivalAirportId) {
        return;
    }
    
    // Build request object
    const requestData = {
        aircraftId,
        flightDate,
        departureTime,
        departureAirportId,
        arrivalAirportId,
        durationMinutes: duration,
        isRoundTrip
    };
    
    // Add return flight data if round trip
    if (isRoundTrip) {
        const returnDateInput = document.getElementById("flightReturnDate");
        const returnTimeInput = document.getElementById("flightReturnDepartureTime");
        const returnDurationInput = document.getElementById("flightReturnDuration");
        const returnDepartureAirportSelect = document.getElementById("flightReturnDepartureAirport");
        const returnArrivalAirportSelect = document.getElementById("flightReturnArrivalAirport");
        
        if (returnDateInput && returnTimeInput && returnDurationInput &&
            returnDepartureAirportSelect && returnArrivalAirportSelect) {
            
            const returnDate = returnDateInput.value;
            const returnTime = returnTimeInput.value;
            const returnDuration = parseInt(returnDurationInput.value, 10);
            const returnDepartureAirportId = parseInt(returnDepartureAirportSelect.value, 10);
            const returnArrivalAirportId = parseInt(returnArrivalAirportSelect.value, 10);
            
            if (returnDate && returnTime && returnDuration && 
                returnDepartureAirportId && returnArrivalAirportId) {
                
                requestData.returnFlightDate = returnDate;
                requestData.returnDepartureTime = returnTime;
                requestData.returnDurationMinutes = returnDuration;
                requestData.returnDepartureAirportId = returnDepartureAirportId;
                requestData.returnArrivalAirportId = returnArrivalAirportId;
            } else {
                // Round trip but return data not complete yet
                return;
            }
        } else {
            return;
        }
    }
    
    // Check if we're editing (exclude current flight from validation)
    const modal = document.getElementById("addFlightModal");
    const isEditMode = modal?.dataset.editMode === "true";
    const editFlightId = modal?.dataset.editFlightId;
    
    if (isEditMode && editFlightId) {
        requestData.excludeFlightId = parseInt(editFlightId, 10);
    }
    
    try {
        // Call backend validation endpoint
        const response = await apiFetch("/flights/validate-aircraft-availability", {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify(requestData)
        });
        
        if (!response || !response.ok) {
            // API call failed, fail silently
            return;
        }
        
        const result = await response.json();
        
        // Check if aircraft is unavailable
        if (result.data && result.data.available === false) {
            // Show error message under aircraft field
            const errorMessage = window.translations?.flights_validation_aircraft_conflict || 
                "Seçilmiş təyyarə bu vaxt aralığında başqa uçuş üçün istifadə olunur və ya başqa hava limanı üçün nəzərdə tutulub.";
            showValidationError("flightAircraft", errorMessage);
        } else {
            // Aircraft is available, clear any errors
            clearValidationError("flightAircraft");
        }
    } catch (error) {
        // Fail silently
        console.error('[Aircraft Availability] Validation error:', error);
    }
}

/* ═══════════════════════════════════════════════════════════════
   INITIALIZATION
   ═══════════════════════════════════════════════════════════════ */

document.addEventListener("DOMContentLoaded", () => {
    // Check admin access first
    if (!checkAdminAccess()) {
        return;
    }

    // Initialize UI
    initializeAccountInfo();
    initializeLanguageDropdown();
    initializeAccountDropdown();
    initializeNavigation();
    initializeResponsiveMenu();
    initializeDashboardCardNavigation();
    loadDashboardStats();
    
    // Initialize CurrencyService for price conversion
    if (window.CurrencyService) {
        CurrencyService.init().catch(err => {
            console.warn("[Admin Panel] CurrencyService init failed:", err);
        });
    }

    // Listen for language changes to update dynamic content
    document.addEventListener("languageChanged", () => {
        updateBookingStatusTranslations();
        updateUserStatusTranslations();
        updateUserGenderTranslations();
        updateUserDocumentTypeTranslations();
        updateFlightTypeTranslations();
        updateFlightStatusTranslations();
        updateAirportStatusTranslations();
        updateDashboardStats(); // Re-translate dashboard stats
        updateSearchPlaceholders(); // Update search placeholders
        reloadAirportsForLanguage(); // Reload airports with new language
        
        // Reload and re-render flights with new language for immediate localization updates
        const flightsSection = document.getElementById("flights-section");
        if (flightsSection && flightsSection.classList.contains("active")) {
            // Clear cached data to force reload with new language
            flightsData = null;
            filteredFlightsData = null;
            loadFlightsData().then(() => {
                // After reloading, update modal if open
                updateFlightDetailsModalIfOpen();
            });
        }
        
        // Re-render extras pricing form if active to update localized names/categories
        const extrasSection = document.getElementById("extras-section");
        if (extrasSection && extrasSection.classList.contains("active") && extrasPricingData.length > 0) {
            populateExtrasPricingForm();
        }
        
        // Update seat pricing "Free" text if seats section is active
        const seatsSection = document.getElementById("seats-section");
        if (seatsSection && seatsSection.classList.contains("active")) {
            updateAllSeatConvertedPrices();
        }
        
        // Re-render reports charts if active to update localized month names
        const reportsSection = document.getElementById("reports-section");
        if (reportsSection && reportsSection.classList.contains("active") && reportsData) {
            renderReports(reportsData);
        }
    });
    
    // Listen for currency changes to update flight prices immediately
    window.addEventListener("currencyChanged", (e) => {
        const flightsSection = document.getElementById("flights-section");
        if (flightsSection && flightsSection.classList.contains("active") && (flightsData || filteredFlightsData)) {
            // Update active state of currency buttons to match global currency
            const currentCurrency = getFlightsAdminCurrency();
            const currencyButtons = document.querySelectorAll(".flights-currency-switcher .currency-btn");
            currencyButtons.forEach(btn => {
                if (btn.dataset.currency === currentCurrency) {
                    btn.classList.add("active");
                } else {
                    btn.classList.remove("active");
                }
            });
            
            // Re-render table with new currency/rates
            renderFlightsTable(filteredFlightsData || flightsData);
        }
    });
});

/* ═══════════════════════════════════════════════════════════════
   ACCOUNT INFO
   ═══════════════════════════════════════════════════════════════ */

function initializeAccountInfo() {
    const currentUser = JSON.parse(localStorage.getItem("current_user") || "{}");
    
    // Admin Panel uses different IDs
    const adminProfileName = document.getElementById("adminProfileName");
    const adminParticipantNumber = document.getElementById("adminParticipantNumber");
    
    // Update admin profile name in navbar
    if (adminProfileName && currentUser.fullName) {
        adminProfileName.textContent = currentUser.fullName;
    }
    
    // Update participant number if available
    if (adminParticipantNumber && currentUser.participantNumber) {
        adminParticipantNumber.textContent = currentUser.participantNumber;
    }
    
    // Also update regular account info if elements exist (for other pages)
    const accountFullName = document.getElementById("accountFullName");
    const accountParticipantNumber = document.getElementById("accountParticipantNumber");
    
    if (accountFullName && currentUser.fullName) {
        accountFullName.textContent = currentUser.fullName;
    }
    
    if (accountParticipantNumber && currentUser.participantNumber) {
        accountParticipantNumber.textContent = currentUser.participantNumber;
    }
    
    // Initialize copy button for admin participant number
    initializeCopyParticipantButton();
}

/* ── Copy Participant Number (Admin Panel) ───────────────────── */

function initializeCopyParticipantButton() {
    const copyBtn = document.getElementById("copyAdminParticipantBtn");
    const participantNumberEl = document.getElementById("adminParticipantNumber");
    
    if (!copyBtn || !participantNumberEl) return;
    
    copyBtn.addEventListener("click", function (e) {
        e.stopPropagation();
        
        const participantNumber = participantNumberEl.textContent.trim();
        
        if (!participantNumber) return;
        
        // Copy to clipboard
        navigator.clipboard.writeText(participantNumber).then(() => {
            // Visual feedback: change icon briefly
            const originalHTML = copyBtn.innerHTML;
            copyBtn.innerHTML = `
                <svg xmlns="http://www.w3.org/2000/svg" width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                    <polyline points="20 6 9 17 4 12"></polyline>
                </svg>
            `;
            copyBtn.style.color = "#28a745";
            
            // Reset after 1.5 seconds
            setTimeout(() => {
                copyBtn.innerHTML = originalHTML;
                copyBtn.style.color = "";
            }, 1500);
        }).catch(() => {
            // Fallback: show error state
            copyBtn.style.color = "#dc3545";
            setTimeout(() => {
                copyBtn.style.color = "";
            }, 1500);
        });
    });
}

/* ═══════════════════════════════════════════════════════════════
   LANGUAGE DROPDOWN (UI ONLY - localization handled by global language.js)
   ═══════════════════════════════════════════════════════════════ */

function initializeLanguageDropdown() {
    const langToggle = document.getElementById("langToggle");
    const languageMenu = document.getElementById("languageMenu");

    if (!langToggle || !languageMenu) return;

    // Toggle dropdown
    langToggle.addEventListener("click", (e) => {
        e.stopPropagation();
        languageMenu.classList.toggle("active");
    });

    // Close dropdown when clicking outside
    document.addEventListener("click", (e) => {
        if (!langToggle.contains(e.target) && !languageMenu.contains(e.target)) {
            languageMenu.classList.remove("active");
        }
    });

    // Note: Dropdown stays open when language is selected
    // global language.js handles the actual language switching
}

/* ═══════════════════════════════════════════════════════════════
   ACCOUNT DROPDOWN
   ═══════════════════════════════════════════════════════════════ */

function initializeAccountDropdown() {
    const accountToggle = document.getElementById("accountToggle");
    const accountMenu = document.getElementById("accountMenu");
    const logoutBtn = document.getElementById("logoutBtn");
    const goToProfileBtn = document.getElementById("goToProfileBtn");

    if (!accountToggle || !accountMenu) return;

    // Toggle dropdown
    accountToggle.addEventListener("click", (e) => {
        e.stopPropagation();
        accountMenu.classList.toggle("active");
    });

    // Close dropdown when clicking outside
    document.addEventListener("click", (e) => {
        if (!accountToggle.contains(e.target) && !accountMenu.contains(e.target)) {
            accountMenu.classList.remove("active");
        }
    });

    // Go to Profile - Navigate to Settings and scroll to profile section
    if (goToProfileBtn) {
        goToProfileBtn.addEventListener("click", () => {
            // Close dropdown
            accountMenu.classList.remove("active");
            
            // Navigate to settings section
            const settingsNav = document.querySelector('[data-section="settings"]');
            if (settingsNav) {
                settingsNav.click();
                
                // Wait for section to load, then scroll to profile
                setTimeout(() => {
                    const profileSection = document.querySelector('.settings-card:first-child');
                    if (profileSection) {
                        profileSection.scrollIntoView({ behavior: 'smooth', block: 'start' });
                    }
                }, 100);
            }
        });
    }

    // Logout
    if (logoutBtn) {
        logoutBtn.addEventListener("click", () => {
            // Clear all authentication data
            localStorage.removeItem("access_token");
            localStorage.removeItem("refresh_token");
            localStorage.removeItem("token_expires");
            localStorage.removeItem("current_user");
            
            // Redirect to home.html in guest state
            window.location.href = "../home/home.html";
        });
    }
}

/* ═══════════════════════════════════════════════════════════════
   INITIALIZE NAVIGATION
   ═══════════════════════════════════════════════════════════════ */

function initializeNavigation() {
    const navItems = document.querySelectorAll(".admin-nav-item");
    const sections = document.querySelectorAll(".admin-section");

    navItems.forEach(item => {
        item.addEventListener("click", (e) => {
            e.preventDefault();
            
            const targetSection = item.getAttribute("data-section");
            
            // Update active nav item
            navItems.forEach(nav => nav.classList.remove("active"));
            item.classList.add("active");
            
            // Update active section
            sections.forEach(section => section.classList.remove("active"));
            const sectionToShow = document.getElementById(`${targetSection}-section`);
            if (sectionToShow) {
                sectionToShow.classList.add("active");
            }

            // Load data for specific sections
            if (targetSection === "bookings") {
                loadBookingsData();
            } else if (targetSection === "users") {
                loadUsersData();
            } else if (targetSection === "flights") {
                loadFlightsData();
            } else if (targetSection === "aircrafts") {
                loadAircraftsData();
            } else if (targetSection === "airports") {
                loadAirportsData();
            } else if (targetSection === "seats") {
                loadSeatsSection();
            } else if (targetSection === "extras") {
                loadExtrasSection();
            } else if (targetSection === "reports") {
                // Reports are loaded on demand via Generate button
                // But initialize the section
                if (!document.getElementById("reportsDateFrom").value) {
                    initializeReports();
                }
            } else if (targetSection === "settings") {
                loadSettings();
            }

            // Update URL hash without scrolling
            history.pushState(null, null, `#${targetSection}`);

            // Re-apply translations to newly displayed section
            if (typeof applyLanguage === "function") {
                applyLanguage();
            }
        });
    });

    // ═══ Bookings Search and Filter Event Listeners ═══
    const bookingsSearch = document.getElementById("bookingsSearch");
    const bookingsStatusFilter = document.getElementById("bookingsStatusFilter");
    
    if (bookingsSearch) {
        bookingsSearch.addEventListener("input", filterBookings);
    }
    
    if (bookingsStatusFilter) {
        bookingsStatusFilter.addEventListener("change", filterBookings);
    }

    // Handle initial hash
    const hash = window.location.hash.slice(1);
    if (hash) {
        const targetNav = document.querySelector(`[data-section="${hash}"]`);
        if (targetNav) {
            targetNav.click();
        }
    }
}

/* ═══════════════════════════════════════════════════════════════
   DASHBOARD CARD NAVIGATION
   ═══════════════════════════════════════════════════════════════ */

function initializeDashboardCardNavigation() {
    // Helper function to navigate to a section
    function navigateToSection(sectionName) {
        const navItem = document.querySelector(`[data-section="${sectionName}"]`);
        if (navItem) {
            navItem.click();
        }
    }

    // Get all stat cards
    const statCards = document.querySelectorAll('.admin-stat-card');
    
    statCards.forEach(card => {
        // Determine which card this is based on its content
        const valueElement = card.querySelector('.admin-stat-value');
        if (!valueElement) return;
        
        const cardId = valueElement.id;
        let targetSection = null;
        
        // Map card ID to target section
        switch(cardId) {
            case 'totalUsers':
                targetSection = 'users';
                break;
            case 'totalFlights':
                targetSection = 'flights';
                break;
            case 'totalAirports':
                targetSection = 'airports';
                break;
            case 'totalAircrafts':
                targetSection = 'aircrafts';
                break;
            case 'totalBookings':
                targetSection = 'bookings';
                break;
            case 'currentBalance':
                targetSection = 'reports';
                break;
        }
        
        if (targetSection) {
            // Make card clickable
            card.style.cursor = 'pointer';
            
            // Add click event
            card.addEventListener('click', (e) => {
                // Don't navigate if clicking on currency switcher buttons
                if (e.target.closest('.dashboard-balance-currency-switcher')) {
                    return;
                }
                
                navigateToSection(targetSection);
                
                // Special handling for Current Balance -> Reports (Revenue Report)
                if (targetSection === 'reports') {
                    // Wait for reports section to load, then ensure it shows revenue data
                    setTimeout(() => {
                        // Reports section should already show revenue by default
                        // Just ensure the data is loaded
                        if (!document.getElementById("reportsDateFrom").value) {
                            initializeReports();
                        }
                    }, 100);
                }
            });
        }
    });
}

/* ═══════════════════════════════════════════════════════════════
   RESPONSIVE MOBILE MENU
   ═══════════════════════════════════════════════════════════════ */

function initializeResponsiveMenu() {
    const hamburgerMenu = document.getElementById("hamburgerMenu");
    const sidebar = document.getElementById("adminSidebar");

    if (!hamburgerMenu || !sidebar) return;

    // Vahid məntiq: active class = sidebar AÇIQ, hamburger ✕
    //              active YOX    = sidebar BAĞLI, hamburger ☰
    
    function setInitialState() {
        const isDesktop = window.innerWidth > 768;
        
        // localStorage-dan əvvəlki vəziyyəti oxu
        const savedState = localStorage.getItem("admin_sidebar_state");
        
        if (savedState === "open") {
            // Əvvəlki vəziyyət açıq idi
            sidebar.classList.add("active");
            hamburgerMenu.classList.add("active");
        } else if (savedState === "closed") {
            // Əvvəlki vəziyyət bağlı idi
            sidebar.classList.remove("active");
            hamburgerMenu.classList.remove("active");
        } else {
            // İlk dəfə - default davranış
            if (isDesktop) {
                // Desktop: başlanğıcda açıq
                sidebar.classList.add("active");
                hamburgerMenu.classList.add("active");
                localStorage.setItem("admin_sidebar_state", "open");
            } else {
                // Responsive: başlanğıcda bağlı
                sidebar.classList.remove("active");
                hamburgerMenu.classList.remove("active");
                localStorage.setItem("admin_sidebar_state", "closed");
            }
        }
    }

    // İlk yüklənmədə state-i bərpa et
    setInitialState();

    // Hamburger klik - vəziyyəti toggle et və localStorage-a yaz
    hamburgerMenu.addEventListener("click", () => {
        hamburgerMenu.classList.toggle("active");
        sidebar.classList.toggle("active");
        
        // Yeni vəziyyəti localStorage-a yaz
        const isOpen = sidebar.classList.contains("active");
        localStorage.setItem("admin_sidebar_state", isOpen ? "open" : "closed");
    });

    // Viewport dəyişiklikləri üçün
    let previousViewport = window.innerWidth > 768 ? 'desktop' : 'mobile';
    
    window.addEventListener("resize", () => {
        const currentViewport = window.innerWidth > 768 ? 'desktop' : 'mobile';
        
        // Viewport dəyişdiyi zaman yalnız viewport dəyişərsə nəsə et
        if (previousViewport !== currentViewport) {
            previousViewport = currentViewport;
            // Mövcud state-i qoru, sadəcə viewport dəyişdi
        }
    });
}

function closeMobileMenu() {
    const hamburgerMenu = document.getElementById("hamburgerMenu");
    const sidebar = document.getElementById("adminSidebar");
    const overlay = document.getElementById("sidebarOverlay");

    if (hamburgerMenu) hamburgerMenu.classList.remove("active");
    if (sidebar) sidebar.classList.remove("active");
    if (overlay) overlay.classList.remove("active");
}

/* ═══════════════════════════════════════════════════════════════
   UPDATE DASHBOARD STATS ERROR MESSAGES
   ═══════════════════════════════════════════════════════════════ */

function updateDashboardStats() {
    // If stats show error, update error text to current language
    const totalUsers = document.getElementById("totalUsers");
    const totalFlights = document.getElementById("totalFlights");
    const totalAirports = document.getElementById("totalAirports");
    const totalAircrafts = document.getElementById("totalAircrafts");
    const totalBookings = document.getElementById("totalBookings");
    const currentBalance = document.getElementById("currentBalance");
    
    const errorText = (window.translations && window.translations.error) || "Error";
    
    if (totalUsers && totalUsers.textContent === "Error") {
        totalUsers.textContent = errorText;
    }
    if (totalFlights && totalFlights.textContent === "Error") {
        totalFlights.textContent = errorText;
    }
    if (totalAirports && totalAirports.textContent === "Error") {
        totalAirports.textContent = errorText;
    }
    if (totalAircrafts && totalAircrafts.textContent === "Error") {
        totalAircrafts.textContent = errorText;
    }
    if (totalBookings && totalBookings.textContent === "Error") {
        totalBookings.textContent = errorText;
    }
    if (currentBalance && currentBalance.textContent === "Error") {
        currentBalance.textContent = errorText;
    }
}

/* ═══════════════════════════════════════════════════════════════
   UPDATE SEARCH PLACEHOLDERS
   ═══════════════════════════════════════════════════════════════ */

function updateSearchPlaceholders() {
    const usersSearch = document.getElementById("usersSearch");
    const flightsSearch = document.getElementById("flightsSearch");
    const aircraftsSearch = document.getElementById("aircraftsSearch");
    const airportsSearch = document.getElementById("airportsSearchInput");
    
    if (usersSearch) {
        usersSearch.placeholder = window.translations?.users_search_placeholder || 
            "Search by name, code, email or phone...";
    }
    if (flightsSearch) {
        flightsSearch.placeholder = window.translations?.flights_search_placeholder || 
            "Search by flight, route or aircraft...";
    }
    if (aircraftsSearch) {
        aircraftsSearch.placeholder = window.translations?.aircrafts_search_placeholder || 
            "Search by aircraft model or manufacturer...";
    }
    if (airportsSearch) {
        airportsSearch.placeholder = window.translations?.airports_search_placeholder || 
            "Search by airport, IATA, country or city...";
    }
}

/* ═══════════════════════════════════════════════════════════════
   UPDATE AIRPORT STATUS TRANSLATIONS
   ═══════════════════════════════════════════════════════════════ */

function updateAirportStatusTranslations() {
    // Update all airport status badges with current language
    const statusElements = document.querySelectorAll(".airport-status");
    
    statusElements.forEach(statusElement => {
        const classList = Array.from(statusElement.classList);
        const statusClass = classList.find(cls => cls.startsWith("status-"));
        
        if (statusClass) {
            const status = statusClass.replace("status-", "");
            const statusKey = `airports_status_${status}`;
            if (window.translations && window.translations[statusKey]) {
                statusElement.textContent = window.translations[statusKey];
            }
        }
    });
}

/* ═══════════════════════════════════════════════════════════════
   DASHBOARD STATS
   ═══════════════════════════════════════════════════════════════ */

// Global variable to store dashboard stats
let dashboardStats = null;

async function loadDashboardStats() {
    try {
        // Fetch dashboard stats from backend using apiFetch
        const response = await apiFetch("/admin/dashboard/stats");
        
        if (!response || !response.ok) {
            console.error("Failed to load dashboard stats:", response?.status);
            const errorText = (window.translations && window.translations.error) || "Error";
            document.getElementById("totalUsers").textContent = errorText;
            document.getElementById("totalFlights").textContent = errorText;
            document.getElementById("totalAirports").textContent = errorText;
            document.getElementById("totalAircrafts").textContent = errorText;
            document.getElementById("totalBookings").textContent = errorText;
            document.getElementById("currentBalance").textContent = errorText;
            return;
        }

        dashboardStats = await response.json();
        
        // Update stats display
        document.getElementById("totalUsers").textContent = dashboardStats.totalUsers.toLocaleString();
        document.getElementById("totalFlights").textContent = dashboardStats.totalFlights.toLocaleString();
        document.getElementById("totalAirports").textContent = dashboardStats.totalAirports.toLocaleString();
        document.getElementById("totalAircrafts").textContent = dashboardStats.totalAircrafts.toLocaleString();
        document.getElementById("totalBookings").textContent = dashboardStats.totalBookings.toLocaleString();
        
        // Format balance with current currency using CurrencyService
        const currentCurrency = getFlightsAdminCurrency();
        const formatCurrency = (usdAmount) => {
            if (window.CurrencyService) {
                return CurrencyService.format(usdAmount, currentCurrency);
            }
            return new Intl.NumberFormat('en-US', {
                style: 'currency',
                currency: 'USD',
                minimumFractionDigits: 0,
                maximumFractionDigits: 0
            }).format(usdAmount);
        };
        
        document.getElementById("currentBalance").textContent = formatCurrency(dashboardStats.totalRevenue);
        
        // Initialize currency buttons after rendering
        setTimeout(() => {
            initializeDashboardBalanceCurrencySwitcher();
        }, 100);
        
    } catch (error) {
        console.error("Failed to load dashboard stats:", error);
        const errorText = (window.translations && window.translations.error) || "Error";
        document.getElementById("totalUsers").textContent = errorText;
        document.getElementById("totalFlights").textContent = errorText;
        document.getElementById("totalAirports").textContent = errorText;
        document.getElementById("totalAircrafts").textContent = errorText;
        document.getElementById("totalBookings").textContent = errorText;
        document.getElementById("currentBalance").textContent = errorText;
    }
}

/* ═══════════════════════════════════════════════════════════════
   BOOKINGS DATA & FILTERING
   ═══════════════════════════════════════════════════════════════ */

let bookingsData = null;
let filteredBookingsData = null;

async function loadBookingsData() {
    // Show loading state
    showBookingsState("loading");

    try {
        const response = await apiFetch("/admin/bookings");
        
        if (!response || !response.ok) {
            console.error("Failed to load bookings:", response?.status);
            showBookingsState("error");
            return;
        }

        bookingsData = await response.json();
        
        if (!bookingsData || bookingsData.length === 0) {
            showBookingsState("no-data");
            return;
        }

        // Initialize filtered data with all bookings
        filteredBookingsData = bookingsData;
        renderBookingsTable(filteredBookingsData);
        
    } catch (error) {
        console.error("Failed to load bookings:", error);
        showBookingsState("error");
    }
}

function showBookingsState(state) {
    const loading = document.getElementById("bookingsLoading");
    const error = document.getElementById("bookingsError");
    const noData = document.getElementById("bookingsNoData");
    const noResults = document.getElementById("bookingsNoResults");
    const table = document.getElementById("bookingsTableContainer");

    // Hide all
    if (loading) loading.style.display = "none";
    if (error) error.style.display = "none";
    if (noData) noData.style.display = "none";
    if (noResults) noResults.style.display = "none";
    if (table) table.style.display = "none";

    // Show requested state
    switch (state) {
        case "loading":
            if (loading) loading.style.display = "block";
            break;
        case "error":
            if (error) error.style.display = "block";
            break;
        case "no-data":
            if (noData) noData.style.display = "block";
            break;
        case "no-results":
            if (noResults) noResults.style.display = "block";
            break;
        case "table":
            if (table) table.style.display = "block";
            break;
    }
}

function filterBookings() {
    if (!bookingsData) return;

    const searchTerm = document.getElementById("bookingsSearch")?.value.toLowerCase() || "";
    const statusFilter = document.getElementById("bookingsStatusFilter")?.value || "all";

    // Filter by search term
    let filtered = bookingsData.filter(booking => {
        const matchesSearch = !searchTerm || 
            (booking.bookingReference && booking.bookingReference.toLowerCase().includes(searchTerm)) ||
            (booking.ownerFullName && booking.ownerFullName.toLowerCase().includes(searchTerm)) ||
            (booking.flightNumber && booking.flightNumber.toLowerCase().includes(searchTerm));
        
        return matchesSearch;
    });

    // Filter by status
    if (statusFilter !== "all") {
        filtered = filtered.filter(booking => {
            const status = (booking.status || "").toLowerCase();
            const checkInStatus = (booking.checkInStatus || "").toLowerCase();
            
            switch (statusFilter) {
                case "pending":
                    // Pending means not cancelled, not checked-in, not completed
                    // Exclude checked-in reservations from "Gözləyir" filter
                    return (status === "pending" || status === "confirmed") && checkInStatus !== "completed";
                case "checkedin":
                    return checkInStatus === "completed" || status === "checkedin";
                case "cancelled":
                    return status === "cancelled";
                default:
                    return true;
            }
        });
    }

    filteredBookingsData = filtered;

    if (filtered.length === 0) {
        showBookingsState(searchTerm || statusFilter !== "all" ? "no-results" : "no-data");
    } else {
        renderBookingsTable(filtered);
    }
}

function renderBookingsTable(bookings) {
    const tbody = document.getElementById("bookingsTableBody");
    if (!tbody) return;

    // Clear existing rows
    tbody.innerHTML = "";

    // Render each booking
    bookings.forEach((booking, index) => {
        const row = document.createElement("tr");
        
        // Row number
        const numberCell = document.createElement("td");
        numberCell.textContent = index + 1;
        row.appendChild(numberCell);

        // Booking Reference
        const bookingCell = document.createElement("td");
        const bookingSpan = document.createElement("span");
        bookingSpan.className = "booking-reference";
        bookingSpan.textContent = booking.bookingReference;
        bookingCell.appendChild(bookingSpan);
        row.appendChild(bookingCell);

        // Owner
        const ownerCell = document.createElement("td");
        const ownerSpan = document.createElement("span");
        ownerSpan.className = "booking-owner";
        ownerSpan.textContent = booking.ownerFullName || "-";
        ownerCell.appendChild(ownerSpan);
        row.appendChild(ownerCell);

        // Passengers
        const passengersCell = document.createElement("td");
        const passengersSpan = document.createElement("span");
        passengersSpan.className = "booking-passengers";
        passengersSpan.textContent = booking.passengerCount;
        passengersCell.appendChild(passengersSpan);
        row.appendChild(passengersCell);

        // Flight
        const flightCell = document.createElement("td");
        const flightSpan = document.createElement("span");
        flightSpan.className = "booking-flight";
        flightSpan.textContent = booking.flightNumber;
        flightCell.appendChild(flightSpan);
        row.appendChild(flightCell);

        // Reservation Status — Check CheckInStatus first, then ReservationStatus/Status
        const statusCell = document.createElement("td");
        const statusSpan = document.createElement("span");
        statusSpan.className = "booking-status";
        
        // Priority: CheckInStatus = "Completed" → "Qeydiyyatdan keçmiş"
        //           ReservationStatus/Status = "Cancelled" → "Ləğv edilib"
        //           Otherwise → "Gözləyir"
        const checkInStatus = (booking.checkInStatus || "").toLowerCase();
        const backendStatus = (booking.reservationStatus || booking.status || "").toLowerCase();
        let displayStatusKey;
        
        // Map backend status to display status with CheckInStatus priority
        if (checkInStatus === "completed") {
            // Check-in completed → "Qeydiyyatdan keçmiş"
            displayStatusKey = "bookings_status_checkedin";
        } else if (backendStatus === "cancelled") {
            // Cancelled → "Ləğv edilib"
            displayStatusKey = "bookings_status_cancelled";
        } else if (backendStatus === "completed") {
            // Completed → "Tamamlandı"
            displayStatusKey = "bookings_status_completed";
        } else {
            // Pending, Confirmed, or any other status → "Gözləyir"
            displayStatusKey = "bookings_status_pending";
        }
        
        const statusText = (window.translations && window.translations[displayStatusKey]) || booking.reservationStatus || booking.status;
        statusSpan.textContent = statusText;
        
        // Store the display status key as data attribute for language switching
        statusSpan.setAttribute('data-status-key', displayStatusKey);
        
        // Add status-specific class (for styling only, not for determining status)
        const statusClass = checkInStatus === "completed" ? "checkedin" : backendStatus;
        statusSpan.classList.add(`status-${statusClass}`);
        
        statusCell.appendChild(statusSpan);
        row.appendChild(statusCell);

        // Flight Status — independent lifecycle column.
        const flightStatusCell = document.createElement("td");
        const flightStatusSpan = document.createElement("span");
        flightStatusSpan.className = "flight-status";
        
        const flightStatus = (booking.flightStatus || "").toLowerCase();
        const flightStatusKey = `flights_status_${flightStatus}`;
        const flightStatusText = (window.translations && window.translations[flightStatusKey]) || booking.flightStatus || "-";
        flightStatusSpan.textContent = flightStatusText;
        
        // Add status-specific class (same as Flights page)
        if (flightStatus) {
            flightStatusSpan.classList.add(`status-${flightStatus}`);
        }
        
        flightStatusSpan.setAttribute("data-status-key", flightStatusKey);
        flightStatusCell.appendChild(flightStatusSpan);
        row.appendChild(flightStatusCell);



        // Details button
        const detailsCell = document.createElement("td");
        const detailsBtn = document.createElement("button");
        detailsBtn.className = "booking-details-btn";
        detailsBtn.setAttribute("data-lang", "bookings_table_details");
        const detailsText = (window.translations && window.translations.bookings_table_details) || "Details";
        detailsBtn.textContent = detailsText;
        detailsBtn.addEventListener("click", () => showBookingDetailsModal(booking));
        detailsCell.appendChild(detailsBtn);
        row.appendChild(detailsCell);

        // Cancel button
        const cancelCell = document.createElement("td");
        const cancelBtn = document.createElement("button");
        
        // Check if booking is already cancelled
        const isCancelled = (booking.reservationStatus || booking.status || "").toLowerCase() === "cancelled";
        const canAdminCancel = !isCancelled && flightStatus === "scheduled";
        
        console.log(`[ADMIN RESERVATIONS][CANCEL] 1. Button rendered - Booking: ${booking.bookingReference}, Status: ${booking.status}, isCancelled: ${isCancelled}`);
        
        if (!canAdminCancel) {
            // Disabled state for cancelled bookings - NO TOOLTIP per requirement
            cancelBtn.className = "booking-cancel-btn booking-cancel-disabled";
            cancelBtn.setAttribute("data-lang", "bookings_table_cancel");
            const cancelText = (window.translations && window.translations.bookings_table_cancel) || "Cancel";
            cancelBtn.textContent = cancelText;
            cancelBtn.disabled = true;
            console.log(`[ADMIN RESERVATIONS][CANCEL] 1. Button state: DISABLED (already cancelled)`);
        } else {
            // Enabled state for active bookings
            cancelBtn.className = "booking-cancel-btn";
            cancelBtn.setAttribute("data-lang", "bookings_table_cancel");
            const cancelText = (window.translations && window.translations.bookings_table_cancel) || "Cancel";
            cancelBtn.textContent = cancelText;
            cancelBtn.addEventListener("click", () => {
                console.log(`[ADMIN RESERVATIONS][CANCEL] 2. Click event fired for booking: ${booking.bookingReference}`);
                confirmCancelBooking(booking);
            });
            console.log(`[ADMIN RESERVATIONS][CANCEL] 1. Button state: ENABLED, event listener attached`);
        }
        
        cancelCell.appendChild(cancelBtn);
        row.appendChild(cancelCell);

        // Delete is available for cancelled reservations and for reservations on
        // completed flights. This is independent of the cancellation rule.
        const deleteCell = document.createElement("td");
        const deleteBtn = document.createElement("button");
        
        console.log(`[ADMIN RESERVATIONS][DELETE] 1. Button rendered - Booking: ${booking.bookingReference}, Status: ${booking.status}, isCancelled: ${isCancelled}`);
        
        const canAdminDelete = isCancelled || flightStatus === "completed";
        if (canAdminDelete) {
            // Enabled state for cancelled bookings
            deleteBtn.className = "booking-delete-btn";
            deleteBtn.setAttribute("data-lang", "bookings_table_delete");
            const deleteText = (window.translations && window.translations.bookings_table_delete) || "Delete";
            deleteBtn.textContent = deleteText;
            deleteBtn.addEventListener("click", () => {
                console.log(`[ADMIN RESERVATIONS][DELETE] 2. Click event fired for booking: ${booking.bookingReference}`);
                confirmDeleteBooking(booking);
            });
            console.log(`[ADMIN RESERVATIONS][DELETE] 1. Button state: ENABLED, event listener attached`);
        } else {
            // Disabled state for active bookings - NO TOOLTIP per requirement
            deleteBtn.className = "booking-delete-btn booking-delete-disabled";
            deleteBtn.setAttribute("data-lang", "bookings_table_delete");
            const deleteText = (window.translations && window.translations.bookings_table_delete) || "Delete";
            deleteBtn.textContent = deleteText;
            deleteBtn.disabled = true;
            console.log(`[ADMIN RESERVATIONS][DELETE] 1. Button state: DISABLED (not cancelled)`);
        }
        
        deleteCell.appendChild(deleteBtn);
        row.appendChild(deleteCell);

        tbody.appendChild(row);
    });

    // Show table
    showBookingsState("table");

    // Apply translations to all data-lang elements in the table
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
}

/* ═══════════════════════════════════════════════════════════════
   UPDATE BOOKING STATUS TRANSLATIONS
   ═══════════════════════════════════════════════════════════════ */

function updateBookingStatusTranslations() {
    // Update all status badges with current language
    const statusElements = document.querySelectorAll(".booking-status");
    
    statusElements.forEach(statusElement => {
        // Get the stored status key from data attribute
        const statusKey = statusElement.getAttribute('data-status-key');
        
        if (statusKey && window.translations && window.translations[statusKey]) {
            // Update text with current language translation
            statusElement.textContent = window.translations[statusKey];
        }
    });
}

/* ═══════════════════════════════════════════════════════════════
   BOOKING DETAILS MODAL
   ═══════════════════════════════════════════════════════════════ */

async function showBookingDetailsModal(booking) {
    const modal = document.getElementById("bookingDetailsModal");
    if (!modal) return;

    // Show loading state (reuse existing data temporarily)
    modal.style.display = "flex";

    try {
        // Fetch detailed booking data from backend
        const response = await apiFetch(`/admin/bookings/${booking.bookingReference}`);
        
        if (!response || !response.ok) {
            console.error("Failed to load booking details:", response?.status);
            const errorMessage = window.translations?.bookings_details_error || "Failed to load booking details.";
            showToast(errorMessage, 'error', 4000);
            modal.style.display = "none";
            return;
        }

        const details = await response.json();

        // Helper function to hide empty fields
        function setFieldValue(fieldId, containerId, value, formatter = null) {
            const container = document.getElementById(containerId);
            const element = document.getElementById(fieldId);
            
            if (!element || !container) return;
            
            if (value === null || value === undefined || value === "" || value === 0) {
                container.style.display = "none";
            } else {
                container.style.display = "flex";
                element.textContent = formatter ? formatter(value) : value;
            }
        }

        // Helper to format currency
        function formatCurrency(amount, currency = "USD") {
            return new Intl.NumberFormat('en-US', {
                style: 'currency',
                currency: currency,
                minimumFractionDigits: 2
            }).format(amount);
        }

        // Payment Information
        setFieldValue("modalPaymentStatus", "modalFieldPaymentStatus", details.paymentStatus, 
            (val) => {
                // Localize payment status
                const statusKey = `bookings_payment_status_${val.toLowerCase()}`;
                return (window.translations && window.translations[statusKey]) || val;
            });
        setFieldValue("modalTotalPrice", "modalFieldTotalPrice", details.totalPrice, 
            (val) => formatCurrency(val, details.currency || "USD"));
        setFieldValue("modalCurrency", "modalFieldCurrency", details.currency);
        
        // Display total amounts in USD, AZN, EUR (from booking snapshot)
        const currencyAmountsField = document.getElementById("modalFieldCurrencyAmounts");
        const amountUSD = document.getElementById("modalAmountUSD");
        const amountAZN = document.getElementById("modalAmountAZN");
        const amountEUR = document.getElementById("modalAmountEUR");
        
        console.log('[ADMIN BOOKING DETAILS] Exchange rates:', {
            exchangeRateAZN: details.exchangeRateAZN,
            exchangeRateEUR: details.exchangeRateEUR,
            grandTotal: details.grandTotal
        });
        
        if (details.grandTotal && currencyAmountsField && amountUSD && amountAZN && amountEUR) {
            const grandTotal = parseFloat(details.grandTotal) || 0;
            const exchangeRateAZN = details.exchangeRateAZN || null;
            const exchangeRateEUR = details.exchangeRateEUR || null;
            
            // USD amount (base currency)
            amountUSD.textContent = `$${grandTotal.toFixed(2)}`;
            
            // AZN amount (from snapshot)
            if (exchangeRateAZN !== null && exchangeRateAZN > 0) {
                const totalAZN = grandTotal * exchangeRateAZN;
                amountAZN.textContent = `₼${totalAZN.toFixed(2)}`;
                amountAZN.style.display = '';
            } else {
                amountAZN.style.display = 'none';
            }
            
            // EUR amount (from snapshot)
            if (exchangeRateEUR !== null && exchangeRateEUR > 0) {
                const totalEUR = grandTotal * exchangeRateEUR;
                amountEUR.textContent = `€${totalEUR.toFixed(2)}`;
                amountEUR.style.display = '';
            } else {
                amountEUR.style.display = 'none';
            }
            
            currencyAmountsField.style.display = 'flex';
        } else if (currencyAmountsField) {
            currencyAmountsField.style.display = 'none';
        }
        
        setFieldValue("modalBaseFare", "modalFieldBaseFare", details.baseFare, 
            (val) => formatCurrency(val, details.currency || "USD"));
        setFieldValue("modalSeatCost", "modalFieldSeatCost", details.seatCost, 
            (val) => formatCurrency(val, details.currency || "USD"));
        setFieldValue("modalExtrasCost", "modalFieldExtrasCost", details.extrasCost, 
            (val) => formatCurrency(val, details.currency || "USD"));
        setFieldValue("modalRefundAmount", "modalFieldRefundAmount", details.refundAmount, 
            (val) => formatCurrency(val, details.currency || "USD"));

        // Timeline
        setFieldValue("modalCreatedAt", "modalFieldCreatedAt", details.createdAt, formatDateTime);
        setFieldValue("modalUpdatedAt", "modalFieldUpdatedAt", details.updatedAt, formatDateTime);
        setFieldValue("modalCheckInTime", "modalFieldCheckInTime", details.checkInTime, formatDateTime);
        setFieldValue("modalCancellationTime", "modalFieldCancellationTime", details.cancellationTime, formatDateTime);

        // System Information
        setFieldValue("modalBookingId", "modalFieldBookingId", details.id);
        setFieldValue("modalUserId", "modalFieldUserId", details.userId);
        setFieldValue("modalFlightId", "modalFieldFlightId", details.flightId);
        setFieldValue("modalNotes", "modalFieldNotes", details.notes);

        // Render passenger information using the dedicated function
        await renderReservationPassengers(details);

        // Apply translations to modal
        if (typeof applyLanguage === "function") {
            applyLanguage();
        }

    } catch (error) {
        console.error("Failed to load booking details:", error);
        const errorMessage = window.translations?.bookings_details_error || "Failed to load booking details.";
        showToast(errorMessage, 'error', 4000);
        modal.style.display = "none";
    }
}

async function renderReservationPassengers(details) {
    const passengersSection = document.getElementById("modalSectionPassengers");
    const passengersContainer = document.getElementById("modalPassengersContainer");
    const passengers = Array.isArray(details.passengers) ? details.passengers : [];

    if (!passengersSection || !passengersContainer) return;

    passengersContainer.replaceChildren();
    passengersSection.style.display = passengers.length ? "block" : "none";
    if (!passengers.length) return;

    const t = window.translations || {};
    const tr = key => t[key] || key;
    const language = localStorage.getItem("lang") || "az";
    let countries = {};

    try {
        const response = await fetch(`../../data/config/countries_${language}.json`);
        countries = response.ok ? await response.json() : {};
    } catch (error) {
        console.warn("Could not load localized country names for booking details:", error);
    }

    const categoryLabelKey = {
        baggage: "bookings_modal_passenger_baggage",
        meal: "bookings_modal_passenger_meal",
        assistance: "bookings_modal_passenger_assistance"
    };
    const localizedValueKey = {
        male: "bookings_modal_value_male",
        female: "bookings_modal_value_female",
        passport: "bookings_modal_value_passport",
        idcard: "bookings_modal_value_id_card",
        id_card: "bookings_modal_value_id_card",
        new: "bookings_modal_value_id_card_new",
        old: "bookings_modal_value_id_card_old",
        standard: "bookings_modal_value_standard",
        window: "bookings_modal_value_window",
        aisle: "bookings_modal_value_aisle",
        middle: "bookings_modal_value_middle",
        extralegroom: "bookings_modal_value_extra_legroom",
        extra_legroom: "bookings_modal_value_extra_legroom"
    };
    const localizedExtraKey = {
        "no extra baggage": "bookings_modal_extra_no_baggage",
        "20 kg checked bag": "bookings_modal_extra_20kg_bag",
        "32 kg checked bag": "bookings_modal_extra_32kg_bag",
        "standard meal": "bookings_modal_extra_standard_meal",
        "vegetarian meal": "bookings_modal_extra_vegetarian_meal",
        "premium meal": "bookings_modal_extra_premium_meal",
        "no assistance": "bookings_modal_extra_no_assistance",
        "wheelchair assistance": "bookings_modal_extra_wheelchair",
        "medical assistance": "bookings_modal_extra_medical"
    };
    const firstValue = (source, ...keys) => {
        for (const key of keys) {
            const value = source?.[key];
            if (value !== null && value !== undefined && String(value).trim() !== "") return value;
        }
        return null;
    };
    const localizeValue = value => {
        if (value === null || value === undefined) return null;
        const key = localizedValueKey[String(value).trim().toLowerCase()];
        return key ? tr(key) : value;
    };
    const localizeExtra = value => {
        const key = localizedExtraKey[String(value).trim().toLowerCase()];
        return key ? tr(key) : value;
    };
    const localizeNationality = value => {
        if (value === null || value === undefined) return null;
        return countries[String(value).trim().toUpperCase()] || value;
    };
    const addRow = (parent, labelKey, value, alwaysShow = false) => {
        // If alwaysShow is true, display the row even if value is empty (show "-")
        // If alwaysShow is false, only display if value exists (backward compatible)
        if (!alwaysShow && (value === null || value === undefined || String(value).trim() === "")) return;
        
        const row = document.createElement("div");
        row.className = "passenger-extra";
        const label = document.createElement("span");
        label.className = "extra-label";
        label.textContent = `${tr(labelKey)}:`;
        const content = document.createElement("span");
        content.className = "extra-value";
        content.textContent = (value === null || value === undefined || String(value).trim() === "") ? "—" : value;
        row.append(label, content);
        parent.appendChild(row);
    };

    passengers
        .slice()
        .sort((a, b) => Number(a.passengerIndex) - Number(b.passengerIndex))
        .forEach((passenger, position) => {
            const passengerIndex = Number.isInteger(passenger.passengerIndex)
                ? passenger.passengerIndex
                : position;
            const firstName = firstValue(passenger, "firstName", "givenName");
            const lastName = firstValue(passenger, "lastName", "familyName", "surname");
            const fullName = firstName || lastName
                ? [firstName, lastName].filter(Boolean).join(" ")
                : firstValue(passenger, "fullName", "passengerName");
            
            // Determine owner using the ownerPassengerIndex from API response
            const hasOwnerIndex = details.ownerPassengerIndex !== null && details.ownerPassengerIndex !== undefined;
            const isOwner = passenger.isOwner === true
                || passenger.isReservationOwner === true
                || (hasOwnerIndex && Number.isInteger(Number(details.ownerPassengerIndex))
                    && Number(details.ownerPassengerIndex) === passengerIndex);

            const card = document.createElement("div");
            card.className = "passenger-card";
            const header = document.createElement("div");
            header.className = "passenger-header";
            const heading = document.createElement("strong");
            const ownerSuffix = isOwner ? ` (${tr("bookings_modal_passenger_owner")})` : "";
            heading.textContent = tr("bookings_modal_passenger_number")
                .replace("{number}", passengerIndex + 1) + (fullName ? ` – ${fullName}` : "") + ownerSuffix;
            header.appendChild(heading);

            const information = document.createElement("div");
            information.className = "passenger-details";
            
            // === PERSONAL INFORMATION (always show) ===
            if (firstName || lastName) {
                addRow(information, "bookings_modal_passenger_first_name", firstName, true);
                addRow(information, "bookings_modal_passenger_last_name", lastName, true);
            } else {
                addRow(information, "bookings_modal_passenger_full_name", fullName, true);
            }
            addRow(information, "bookings_modal_passenger_date_of_birth", firstValue(passenger, "dateOfBirth", "dob"), true);
            addRow(information, "bookings_modal_passenger_gender", localizeValue(firstValue(passenger, "gender")), true);
            addRow(information, "bookings_modal_passenger_nationality", localizeNationality(firstValue(passenger, "nationality", "nationalityCode")), true);
            
            // === DOCUMENT INFORMATION (always show) ===
            addRow(information, "bookings_modal_passenger_document_type", localizeValue(firstValue(passenger, "documentType")), true);
            addRow(information, "bookings_modal_passenger_document_subtype", localizeValue(firstValue(passenger, "documentSubtype", "idCardSubtype")), true);
            addRow(information, "bookings_modal_passenger_fin_code", firstValue(passenger, "finCode", "fin"), true);
            addRow(information, "bookings_modal_passenger_serial_number", firstValue(passenger, "serialNumber", "serial"), true);
            addRow(information, "bookings_modal_passenger_document_number", firstValue(passenger, "documentNumber"), true);
            addRow(information, "bookings_modal_passenger_document_expiry_date", firstValue(passenger, "documentExpiryDate", "expiryDate"), true);
            
            // === CONTACT INFORMATION (always show) ===
            addRow(information, "bookings_modal_passenger_country_code", firstValue(passenger, "countryCallingCode", "phoneCountryCode"), true);
            addRow(information, "bookings_modal_passenger_phone_prefix", firstValue(passenger, "phonePrefix"), true);
            addRow(information, "bookings_modal_passenger_phone_number", firstValue(passenger, "phoneNumber", "phone"), true);
            
            // === SEAT/EXTRAS INFORMATION (only show if exists) ===
            addRow(information, "bookings_modal_passenger_seat", firstValue(passenger, "seatNumber", "seatCode"));
            addRow(information, "bookings_modal_passenger_seat_type", localizeValue(firstValue(passenger, "seatType", "seatCategory")));

            (Array.isArray(passenger.extras) ? passenger.extras : []).forEach(extra => {
                const category = String(extra.category || "").toLowerCase();
                const title = firstValue(extra, "title", "name");
                const quantity = Number(extra.quantity);
                const quantitySuffix = category === "baggage" && Number.isFinite(quantity) && quantity > 0
                    ? ` × ${quantity}`
                    : "";
                addRow(
                    information,
                    categoryLabelKey[category] || "bookings_modal_passenger_other_extra",
                    title ? `${localizeExtra(title)}${quantitySuffix}` : null
                );
            });

            card.append(header, information);
            passengersContainer.appendChild(card);
        });
}

// Close booking details modal handlers
document.addEventListener("DOMContentLoaded", () => {
    const modal = document.getElementById("bookingDetailsModal");
    const closeBtn = document.getElementById("closeBookingModal");
    const closeModalBtn = document.getElementById("closeBookingModalBtn");

    if (closeBtn) {
        closeBtn.addEventListener("click", () => {
            modal.style.display = "none";
        });
    }

    if (closeModalBtn) {
        closeModalBtn.addEventListener("click", () => {
            modal.style.display = "none";
        });
    }

    // Close modal when clicking outside
    if (modal) {
        modal.addEventListener("click", (e) => {
            if (e.target === modal) {
                modal.style.display = "none";
            }
        });
    }
});

/* ═══════════════════════════════════════════════════════════════
   TOAST NOTIFICATIONS
   ═══════════════════════════════════════════════════════════════ */

/**
 * Shows a toast notification at the top of the page
 * @param {string} message - The message to display
 * @param {string} type - Toast type: 'success', 'error', 'warning', 'info' (default: 'info')
 * @param {number} duration - How long to show the toast in milliseconds (default: 3000)
 */
function showToast(message, type = 'info', duration = 3000) {
    console.log("[Toast] Attempting to show:", type, message);
    
    // Get or create toast container, ensure it's in document.body
    let container = document.getElementById('toastContainer');
    if (!container) {
        console.log("[Toast] Container not found, creating new one");
        container = document.createElement('div');
        container.id = 'toastContainer';
        container.className = 'toast-container';
        document.body.appendChild(container);
    }
    
    // Ensure container is in document.body (not nested in another element)
    if (container.parentElement !== document.body) {
        console.log("[Toast] Moving container to document.body");
        document.body.appendChild(container);
    }

    console.log("[Toast] Container ready, creating toast element");

    // Create toast element
    const toast = document.createElement('div');
    toast.className = `toast toast-${type}`;
    
    // Icon based on type
    const icons = {
        success: '✓',
        error: '✕',
        warning: '⚠',
        info: 'ℹ'
    };
    
    // Escape HTML in message
    const escapeHtml = (text) => {
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    };
    
    toast.innerHTML = `
        <div class="toast-icon">${icons[type] || icons.info}</div>
        <div class="toast-message">${escapeHtml(message)}</div>
    `;
    
    // Add to container
    container.appendChild(toast);
    console.log("[Toast] Toast added to container, visible for", duration, "ms");
    
    // Force reflow to trigger animation
    toast.offsetHeight;
    
    // Auto-remove after duration
    setTimeout(() => {
        toast.classList.add('toast-closing');
        setTimeout(() => {
            if (toast.parentNode) {
                toast.parentNode.removeChild(toast);
            }
        }, 300); // Match animation duration
    }, duration);
}

/* ═══════════════════════════════════════════════════════════════
   DELETE BOOKING
   ═══════════════════════════════════════════════════════════════ */

/* ═══════════════════════════════════════════════════════════════
   CANCEL BOOKING (Previously "DELETE BOOKING")
   ═══════════════════════════════════════════════════════════════ */

let pendingBookingCancellation = null;

function confirmCancelBooking(booking) {
    console.log(`[ADMIN RESERVATIONS][CANCEL] 3. confirmCancelBooking called - Booking: ${booking.bookingReference}, Status: ${booking.status}`);
    
    // Check if already cancelled
    if (booking.status && booking.status.toLowerCase() === "cancelled") {
        console.log(`[ADMIN RESERVATIONS][CANCEL] 3. Booking already cancelled - showing toast`);
        const message = window.translations?.bookings_cancel_already_cancelled || 
            "This reservation has already been cancelled.";
        showToast(message, 'info', 3000);
        return;
    }

    if ((booking.flightStatus || "").toLowerCase() !== "scheduled") {
        showToast(
            window.translations?.bookings_cancel_not_allowed ||
                "Only scheduled-flight reservations can be cancelled.",
            'warning',
            3000);
        return;
    }
    
    console.log(`[ADMIN RESERVATIONS][CANCEL] 4. Opening cancel modal...`);
    
    // Store booking info for later use
    pendingBookingCancellation = {
        bookingReference: booking.bookingReference
    };
    
    // Set modal message
    const modal = document.getElementById('bookingDeleteConfirmModal');
    const messageElement = document.getElementById('bookingDeleteConfirmMessage');
    
    console.log(`[ADMIN RESERVATIONS][CANCEL] 5. Modal element found: ${modal ? 'YES' : 'NO'}`);
    console.log(`[ADMIN RESERVATIONS][CANCEL] 5. Message element found: ${messageElement ? 'YES' : 'NO'}`);
    
    if (!modal) {
        console.error(`[ADMIN RESERVATIONS][CANCEL] 5. ERROR: Modal element 'bookingDeleteConfirmModal' not found!`);
        return;
    }
    
    if (!messageElement) {
        console.error(`[ADMIN RESERVATIONS][CANCEL] 5. ERROR: Message element 'bookingDeleteConfirmMessage' not found!`);
        return;
    }
    
    // CRITICAL: Ensure modal is at body level before showing
    if (modal.parentElement !== document.body) {
        console.warn(`[ADMIN RESERVATIONS][CANCEL] 5. Modal not at body level! Current parent: ${modal.parentElement?.tagName}#${modal.parentElement?.id}`);
        console.log(`[ADMIN RESERVATIONS][CANCEL] 5. Moving modal to body level...`);
        document.body.appendChild(modal);
        console.log(`[ADMIN RESERVATIONS][CANCEL] 5. Modal moved. New parent: ${modal.parentElement?.tagName}`);
    }
    
    const confirmMessage = window.translations?.bookings_cancel_modal_description || 
        `Uçuşa qalan vaxta əsasən standart ləğvetmə və geri qaytarma qaydaları tətbiq ediləcək.`;
    
    messageElement.textContent = confirmMessage;
    
    console.log(`[ADMIN RESERVATIONS][CANCEL] 6. Setting modal display to 'flex'`);
    
    // Show modal with explicit inline styles (same as flight modal)
    modal.style.display = 'flex';
    modal.style.position = 'fixed';
    modal.style.top = '0';
    modal.style.left = '0';
    modal.style.right = '0';
    modal.style.bottom = '0';
    modal.style.width = '100vw';
    modal.style.height = '100vh';
    modal.style.zIndex = '100000';
    modal.style.alignItems = 'center';
    modal.style.justifyContent = 'center';
    modal.style.visibility = 'visible';
    modal.style.opacity = '1';
    
    console.log(`[ADMIN RESERVATIONS][CANCEL] 6. Modal display now: ${modal.style.display}`);
    
    // DEBUG: Inspect computed styles
    setTimeout(() => {
        const computed = getComputedStyle(modal);
        console.log(`[ADMIN RESERVATIONS][CANCEL] 6. COMPUTED STYLES:`, {
            display: computed.display,
            visibility: computed.visibility,
            opacity: computed.opacity,
            zIndex: computed.zIndex,
            position: computed.position,
            top: computed.top,
            left: computed.left,
            right: computed.right,
            bottom: computed.bottom,
            width: computed.width,
            height: computed.height,
            pointerEvents: computed.pointerEvents,
            transform: computed.transform,
            overflow: computed.overflow
        });
        
        const rect = modal.getBoundingClientRect();
        console.log(`[ADMIN RESERVATIONS][CANCEL] 6. BOUNDING RECT:`, {
            x: rect.x,
            y: rect.y,
            width: rect.width,
            height: rect.height,
            top: rect.top,
            left: rect.left,
            right: rect.right,
            bottom: rect.bottom
        });
        
        // Check parent elements
        let parent = modal.parentElement;
        let level = 0;
        console.log(`[ADMIN RESERVATIONS][CANCEL] 6. PARENT CHAIN:`);
        while (parent && level < 5) {
            const parentComputed = getComputedStyle(parent);
            console.log(`[ADMIN RESERVATIONS][CANCEL] 6. Parent ${level} (${parent.tagName}${parent.id ? '#' + parent.id : ''}${parent.className ? '.' + parent.className.split(' ')[0] : ''}):`, {
                display: parentComputed.display,
                visibility: parentComputed.visibility,
                opacity: parentComputed.opacity,
                zIndex: parentComputed.zIndex,
                position: parentComputed.position,
                overflow: parentComputed.overflow
            });
            parent = parent.parentElement;
            level++;
        }
        
        // Check overlay and content
        const overlay = modal.querySelector('.confirmation-modal-overlay');
        const content = modal.querySelector('.confirmation-modal-content');
        if (overlay) {
            const overlayComputed = getComputedStyle(overlay);
            console.log(`[ADMIN RESERVATIONS][CANCEL] 6. OVERLAY STYLES:`, {
                display: overlayComputed.display,
                visibility: overlayComputed.visibility,
                opacity: overlayComputed.opacity,
                zIndex: overlayComputed.zIndex
            });
        }
        if (content) {
            const contentComputed = getComputedStyle(content);
            console.log(`[ADMIN RESERVATIONS][CANCEL] 6. CONTENT STYLES:`, {
                display: contentComputed.display,
                visibility: contentComputed.visibility,
                opacity: contentComputed.opacity,
                zIndex: contentComputed.zIndex
            });
        }
    }, 100);
    
    // Apply translations to modal
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
    
    console.log(`[ADMIN RESERVATIONS][CANCEL] 6. Modal opened successfully`);
}

/* ═══════════════════════════════════════════════════════════════
   PHYSICAL DELETE BOOKING (Permanent Deletion)
   ═══════════════════════════════════════════════════════════════ */

let pendingBookingPhysicalDeletion = null;

function confirmDeleteBooking(booking) {
    console.log(`[ADMIN RESERVATIONS][DELETE] 3. confirmDeleteBooking called - Booking: ${booking.bookingReference}, Status: ${booking.status}`);
    
    const flightStatus = (booking.flightStatus || "").toLowerCase();
    const isCompletedFlight = flightStatus === "completed";
    const isCancelledBooking = (booking.status || "").toLowerCase() === "cancelled";

    if (!isCancelledBooking && !isCompletedFlight) {
        showToast(
            window.translations?.bookings_delete_not_allowed ||
                "Only cancelled reservations or reservations for completed flights can be deleted.",
            'warning',
            3000);
        return;
    }
    
    console.log(`[ADMIN RESERVATIONS][DELETE] 4. Opening delete modal...`);
    
    // Store booking info for later use
    pendingBookingPhysicalDeletion = {
        bookingReference: booking.bookingReference
    };
    
    // Set modal message
    const modal = document.getElementById('bookingPhysicalDeleteConfirmModal');
    const messageElement = document.getElementById('bookingPhysicalDeleteConfirmMessage');
    const titleElement = modal?.querySelector('.confirmation-modal-title');
    
    console.log(`[ADMIN RESERVATIONS][DELETE] 5. Modal element found: ${modal ? 'YES' : 'NO'}`);
    console.log(`[ADMIN RESERVATIONS][DELETE] 5. Message element found: ${messageElement ? 'YES' : 'NO'}`);
    
    if (!modal) {
        console.error(`[ADMIN RESERVATIONS][DELETE] 5. ERROR: Modal element 'bookingPhysicalDeleteConfirmModal' not found!`);
        return;
    }
    
    if (!messageElement) {
        console.error(`[ADMIN RESERVATIONS][DELETE] 5. ERROR: Message element 'bookingPhysicalDeleteConfirmMessage' not found!`);
        return;
    }
    
    // CRITICAL: Ensure modal is at body level before showing
    if (modal.parentElement !== document.body) {
        console.warn(`[ADMIN RESERVATIONS][DELETE] 5. Modal not at body level! Current parent: ${modal.parentElement?.tagName}#${modal.parentElement?.id}`);
        console.log(`[ADMIN RESERVATIONS][DELETE] 5. Moving modal to body level...`);
        document.body.appendChild(modal);
        console.log(`[ADMIN RESERVATIONS][DELETE] 5. Modal moved. New parent: ${modal.parentElement?.tagName}`);
    }
    
    const confirmMessage = window.translations?.bookings_delete_confirm ||
        "Are you sure you want to delete this reservation? This action cannot be undone.";
    
    messageElement.textContent = confirmMessage;
    if (titleElement) titleElement.textContent = confirmMessage;
    
    console.log(`[ADMIN RESERVATIONS][DELETE] 6. Setting modal display to 'flex'`);
    
    // Show modal with explicit inline styles (same as flight modal)
    modal.style.display = 'flex';
    modal.style.position = 'fixed';
    modal.style.top = '0';
    modal.style.left = '0';
    modal.style.right = '0';
    modal.style.bottom = '0';
    modal.style.width = '100vw';
    modal.style.height = '100vh';
    modal.style.zIndex = '100000';
    modal.style.alignItems = 'center';
    modal.style.justifyContent = 'center';
    modal.style.visibility = 'visible';
    modal.style.opacity = '1';
    
    console.log(`[ADMIN RESERVATIONS][DELETE] 6. Modal display now: ${modal.style.display}`);
    
    // DEBUG: Inspect computed styles
    setTimeout(() => {
        const computed = getComputedStyle(modal);
        console.log(`[ADMIN RESERVATIONS][DELETE] 6. COMPUTED STYLES:`, {
            display: computed.display,
            visibility: computed.visibility,
            opacity: computed.opacity,
            zIndex: computed.zIndex,
            position: computed.position,
            top: computed.top,
            left: computed.left,
            right: computed.right,
            bottom: computed.bottom,
            width: computed.width,
            height: computed.height,
            pointerEvents: computed.pointerEvents,
            transform: computed.transform,
            overflow: computed.overflow
        });
        
        const rect = modal.getBoundingClientRect();
        console.log(`[ADMIN RESERVATIONS][DELETE] 6. BOUNDING RECT:`, {
            x: rect.x,
            y: rect.y,
            width: rect.width,
            height: rect.height,
            top: rect.top,
            left: rect.left,
            right: rect.right,
            bottom: rect.bottom
        });
        
        // Check parent elements
        let parent = modal.parentElement;
        let level = 0;
        console.log(`[ADMIN RESERVATIONS][DELETE] 6. PARENT CHAIN:`);
        while (parent && level < 5) {
            const parentComputed = getComputedStyle(parent);
            console.log(`[ADMIN RESERVATIONS][DELETE] 6. Parent ${level} (${parent.tagName}${parent.id ? '#' + parent.id : ''}${parent.className ? '.' + parent.className.split(' ')[0] : ''}):`, {
                display: parentComputed.display,
                visibility: parentComputed.visibility,
                opacity: parentComputed.opacity,
                zIndex: parentComputed.zIndex,
                position: parentComputed.position,
                overflow: parentComputed.overflow
            });
            parent = parent.parentElement;
            level++;
        }
        
        // Check overlay and content
        const overlay = modal.querySelector('.confirmation-modal-overlay');
        const content = modal.querySelector('.confirmation-modal-content');
        if (overlay) {
            const overlayComputed = getComputedStyle(overlay);
            console.log(`[ADMIN RESERVATIONS][DELETE] 6. OVERLAY STYLES:`, {
                display: overlayComputed.display,
                visibility: overlayComputed.visibility,
                opacity: overlayComputed.opacity,
                zIndex: overlayComputed.zIndex
            });
        }
        if (content) {
            const contentComputed = getComputedStyle(content);
            console.log(`[ADMIN RESERVATIONS][DELETE] 6. CONTENT STYLES:`, {
                display: contentComputed.display,
                visibility: contentComputed.visibility,
                opacity: contentComputed.opacity,
                zIndex: contentComputed.zIndex
            });
        }
    }, 100);
    
    // Apply translations to modal
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
    
    console.log(`[ADMIN RESERVATIONS][DELETE] 6. Modal opened successfully`);
}

async function handleDeleteBooking(bookingReference) {
    console.log(`[ADMIN RESERVATIONS][CANCEL] 7. Confirmation button clicked - Booking: ${bookingReference}`);
    console.log(`[ADMIN RESERVATIONS][CANCEL] 8. Starting API request...`);
    console.log(`[ADMIN RESERVATIONS][CANCEL] 8. URL: /admin/bookings/${bookingReference}`);
    console.log(`[ADMIN RESERVATIONS][CANCEL] 8. Method: DELETE`);
    
    try {
        const response = await apiFetch(`/admin/bookings/${bookingReference}`, {
            method: "DELETE",
        });

        console.log(`[ADMIN RESERVATIONS][CANCEL] 9. Response received - Status: ${response?.status}, OK: ${response?.ok}`);

        if (!response || !response.ok) {
            const errorData = await response?.json().catch(() => ({ message: "Unknown error" }));
            
            console.log(`[ADMIN RESERVATIONS][CANCEL] 9. Response error data:`, errorData);
            
            // Check if it's already cancelled error
            if (errorData.message && errorData.message.toLowerCase().includes("already cancelled")) {
                console.log(`[ADMIN RESERVATIONS][CANCEL] 10. Error: Already cancelled - showing info toast`);
                const errorMessage = window.translations?.bookings_cancel_already_cancelled || 
                    "This reservation has already been cancelled.";
                showToast(errorMessage, 'info', 3000);
                
                // Refresh the bookings list to show updated status
                await loadBookingsData();
                return;
            }
            
            console.log(`[ADMIN RESERVATIONS][CANCEL] 10. Error: ${errorData.message} - showing error toast`);
            const errorMessage = window.translations?.bookings_cancel_error || 
                `Failed to cancel booking: ${errorData.message}`;
            showToast(errorMessage, 'error', 4000);
            return;
        }

        console.log(`[ADMIN RESERVATIONS][CANCEL] 10. Success - Booking cancelled`);
        
        // Success - show toast
        const successMessage = window.translations?.bookings_cancel_success || 
            `Booking ${bookingReference} has been cancelled successfully.`;
        showToast(successMessage, 'success', 3000);

        // Reload bookings data to show updated status (cancelled)
        // Don't remove from table - keep it visible with "Cancelled" status
        await loadBookingsData();
        
        console.log(`[ADMIN RESERVATIONS][CANCEL] 10. Bookings data reloaded`);
    } catch (error) {
        console.error(`[ADMIN RESERVATIONS][CANCEL] 10. ERROR: Exception caught:`, error);
        const errorMessage = window.translations?.bookings_cancel_error || 
            "An error occurred while cancelling the booking.";
        showToast(errorMessage, 'error', 4000);
    }
}

async function handlePhysicalDeleteBooking(bookingReference) {
    console.log(`[ADMIN RESERVATIONS][DELETE] 7. Confirmation button clicked - Booking: ${bookingReference}`);
    console.log(`[ADMIN RESERVATIONS][DELETE] 8. Starting API request...`);
    console.log(`[ADMIN RESERVATIONS][DELETE] 8. URL: /admin/bookings/${bookingReference}/permanent`);
    console.log(`[ADMIN RESERVATIONS][DELETE] 8. Method: DELETE`);
    
    try {
        const response = await apiFetch(`/admin/bookings/${bookingReference}/permanent`, {
            method: "DELETE",
        });

        console.log(`[ADMIN RESERVATIONS][DELETE] 9. Response received - Status: ${response?.status}, OK: ${response?.ok}`);

        if (!response || !response.ok) {
            const errorData = await response?.json().catch(() => ({ message: "Unknown error" }));
            
            console.log(`[ADMIN RESERVATIONS][DELETE] 9. Response error data:`, errorData);
            
            // Check if it's not-cancelled error
            if (errorData.message && errorData.message.toLowerCase().includes("only cancelled")) {
                console.log(`[ADMIN RESERVATIONS][DELETE] 10. Error: Not cancelled - showing warning toast`);
                const errorMessage = window.translations?.bookings_delete_not_allowed || 
                    "Only cancelled reservations can be deleted.";
                showToast(errorMessage, 'warning', 3000);
                return;
            }
            
            console.log(`[ADMIN RESERVATIONS][DELETE] 10. Error: ${errorData.message} - showing error toast`);
            const errorMessage = window.translations?.bookings_delete_error || 
                `Failed to delete booking: ${errorData.message}`;
            showToast(errorMessage, 'error', 4000);
            return;
        }

        console.log(`[ADMIN RESERVATIONS][DELETE] 10. Success - Booking permanently deleted`);
        
        // Success - show toast
        const successMessage = window.translations?.bookings_delete_success || 
            `Booking ${bookingReference} has been deleted successfully.`;
        showToast(successMessage, 'success', 3000);

        // Reload bookings data - booking is now physically removed
        await loadBookingsData();
        
        console.log(`[ADMIN RESERVATIONS][DELETE] 10. Bookings data reloaded`);
    } catch (error) {
        console.error(`[ADMIN RESERVATIONS][DELETE] 10. ERROR: Exception caught:`, error);
        const errorMessage = window.translations?.bookings_delete_error || 
            "An error occurred while deleting the booking.";
        showToast(errorMessage, 'error', 4000);
    }
}

/**
 * Removes a booking row from the table by booking reference
 * @param {string} bookingReference - The booking reference to remove
 */
function removeBookingFromTable(bookingReference) {
    const tbody = document.getElementById("bookingsTableBody");
    if (!tbody) return;
    
    // Find and remove the row
    const rows = tbody.querySelectorAll('tr');
    rows.forEach((row, index) => {
        const bookingCell = row.querySelector('.booking-reference');
        if (bookingCell && bookingCell.textContent === bookingReference) {
            // Add fade-out animation
            row.style.transition = 'opacity 0.3s ease-out';
            row.style.opacity = '0';
            
            // Remove after animation
            setTimeout(() => {
                row.remove();
                
                // Renumber remaining rows
                renumberBookingsTable();
                
                // Check if table is empty
                if (tbody.querySelectorAll('tr').length === 0) {
                    showBookingsState("no-data");
                }
            }, 300);
        }
    });
}

/**
 * Renumbers the booking table rows after deletion
 */
function renumberBookingsTable() {
    const tbody = document.getElementById("bookingsTableBody");
    if (!tbody) return;
    
    const rows = tbody.querySelectorAll('tr');
    rows.forEach((row, index) => {
        const numberCell = row.querySelector('td:first-child');
        if (numberCell) {
            numberCell.textContent = index + 1;
        }
    });
}

/* ═══════════════════════════════════════════════════════════════
   USERS DATA
   ═══════════════════════════════════════════════════════════════ */

let usersData = null;
let filteredUsersData = null;

async function loadUsersData() {
    // If already loaded, just render
    if (usersData) {
        renderUsersTable(usersData);
        return;
    }

    // Show loading state
    showUsersState("loading");

    try {
        const response = await apiFetch("/admin/users");
        
        if (!response || !response.ok) {
            console.error("Failed to load users:", response?.status);
            showUsersState("error");
            return;
        }

        usersData = await response.json();
        filteredUsersData = usersData;
        
        if (!usersData || usersData.length === 0) {
            showUsersState("no-data");
            return;
        }

        renderUsersTable(usersData);
        initializeUsersSearch();
        
        // Attach delete button listener RIGHT AFTER table is rendered
        attachUserDeleteListener();
        
    } catch (error) {
        console.error("Failed to load users:", error);
        showUsersState("error");
    }
}

function showUsersState(state) {
    const loading = document.getElementById("usersLoading");
    const error = document.getElementById("usersError");
    const noData = document.getElementById("usersNoData");
    const noResults = document.getElementById("usersNoResults");
    const table = document.getElementById("usersTableContainer");

    // Hide all
    if (loading) loading.style.display = "none";
    if (error) error.style.display = "none";
    if (noData) noData.style.display = "none";
    if (noResults) noResults.style.display = "none";
    if (table) table.style.display = "none";

    // Show requested state
    switch (state) {
        case "loading":
            if (loading) loading.style.display = "block";
            break;
        case "error":
            if (error) error.style.display = "block";
            break;
        case "no-data":
            if (noData) noData.style.display = "block";
            break;
        case "no-results":
            if (noResults) noResults.style.display = "block";
            break;
        case "table":
            if (table) table.style.display = "block";
            break;
    }
}

function renderUsersTable(users) {
    const tbody = document.getElementById("usersTableBody");
    if (!tbody) return;

    // Clear existing rows
    tbody.innerHTML = "";

    if (!users || users.length === 0) {
        showUsersState("no-results");
        return;
    }

    // Render each user
    users.forEach((user, index) => {
        const row = document.createElement("tr");
        
        // Row number
        const numberCell = document.createElement("td");
        numberCell.textContent = index + 1;
        row.appendChild(numberCell);

        // Full Name
        const nameCell = document.createElement("td");
        nameCell.textContent = user.fullName;
        row.appendChild(nameCell);

        // Participant Code
        const participantCell = document.createElement("td");
        participantCell.textContent = user.participantNumber;
        row.appendChild(participantCell);

        // Phone
        const phoneCell = document.createElement("td");
        phoneCell.textContent = user.phoneNumber || "-";
        row.appendChild(phoneCell);

        // Status
        const statusCell = document.createElement("td");
        const statusSpan = document.createElement("span");
        statusSpan.className = "user-status";
        
        // Get localized status text
        const statusKey = `users_status_${user.status.toLowerCase()}`;
        const statusText = (window.translations && window.translations[statusKey]) || user.status;
        statusSpan.textContent = statusText;
        
        // Add status-specific class
        statusSpan.classList.add(`status-${user.status.toLowerCase()}`);
        
        statusCell.appendChild(statusSpan);
        row.appendChild(statusCell);

        // Details button
        const detailsCell = document.createElement("td");
        const detailsBtn = document.createElement("button");
        detailsBtn.type = "button";
        detailsBtn.className = "user-details-btn";
        detailsBtn.setAttribute("data-lang", "users_table_details");
        const detailsText = (window.translations && window.translations.users_table_details) || "Details";
        detailsBtn.textContent = detailsText;
        detailsBtn.addEventListener("click", () => showUserDetailsModal(user));
        detailsCell.appendChild(detailsBtn);
        row.appendChild(detailsCell);

        // Delete Account button - NEW IMPLEMENTATION
        const deleteCell = document.createElement("td");
        const deleteBtn = document.createElement("button");
        deleteBtn.type = "button";
        deleteBtn.className = "user-delete-btn";
        deleteBtn.textContent = window.translations?.users_table_delete || "Hesabı Sil";
        
        // Store user data directly on button for easy access
        deleteBtn.dataset.userId = user.id;
        deleteBtn.dataset.userFullName = user.fullName;
        
        console.log('[DELETE DEBUG] Delete button created:', user.id, user.fullName);
        
        deleteCell.appendChild(deleteBtn);
        row.appendChild(deleteCell);

        tbody.appendChild(row);
    });

    // Show table
    showUsersState("table");

    // Apply translations
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
}

/* ═══════════════════════════════════════════════════════════════
   USERS SEARCH
   ═══════════════════════════════════════════════════════════════ */

function initializeUsersSearch() {
    const searchInput = document.getElementById("usersSearch");
    const statusFilter = document.getElementById("usersStatusFilter");
    
    if (!searchInput || !statusFilter) return;

    searchInput.addEventListener("input", () => {
        applyUsersFilters();
    });

    statusFilter.addEventListener("change", () => {
        applyUsersFilters();
    });
}

function applyUsersFilters() {
    if (!usersData) return;

    const searchTerm = document.getElementById("usersSearch").value.toLowerCase().trim();
    const statusValue = document.getElementById("usersStatusFilter").value;

    let filtered = usersData;

    // Apply status filter
    if (statusValue) {
        filtered = filtered.filter(user => user.status === statusValue);
    }

    // Apply search filter
    if (searchTerm) {
        filtered = filtered.filter(user => {
            return (
                user.fullName.toLowerCase().includes(searchTerm) ||
                user.participantNumber.toLowerCase().includes(searchTerm) ||
                (user.email && user.email.toLowerCase().includes(searchTerm)) ||
                (user.phoneNumber && user.phoneNumber.toLowerCase().includes(searchTerm))
            );
        });
    }

    filteredUsersData = filtered;
    renderUsersTable(filtered);
}

function filterUsers(searchTerm) {
    // Keep legacy function for backward compatibility
    applyUsersFilters();
}

/* ═══════════════════════════════════════════════════════════════
   USER DETAILS MODAL
   ═══════════════════════════════════════════════════════════════ */

function showUserDetailsModal(user) {
    const modal = document.getElementById("userDetailsModal");
    if (!modal) return;

    // Populate modal fields
    document.getElementById("modalUserEmail").textContent = user.email || "-";

    document.getElementById("modalUserFirstName").textContent = user.firstName || "-";
    document.getElementById("modalUserLastName").textContent = user.lastName || "-";

    document.getElementById("modalUserBirthdate").textContent = user.birthDate ? formatDate(user.birthDate) : "-";
    
    // Gender - localized
    const genderKey = `users_gender_${user.gender ? user.gender.toLowerCase() : "male"}`;
    const genderText = (window.translations && window.translations[genderKey]) || user.gender || "-";
    const genderElement = document.getElementById("modalUserGender");
    genderElement.textContent = genderText;
    genderElement.setAttribute("data-original-gender", user.gender || "");
    
    document.getElementById("modalUserNationality").textContent = user.citizenshipCountryCode || "-";
    
    // Document Type - localized
    const docTypeKey = `users_document_${user.documentType ? user.documentType.toLowerCase() : "passport"}`;
    const docTypeText = (window.translations && window.translations[docTypeKey]) || user.documentType || "-";
    const docTypeElement = document.getElementById("modalUserDocType");
    docTypeElement.textContent = docTypeText;
    docTypeElement.setAttribute("data-original-doctype", user.documentType || "");
    
    document.getElementById("modalUserDocNumber").textContent = user.documentNumber || "-";
    document.getElementById("modalUserExpiryDate").textContent = user.expiryDate ? formatDate(user.expiryDate) : "-";

    document.getElementById("modalUserPhoneCountryCode").textContent = user.phoneCountryCode || "-";
    document.getElementById("modalUserPhone").textContent = user.phoneNumber || "-";

    document.getElementById("modalUserRegisteredAt").textContent = user.createdAt ? formatDateTime(user.createdAt) : "-";

    // Show modal
    modal.style.display = "flex";

    // Apply translations to modal
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
}

function closeUserDetailsModal() {
    const modal = document.getElementById("userDetailsModal");
    if (modal) {
        modal.style.display = "none";
    }
}

// Initialize modal close handlers
document.addEventListener("DOMContentLoaded", () => {
    const modal = document.getElementById("userDetailsModal");
    const closeBtn = document.getElementById("closeUserModal");
    const closeFooterBtn = document.getElementById("closeUserModalBtn");

    if (closeBtn) {
        closeBtn.addEventListener("click", closeUserDetailsModal);
    }

    if (closeFooterBtn) {
        closeFooterBtn.addEventListener("click", closeUserDetailsModal);
    }

    // Close modal when clicking overlay
    if (modal) {
        modal.addEventListener("click", (e) => {
            if (e.target === modal) {
                closeUserDetailsModal();
            }
        });
    }
});

/* ═══════════════════════════════════════════════════════════════
   DELETE USER ACCOUNT - ATTACH LISTENER
   ═══════════════════════════════════════════════════════════════ */

let userDeleteListenerAttached = false;

function attachUserDeleteListener() {
    // Prevent duplicate listeners
    if (userDeleteListenerAttached) {
        console.log('[DELETE DEBUG] DELETE LISTENER ALREADY ATTACHED');
        return;
    }
    
    const usersTableBody = document.getElementById('usersTableBody');
    
    if (usersTableBody) {
        usersTableBody.addEventListener('click', function (event) {
            const deleteBtn = event.target.closest('.user-delete-btn');
            
            console.log('[DELETE DEBUG] TBODY CLICKED', event.target);
            console.log('[DELETE DEBUG] CLOSEST RESULT', deleteBtn);
            
            if (!deleteBtn) return;
            
            event.preventDefault();
            event.stopPropagation();
            
            console.log('[DELETE DEBUG] DELETE BUTTON CLICKED', deleteBtn);
            
            const userId = deleteBtn.dataset.userId;
            const userFullName = deleteBtn.dataset.userFullName;
            
            console.log('[DELETE DEBUG] USER:', userId, userFullName);
            
            // Show the new modal
            if (typeof showAdminUserDeleteModal === 'function') {
                showAdminUserDeleteModal(userId, userFullName);
            }
        });
        
        userDeleteListenerAttached = true;
        console.log('[DELETE DEBUG] DELETE LISTENER ATTACHED', usersTableBody);
    } else {
        console.error('[DELETE DEBUG] usersTableBody NOT FOUND');
    }
}

/* ═══════════════════════════════════════════════════════════════
   DELETE USER ACCOUNT - NEW STANDALONE MODAL
   ═══════════════════════════════════════════════════════════════ */

(function() {
    'use strict';
    
    let userToDelete = null;
    
    // Show confirmation modal
    window.showAdminUserDeleteModal = function(userId, userFullName) {
        const modal = document.getElementById('adminUserDeleteModal');
        const messageEl = document.getElementById('adminUserDeleteMessage');
        
        if (!modal) {
            console.error('[User Delete] Modal not found');
            return;
        }
        
        userToDelete = { userId, userFullName };
        
        // CRITICAL: Move modal to body if not already there
        if (modal.parentElement !== document.body) {
            console.log('[DELETE DEBUG] Moving modal to body from:', modal.parentElement);
            document.body.appendChild(modal);
        }
        
        // Set message
        const msg = window.translations?.users_delete_confirm || 
            'Bu istifadəçi hesabını silmək istədiyinizdən əminsiniz? Bu əməliyyat geri qaytarıla bilməz.';
        if (messageEl) {
            messageEl.textContent = msg;
        }
        
        // Force modal to be a viewport overlay
        Object.assign(modal.style, {
            position: 'fixed',
            inset: '0',
            width: '100vw',
            height: '100vh',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            visibility: 'visible',
            opacity: '1',
            zIndex: '999999',
            background: 'rgba(0, 0, 0, 0.6)',
            backdropFilter: 'blur(6px)'
        });
        
        // Force content to be visible and properly sized
        const contentDiv = modal.querySelector('div');
        if (contentDiv) {
            Object.assign(contentDiv.style, {
                position: 'relative',
                display: 'block',
                width: 'min(90vw, 450px)',
                minHeight: '180px',
                height: 'auto',
                padding: '30px',
                opacity: '1',
                visibility: 'visible',
                zIndex: '1',
                background: 'white',
                borderRadius: '12px',
                boxShadow: '0 20px 60px rgba(0, 0, 0, 0.3)'
            });
        }
        
        console.log('[DELETE DEBUG] MODAL SHOWN');
        console.log('[DELETE DEBUG] MODAL PARENT NOW:', modal.parentElement);
        console.log('[DELETE DEBUG] MODAL RECT:', modal.getBoundingClientRect());
    };
    
    // Initialize delete functionality
    function initializeUserDelete() {
        
        // Get NEW modal elements
        const modal = document.getElementById('adminUserDeleteModal');
        const messageEl = document.getElementById('adminUserDeleteMessage');
        const cancelBtn = document.getElementById('adminUserDeleteCancelBtn');
        const confirmBtn = document.getElementById('adminUserDeleteConfirmBtn');
        
        if (!modal || !cancelBtn || !confirmBtn) {
            console.error('[User Delete] New modal elements not found');
            return;
        }
        
        console.log('[User Delete] New modal initialized successfully');
        
        // Hide modal function
        function hideModal() {
            modal.style.display = 'none';
            userToDelete = null;
        }
        
        // Cancel button
        cancelBtn.addEventListener('click', hideModal);
        
        // Click backdrop to close
        modal.addEventListener('click', function(e) {
            if (e.target === modal) {
                hideModal();
            }
        });
        
        // Confirm deletion
        confirmBtn.addEventListener('click', async function() {
            if (!userToDelete) return;
            
            const { userId, userFullName } = userToDelete;
            hideModal();
            
            try {
                const response = await apiFetch(`/admin/users/${userId}`, {
                    method: 'DELETE'
                });
                
                if (!response.ok) {
                    let errorMsg = 'Unknown error';
                    try {
                        const errData = await response.json();
                        errorMsg = errData?.message || errData?.error || errorMsg;
                    } catch (e) {}
                    
                    const msg = window.translations?.users_delete_error || 
                        'İstifadəçi hesabı silinərkən xəta baş verdi.';
                    showToast(`${msg} (${errorMsg})`, 'error', 4000);
                    return;
                }
                
                // Success
                const successMsg = window.translations?.users_delete_success || 
                    'İstifadəçi hesabı uğurla silindi.';
                showToast(successMsg, 'success', 3000);
                
                // Remove from local data
                if (window.usersData) {
                    window.usersData = window.usersData.filter(u => u.id !== userId);
                }
                if (window.filteredUsersData) {
                    window.filteredUsersData = window.filteredUsersData.filter(u => u.id !== userId);
                }
                
                // Re-render table
                if (typeof renderUsersTable === 'function' && window.filteredUsersData) {
                    renderUsersTable(window.filteredUsersData);
                }
                
                // Reload dashboard stats
                if (typeof loadDashboardStats === 'function') {
                    loadDashboardStats();
                }
                
            } catch (error) {
                console.error('[User Delete] Error:', error);
                const msg = window.translations?.users_delete_error || 
                    'İstifadəçi hesabı silinərkən xəta baş verdi.';
                showToast(msg, 'error', 4000);
            }
        });
    }
    
    // Initialize safely - handle case where DOMContentLoaded already fired
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initializeUserDelete);
    } else {
        initializeUserDelete();
    }
})();

/* ═══════════════════════════════════════════════════════════════
   UPDATE USER STATUS/GENDER/DOCTYPE TRANSLATIONS
   ═══════════════════════════════════════════════════════════════ */

function updateUserStatusTranslations() {
    // Update all status badges with current language
    const statusElements = document.querySelectorAll(".user-status");
    
    statusElements.forEach(statusElement => {
        const classList = Array.from(statusElement.classList);
        const statusClass = classList.find(cls => cls.startsWith("status-"));
        
        if (statusClass) {
            const status = statusClass.replace("status-", "");
            const statusKey = `users_status_${status}`;
            if (window.translations && window.translations[statusKey]) {
                statusElement.textContent = window.translations[statusKey];
            }
        }
    });
}

function updateUserGenderTranslations() {
    // Update gender in modal if open
    const genderElement = document.getElementById("modalUserGender");
    if (genderElement) {
        const originalGender = genderElement.getAttribute("data-original-gender");
        if (originalGender) {
            const genderKey = `users_gender_${originalGender.toLowerCase()}`;
            if (window.translations && window.translations[genderKey]) {
                genderElement.textContent = window.translations[genderKey];
            }
        }
    }
}

function updateUserDocumentTypeTranslations() {
    // Update document type in modal if open
    const docTypeElement = document.getElementById("modalUserDocType");
    if (docTypeElement) {
        const originalDocType = docTypeElement.getAttribute("data-original-doctype");
        if (originalDocType) {
            const docTypeKey = `users_document_${originalDocType.toLowerCase()}`;
            if (window.translations && window.translations[docTypeKey]) {
                docTypeElement.textContent = window.translations[docTypeKey];
            }
        }
    }
}

/* ═══════════════════════════════════════════════════════════════
   HELPER FUNCTIONS
   ═══════════════════════════════════════════════════════════════ */

function formatDate(dateString) {
    if (!dateString) return "-";
    const date = new Date(dateString);
    return date.toLocaleDateString("en-GB"); // DD/MM/YYYY
}

function formatDateTime(dateTimeString) {
    if (!dateTimeString) return "-";
    const date = new Date(dateTimeString);
    return date.toLocaleString("en-GB"); // DD/MM/YYYY, HH:MM:SS
}

/* ═══════════════════════════════════════════════════════════════
   FLIGHTS DATA
   ═══════════════════════════════════════════════════════════════ */

let flightsData = null;
let filteredFlightsData = null;

// Store airport timezone data
let airportTimezoneMap = {};

/* ═══════════════════════════════════════════════════════════════
   FLIGHT TIMEZONE & CALCULATION UTILITIES
   ═══════════════════════════════════════════════════════════════ */

/**
 * Get 24-hour time value from input field (type="time" returns HH:mm by default)
 * @param {string} fieldId - ID of the time input field
 * @returns {string} Time in 24-hour format (HH:mm)
 */
function get24HourTime(fieldId) {
    const field = document.getElementById(fieldId);
    if (!field) return '';
    return field.value || ''; // type="time" inputs already return HH:mm format
}

/**
 * Set time value in input field (24-hour format HH:mm)
 * @param {string} fieldId - ID of the time input field
 * @param {string} timeValue - Time value in HH:mm format
 */
function setTimeValue(fieldId, timeValue) {
    const field = document.getElementById(fieldId);
    if (!field) return;
    
    // Ensure proper HH:mm format
    if (timeValue && /^\d{1,2}:\d{2}$/.test(timeValue)) {
        const [hours, minutes] = timeValue.split(':');
        const h = parseInt(hours, 10);
        const m = parseInt(minutes, 10);
        if (h >= 0 && h <= 23 && m >= 0 && m <= 59) {
            field.value = `${String(h).padStart(2, '0')}:${String(m).padStart(2, '0')}`;
            return;
        }
    }
    
    field.value = timeValue || '';
}

/**
 * Convert local date/time at specific airport to UTC using IANA timezone
 * @param {string} dateStr - Date in YYYY-MM-DD format
 * @param {string} timeStr - Time in HH:mm format
 * @param {string} timezoneId - IANA timezone (e.g., "Asia/Baku")
 * @returns {Date} UTC Date object
 */
function localToUTC(dateStr, timeStr, timezoneId) {
    if (!dateStr || !timeStr || !timezoneId) {
        throw new Error("Date, time, and timezone are required");
    }
    
    try {
        // Create a date-time string
        const dateTimeStr = `${dateStr}T${timeStr}:00`;
        
        // Use a technique to get the correct UTC time:
        // Format a known UTC time in the target timezone, then calculate the offset
        const dummyDate = new Date(dateTimeStr + 'Z'); // Parse as UTC first
        
        const formatter = new Intl.DateTimeFormat('en-US', {
            timeZone: timezoneId,
            year: 'numeric',
            month: '2-digit',
            day: '2-digit',
            hour: '2-digit',
            minute: '2-digit',
            second: '2-digit',
            hour12: false
        });
        
        // Get how the dummy UTC date appears in the target timezone
        const parts = formatter.formatToParts(dummyDate);
        const getValue = (type) => parts.find(p => p.type === type)?.value;
        
        // Reconstruct as UTC date
        const tzAsUTCDate = new Date(Date.UTC(
            parseInt(getValue('year')),
            parseInt(getValue('month')) - 1,
            parseInt(getValue('day')),
            parseInt(getValue('hour')),
            parseInt(getValue('minute')),
            parseInt(getValue('second'))
        ));
        
        // Calculate the offset
        const offset = dummyDate.getTime() - tzAsUTCDate.getTime();
        
        // Parse our input as UTC and apply the offset
        const [year, month, day] = dateStr.split('-').map(Number);
        const [hour, minute] = timeStr.split(':').map(Number);
        const inputAsUTC = new Date(Date.UTC(year, month - 1, day, hour, minute, 0));
        
        return new Date(inputAsUTC.getTime() + offset);
    } catch (error) {
        console.error("Error converting local to UTC:", error);
        throw error;
    }
}

/**
 * Format UTC date to local time string for display
 * @param {Date} utcDate - UTC Date object
 * @param {string} timezoneId - IANA timezone
 * @returns {string} Time in HH:mm format
 */
function utcToLocalTime(utcDate, timezoneId) {
    if (!utcDate || !timezoneId) return "--:--";
    
    try {
        const formatter = new Intl.DateTimeFormat('en-US', {
            timeZone: timezoneId,
            hour: '2-digit',
            minute: '2-digit',
            hour12: false
        });
        
        const formatted = formatter.format(utcDate);
        // Format returns "HH:MM" with en-US and hour12: false
        return formatted;
    } catch (error) {
        console.error("Error formatting time:", error);
        return "--:--";
    }
}

/**
 * Calculate arrival time based on departure + duration
 * @param {string} departureDate - YYYY-MM-DD
 * @param {string} departureTime - HH:mm
 * @param {number} durationMinutes - Duration in minutes
 * @param {string} departureTimezone - Departure airport IANA timezone
 * @param {string} arrivalTimezone - Arrival airport IANA timezone
 * @returns {string} Arrival time in HH:mm format at arrival timezone
 */
function calculateArrivalTime(departureDate, departureTime, durationMinutes, departureTimezone, arrivalTimezone) {
    if (!departureDate || !departureTime || !durationMinutes || !departureTimezone || !arrivalTimezone) {
        return "--:--";
    }
    
    try {
        // Convert departure to UTC
        const departureUTC = localToUTC(departureDate, departureTime, departureTimezone);
        
        // Add duration in milliseconds (duration * 60 seconds * 1000 ms)
        const arrivalUTC = new Date(departureUTC.getTime() + (durationMinutes * 60 * 1000));
        
        // Convert to arrival airport local time
        const arrivalTime = utcToLocalTime(arrivalUTC, arrivalTimezone);
        
        return arrivalTime;
    } catch (error) {
        console.error("Error calculating arrival time:", error);
        return "--:--";
    }
}

/**
 * Calculate arrival date and time from departure info
 * Returns object with { date: "DD/MM/YYYY", time: "HH:mm", utcDate: Date }
 */
function calculateArrivalDateTime(departureDate, departureTime, durationMinutes, departureTimezone, arrivalTimezone) {
    if (!departureDate || !departureTime || !durationMinutes || !departureTimezone || !arrivalTimezone) {
        return { date: "--/--/----", time: "--:--", utcDate: null };
    }
    
    try {
        // Convert departure to UTC
        const departureUTC = localToUTC(departureDate, departureTime, departureTimezone);
        
        // Add duration in milliseconds
        const arrivalUTC = new Date(departureUTC.getTime() + (durationMinutes * 60 * 1000));
        
        // Convert to arrival airport local time using Intl.DateTimeFormat
        const formatter = new Intl.DateTimeFormat('en-GB', {
            timeZone: arrivalTimezone,
            year: 'numeric',
            month: '2-digit',
            day: '2-digit',
            hour: '2-digit',
            minute: '2-digit',
            hour12: false
        });
        
        const parts = formatter.formatToParts(arrivalUTC);
        const day = parts.find(p => p.type === 'day').value;
        const month = parts.find(p => p.type === 'month').value;
        const year = parts.find(p => p.type === 'year').value;
        const hour = parts.find(p => p.type === 'hour').value;
        const minute = parts.find(p => p.type === 'minute').value;
        
        return {
            date: `${day}/${month}/${year}`,
            time: `${hour}:${minute}`,
            utcDate: arrivalUTC
        };
    } catch (error) {
        console.error("Error calculating arrival date/time:", error);
        return { date: "--/--/----", time: "--:--", utcDate: null };
    }
}

/**
 * Get airport timezone from loaded airports data
 * @param {string} airportId - Airport ID
 * @returns {string} IANA timezone ID or "UTC"
 */
function getAirportTimezone(airportId) {
    if (!airportId) return "UTC";
    return airportTimezoneMap[airportId] || "UTC";
}

/**
 * Get UTC offset string for a timezone at a specific date/time
 * @param {string} timezoneId - IANA timezone
 * @param {Date} date - Date object to check (for DST)
 * @returns {string} UTC offset string like "UTC+3" or "UTC-5"
 */
function getUTCOffsetString(timezoneId, date = new Date()) {
    if (!timezoneId) return "UTC+0";
    
    try {
        const formatter = new Intl.DateTimeFormat('en-US', {
            timeZone: timezoneId,
            timeZoneName: 'short'
        });
        
        const parts = formatter.formatToParts(date);
        const timeZoneName = parts.find(p => p.type === 'timeZoneName')?.value;
        
        // If we can extract offset from timeZoneName (e.g., "GMT+3")
        if (timeZoneName && timeZoneName.includes('GMT')) {
            return timeZoneName.replace('GMT', 'UTC');
        }
        
        // Calculate offset manually
        const utcDate = new Date(date.toLocaleString('en-US', { timeZone: 'UTC' }));
        const tzDate = new Date(date.toLocaleString('en-US', { timeZone: timezoneId }));
        const offsetMinutes = (tzDate - utcDate) / (1000 * 60);
        const offsetHours = offsetMinutes / 60;
        
        if (offsetHours === 0) return "UTC+0";
        
        const sign = offsetHours >= 0 ? '+' : '';
        // Show as integer if whole hours, otherwise show with decimal
        if (Number.isInteger(offsetHours)) {
            return `UTC${sign}${offsetHours}`;
        } else {
            return `UTC${sign}${offsetHours.toFixed(1)}`;
        }
    } catch (error) {
        console.error("Error getting UTC offset:", error);
        return "UTC+0";
    }
}

/**
 * Get airport city name from loaded airports
 * @param {string} airportId - Airport ID
 * @returns {string} City name in current language
 */
function getAirportCity(airportId) {
    if (!airportId || !loadedAirports) return "";
    
    const airport = loadedAirports.find(ap => ap.id === parseInt(airportId));
    if (!airport) return "";
    
    // Return city name (already in current language from backend)
    return airport.city || "";
}

/**
 * Get airport country name from loaded airports
 * @param {string} airportId - Airport ID
 * @returns {string} Country name in current language
 */
function getAirportCountry(airportId) {
    if (!airportId || !loadedAirports) return "";
    
    const airport = loadedAirports.find(ap => ap.id === parseInt(airportId));
    if (!airport) return "";
    
    // Return country name (already in current language from backend)
    return airport.country || "";
}

/**
 * Validate if departure is at least 6 hours in the future
 * @param {string} date - YYYY-MM-DD
 * @param {string} time - HH:mm
 * @param {string} timezoneId - IANA timezone
 * @returns {boolean} true if valid (6+ hours in future)
 */
function isValidDeparture6h(date, time, timezoneId) {
    if (!date || !time || !timezoneId) return false;
    
    try {
        const departureUTC = localToUTC(date, time, timezoneId);
        const nowUTC = new Date();
        const hoursDiff = (departureUTC - nowUTC) / (1000 * 60 * 60);
        
        return hoursDiff >= 6;
    } catch (error) {
        console.error("Error validating departure time:", error);
        return false;
    }
}

/**
 * Validate if return departure is at least 24 hours after outbound departure
 * @param {string} outboundDate - YYYY-MM-DD
 * @param {string} outboundTime - HH:mm
 * @param {string} outboundTimezone - IANA timezone
 * @param {string} returnDate - YYYY-MM-DD
 * @param {string} returnTime - HH:mm
 * @param {string} returnTimezone - IANA timezone
 * @returns {boolean} true if valid (24+ hours after outbound)
 */
/**
 * Validate if return departure is at least 24 hours after outbound ARRIVAL
 * @param {string} outboundDate - Outbound departure date (YYYY-MM-DD)
 * @param {string} outboundTime - Outbound departure time (HH:mm)
 * @param {string} outboundDepartureTimezone - Outbound departure airport timezone
 * @param {number} durationMinutes - Flight duration in minutes
 * @param {string} outboundArrivalTimezone - Outbound arrival airport timezone
 * @param {string} returnDate - Return departure date (YYYY-MM-DD)
 * @param {string} returnTime - Return departure time (HH:mm)
 * @param {string} returnTimezone - Return departure airport timezone
 * @returns {boolean} True if return is at least 24h after outbound arrival
 */
function isValidReturn24hAfterArrival(outboundDate, outboundTime, outboundDepartureTimezone, durationMinutes, outboundArrivalTimezone, returnDate, returnTime, returnTimezone) {
    if (!outboundDate || !outboundTime || !outboundDepartureTimezone || !durationMinutes || !outboundArrivalTimezone || !returnDate || !returnTime || !returnTimezone) {
        return false;
    }
    
    try {
        // Calculate outbound arrival UTC
        const outboundDepartureUTC = localToUTC(outboundDate, outboundTime, outboundDepartureTimezone);
        const outboundArrivalUTC = new Date(outboundDepartureUTC.getTime() + (durationMinutes * 60 * 1000));
        
        // Calculate return departure UTC
        const returnUTC = localToUTC(returnDate, returnTime, returnTimezone);
        
        // Check if return is at least 24 hours after outbound arrival
        const hoursDiff = (returnUTC - outboundArrivalUTC) / (1000 * 60 * 60);
        
        return hoursDiff >= 24;
    } catch (error) {
        console.error("Error validating return time:", error);
        return false;
    }
}

// Get current admin currency from CurrencyService
function getFlightsAdminCurrency() {
    if (window.CurrencyService && typeof CurrencyService.getCurrent === "function") {
        return CurrencyService.getCurrent();
    }
    return "USD";
}

async function loadFlightsData() {
    // If already loaded, just render
    if (flightsData) {
        renderFlightsTable(flightsData);
        return;
    }

    // Show loading state
    showFlightsState("loading");

    try {
        // Get current language for localized city names
        const currentLang = localStorage.getItem("lang") || "en";
        const response = await apiFetch(`/flights?language=${currentLang}`);
        
        if (!response || !response.ok) {
            console.error("Failed to load flights:", response?.status);
            showFlightsState("error");
            return;
        }

        const responseBody = await response.json();
        
        console.log("[FLIGHT DEBUG] ========== GET /flights RESPONSE ==========");
        console.log("First flight (if exists):", responseBody.data?.[0] ? JSON.stringify(responseBody.data[0], null, 2) : "No flights");
        console.log("[FLIGHT DEBUG] ============================================");
        
        // Extract the actual flight array from ApiResponse<T> wrapper
        // Backend returns: { success: true, message: "...", data: [...] }
        flightsData = responseBody.data || responseBody || [];
        filteredFlightsData = flightsData;
        
        if (!flightsData || flightsData.length === 0) {
            showFlightsState("no-data");
            return;
        }

        renderFlightsTable(flightsData);
        initializeFlightsSearch();
        initializeFlightsStatusFilter();
        initializeFlightsCurrencySwitcher();
        
    } catch (error) {
        console.error("Failed to load flights:", error);
        showFlightsState("error");
    }
}

// Initialize currency switcher for flights table
function initializeFlightsCurrencySwitcher() {
    const currencyButtons = document.querySelectorAll(".flights-currency-switcher .currency-btn");
    
    // Get current currency from CurrencyService
    const currentCurrency = getFlightsAdminCurrency();
    
    currencyButtons.forEach(btn => {
        // Set initial active state based on current currency
        if (btn.dataset.currency === currentCurrency) {
            btn.classList.add("active");
        }
        
        btn.addEventListener("click", () => {
            const newCurrency = btn.dataset.currency;
            console.log(`[CURRENCY DEBUG] selected: ${newCurrency}`);
            
            if (newCurrency === getFlightsAdminCurrency()) return;
            
            // Update active state
            currencyButtons.forEach(b => b.classList.remove("active"));
            btn.classList.add("active");
            
            // Use CurrencyService to set currency (this will trigger currencyChanged event)
            if (window.CurrencyService) {
                CurrencyService.setCurrent(newCurrency);
            }
            
            // Re-render table immediately (will also be triggered by currencyChanged event, but this ensures immediate update)
            console.log(`[CURRENCY DEBUG] flight prices refreshed`);
            renderFlightsTable(filteredFlightsData || flightsData);
        });
    });
}

// Initialize currency switcher for reports section
function initializeReportsCurrencySwitcher() {
    const currencyButtons = document.querySelectorAll(".reports-currency-switcher .currency-btn");
    
    const currentCurrency = getFlightsAdminCurrency();
    
    currencyButtons.forEach(btn => {
        // Set initial active state
        if (btn.dataset.currency === currentCurrency) {
            btn.classList.add("active");
        }
        
        btn.addEventListener("click", () => {
            const newCurrency = btn.dataset.currency;
            
            // Update active state
            currencyButtons.forEach(b => b.classList.remove("active"));
            btn.classList.add("active");
            
            // Use CurrencyService to set currency
            if (window.CurrencyService) {
                CurrencyService.setCurrent(newCurrency);
            }
            
            // Re-render reports with new currency
            if (reportsData) {
                renderReports(reportsData);
            }
        });
    });
}

// Initialize currency switcher for Dashboard Current Balance card
function initializeDashboardBalanceCurrencySwitcher() {
    const dashboardButtons = document.querySelectorAll(".dashboard-balance-currency-btn");
    
    if (dashboardButtons.length === 0) {
        console.warn("[Dashboard Balance Currency] No dashboard balance currency buttons found");
        return;
    }
    
    console.log("[Dashboard Balance Currency] Initializing", dashboardButtons.length, "buttons");
    
    const currentCurrency = getFlightsAdminCurrency();
    
    dashboardButtons.forEach(btn => {
        // Remove old event listeners by cloning
        const newBtn = btn.cloneNode(true);
        btn.parentNode.replaceChild(newBtn, btn);
        
        // Set initial active state
        if (newBtn.dataset.currency === currentCurrency) {
            newBtn.classList.add("active");
        } else {
            newBtn.classList.remove("active");
        }
        
        // Add click handler
        newBtn.addEventListener("click", (e) => {
            e.preventDefault();
            e.stopPropagation();
            
            const newCurrency = newBtn.dataset.currency;
            console.log("[Dashboard Balance Currency] Switching to", newCurrency);
            
            // Update active state for all buttons
            document.querySelectorAll(".dashboard-balance-currency-btn").forEach(b => {
                if (b.dataset.currency === newCurrency) {
                    b.classList.add("active");
                } else {
                    b.classList.remove("active");
                }
            });
            
            // Use CurrencyService to set currency
            if (window.CurrencyService) {
                CurrencyService.setCurrent(newCurrency);
            }
            
            // Re-render the dashboard balance value
            if (dashboardStats && dashboardStats.totalRevenue != null) {
                const formatCurrency = (usdAmount) => {
                    if (window.CurrencyService) {
                        return CurrencyService.format(usdAmount, newCurrency);
                    }
                    const symbol = newCurrency === "AZN" ? "₼" : newCurrency === "EUR" ? "€" : "$";
                    return `${symbol}${usdAmount.toFixed(0)}`;
                };
                
                const balanceElement = document.getElementById("currentBalance");
                if (balanceElement) {
                    balanceElement.textContent = formatCurrency(dashboardStats.totalRevenue);
                }
            }
        });
    });
}

// Helper function to format duration with proper localization
function formatDuration(minutes) {
    if (!minutes || minutes === 0) return "-";
    
    const hours = Math.floor(minutes / 60);
    const mins = minutes % 60;
    
    const parts = [];
    
    if (hours > 0) {
        const hourLabel = hours === 1 
            ? (window.translations?.duration_hour || "hour")
            : (window.translations?.duration_hours || "hours");
        parts.push(`${hours} ${hourLabel}`);
    }
    
    if (mins > 0) {
        const minuteLabel = mins === 1
            ? (window.translations?.duration_minute || "minute")
            : (window.translations?.duration_minutes || "minutes");
        parts.push(`${mins} ${minuteLabel}`);
    }
    
    return parts.join(" ");
}

// Helper function to get localized cabin name
function getLocalizedCabinName(cabinType) {
    const cabinKey = `cabin_${cabinType.toLowerCase().replace(/\s+/g, "_")}`;
    return window.translations?.[cabinKey] || cabinType;
}

function showFlightsState(state) {
    const loading = document.getElementById("flightsLoading");
    const error = document.getElementById("flightsError");
    const noData = document.getElementById("flightsNoData");
    const noResults = document.getElementById("flightsNoResults");
    const table = document.getElementById("flightsTableContainer");

    // Hide all
    if (loading) loading.style.display = "none";
    if (error) error.style.display = "none";
    if (noData) noData.style.display = "none";
    if (noResults) noResults.style.display = "none";
    if (table) table.style.display = "none";

    // Show requested state
    switch (state) {
        case "loading":
            if (loading) loading.style.display = "block";
            break;
        case "error":
            if (error) error.style.display = "block";
            break;
        case "no-data":
            if (noData) noData.style.display = "block";
            break;
        case "no-results":
            if (noResults) noResults.style.display = "block";
            break;
        case "table":
            if (table) table.style.display = "block";
            break;
    }
}

function renderFlightsTable(flights) {
    const tbody = document.getElementById("flightsTableBody");
    if (!tbody) return;

    // Clear existing rows
    tbody.innerHTML = "";

    // Safety check: ensure flights is an array
    if (!flights || !Array.isArray(flights) || flights.length === 0) {
        showFlightsState("no-results");
        return;
    }

    // Get current admin currency (defaults to USD)
    const adminCurrency = getFlightsAdminCurrency();

    // Render each flight
    flights.forEach((flight, index) => {
        const row = document.createElement("tr");
        
        // Row number
        const numberCell = document.createElement("td");
        numberCell.textContent = index + 1;
        row.appendChild(numberCell);

        // Flight code
        const flightCell = document.createElement("td");
        const flightSpan = document.createElement("span");
        flightSpan.className = "flight-code";
        flightSpan.textContent = flight.flightNumber;
        flightCell.appendChild(flightSpan);
        row.appendChild(flightCell);

        // Route
        const routeCell = document.createElement("td");
        const routeSpan = document.createElement("span");
        routeSpan.className = "flight-route";
        // Determine trip type from returnLeg presence
        const isRoundTrip = flight.returnLeg !== null && flight.returnLeg !== undefined;
        const tripType = isRoundTrip ? 'roundtrip' : 'oneway';
        // Use bidirectional arrow for round-trip, regular arrow for one-way
        const arrow = isRoundTrip ? '↔' : '→';
        const routeFrom = flight.route?.from || flight.routeFrom || '';
        const routeTo = flight.route?.to || flight.routeTo || '';
        routeSpan.textContent = `${routeFrom} ${arrow} ${routeTo}`;
        routeCell.appendChild(routeSpan);
        row.appendChild(routeCell);

        // Type
        const typeCell = document.createElement("td");
        const typeSpan = document.createElement("span");
        typeSpan.className = "flight-type";
        
        // Get localized type text
        const typeKey = `flights_type_${tripType}`;
        const typeText = (window.translations && window.translations[typeKey]) || tripType;
        typeSpan.textContent = typeText;
        typeSpan.setAttribute("data-original-type", tripType);
        
        typeCell.appendChild(typeSpan);
        row.appendChild(typeCell);

        // Aircraft
        const aircraftCell = document.createElement("td");
        const aircraftSpan = document.createElement("span");
        aircraftSpan.className = "flight-aircraft";
        aircraftSpan.textContent = flight.aircraft || flight.aircraftModel || '-';
        aircraftCell.appendChild(aircraftSpan);
        row.appendChild(aircraftCell);

        // Prices column - show cabin prices directly from flight data
        const pricesCell = document.createElement("td");
        const pricesDiv = document.createElement("div");
        pricesDiv.className = "flight-prices";
        
        // Get currency and prices from backend
        const prices = flight.prices || {};
        const flightCurrency = prices.currency || flight.priceCurrency || 'USD';
        
        // Get admin's selected currency
        const adminCurrency = getFlightsAdminCurrency();
        
        // Helper to format price with currency conversion
        const formatPrice = (priceInFlightCurrency) => {
            if (!priceInFlightCurrency) return null;
            
            // Convert price from flight's currency to admin's selected currency
            let convertedPrice = priceInFlightCurrency;
            if (window.CurrencyService && window.CurrencyService.convert) {
                convertedPrice = CurrencyService.convert(priceInFlightCurrency, flightCurrency, adminCurrency);
            }
            
            // Format with admin's selected currency
            if (window.CurrencyService && window.CurrencyService.format) {
                return CurrencyService.format(convertedPrice, adminCurrency);
            }
            
            // Manual formatting based on admin's selected currency
            const formattedAmount = convertedPrice.toFixed(2);
            switch(adminCurrency.toUpperCase()) {
                case 'USD': return `$${formattedAmount}`;
                case 'EUR': return `€${formattedAmount}`;
                case 'AZN': return `₼${formattedAmount}`;
                default: return `${adminCurrency} ${formattedAmount}`;
            }
        };

        // Build cabin price lines with localized cabin names
        const priceLines = [];
        
        if (prices.economy) {
            const cabinName = getLocalizedCabinName("economy");
            priceLines.push(`${cabinName}: ${formatPrice(prices.economy)}`);
        }
        if (prices.premiumEconomy) {
            const cabinName = getLocalizedCabinName("premium_economy");
            priceLines.push(`${cabinName}: ${formatPrice(prices.premiumEconomy)}`);
        }
        if (prices.business) {
            const cabinName = getLocalizedCabinName("business");
            priceLines.push(`${cabinName}: ${formatPrice(prices.business)}`);
        }
        if (prices.first) {
            const cabinName = getLocalizedCabinName("first");
            priceLines.push(`${cabinName}: ${formatPrice(prices.first)}`);
        }

        pricesDiv.innerHTML = priceLines.join('<br>');
        pricesCell.appendChild(pricesDiv);
        row.appendChild(pricesCell);

        // Status
        const statusCell = document.createElement("td");
        const statusSpan = document.createElement("span");
        statusSpan.className = "flight-status";
        
        // Get localized status text
        const statusKey = `flights_status_${flight.status.toLowerCase()}`;
        const statusText = (window.translations && window.translations[statusKey]) || flight.status;
        statusSpan.textContent = statusText;
        
        // Add status-specific class
        statusSpan.classList.add(`status-${flight.status.toLowerCase()}`);
        
        statusCell.appendChild(statusSpan);
        row.appendChild(statusCell);

        // Details button
        const detailsCell = document.createElement("td");
        const detailsBtn = document.createElement("button");
        detailsBtn.className = "flight-details-btn";
        detailsBtn.setAttribute("data-lang", "flights_table_details");
        const detailsText = (window.translations && window.translations.flights_table_details) || "Details";
        detailsBtn.textContent = detailsText;
        detailsBtn.addEventListener("click", () => showFlightDetailsModal(flight));
        detailsCell.appendChild(detailsBtn);
        row.appendChild(detailsCell);

        // Cancel button
        const cancelCell = document.createElement("td");
        const cancelBtn = document.createElement("button");
        cancelBtn.className = "flight-cancel-btn";
        cancelBtn.setAttribute("data-lang", "flights_table_cancel");
        const cancelText = (window.translations && window.translations.flights_table_cancel) || "Cancel";
        cancelBtn.textContent = cancelText;
        
        // Cancel button only active for Scheduled flights
        if (flight.status === "Scheduled") {
            cancelBtn.addEventListener("click", () => confirmCancelFlight(flight));
        } else {
            cancelBtn.disabled = true;
            cancelBtn.style.opacity = "0.5";
            cancelBtn.style.cursor = "not-allowed";
        }
        
        cancelCell.appendChild(cancelBtn);
        row.appendChild(cancelCell);

        // Delete button
        const deleteCell = document.createElement("td");
        const deleteBtn = document.createElement("button");
        deleteBtn.className = "flight-delete-btn";
        deleteBtn.setAttribute("data-lang", "flights_table_delete");
        const deleteText = (window.translations && window.translations.flights_table_delete) || "Delete";
        deleteBtn.textContent = deleteText;
        
        // Different behavior based on flight status
        if (flight.status === "Completed") {
            // Completed flights can be hard deleted
            deleteBtn.addEventListener("click", () => confirmDeleteFlight(flight));
        } else if (flight.status === "Departed") {
            // In-progress flights: cannot be deleted
            deleteBtn.disabled = true;
            deleteBtn.style.opacity = "0.5";
            deleteBtn.style.cursor = "not-allowed";
            deleteBtn.addEventListener("click", () => {
                const message = window.translations?.flights_delete_inprogress_not_allowed || "İcrada olan uçuşlar silinə bilməz.";
                showToast(message, "error");
            });
        } else if (flight.status === "Cancelled") {
            // Cancelled flights can be hard deleted
            deleteBtn.addEventListener("click", () => confirmDeleteFlight(flight));
        } else {
            // All other statuses (Scheduled): disabled, use Cancel instead
            deleteBtn.disabled = true;
            deleteBtn.style.opacity = "0.5";
            deleteBtn.style.cursor = "not-allowed";
            deleteBtn.addEventListener("click", () => {
                const message = window.translations?.flights_delete_use_cancel || "Planlaşdırılan uçuşlar üçün 'Ləğv et' istifadə edin.";
                showToast(message, "error");
            });
        }
        
        deleteCell.appendChild(deleteBtn);
        row.appendChild(deleteCell);

        tbody.appendChild(row);
    });

    // Show table
    showFlightsState("table");

    // Apply translations
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
}

/* ═══════════════════════════════════════════════════════════════
   FLIGHTS SEARCH
   ═══════════════════════════════════════════════════════════════ */

function initializeFlightsSearch() {
    const searchInput = document.getElementById("flightsSearch");
    if (!searchInput) return;

    searchInput.addEventListener("input", (e) => {
        applyFlightsFilters();
    });
}

function initializeFlightsStatusFilter() {
    const statusFilter = document.getElementById("flightsStatusFilter");
    if (!statusFilter) return;

    statusFilter.addEventListener("change", () => {
        applyFlightsFilters();
    });
}

function applyFlightsFilters() {
    if (!flightsData) return;

    const searchInput = document.getElementById("flightsSearch");
    const statusFilter = document.getElementById("flightsStatusFilter");
    
    const searchTerm = searchInput ? searchInput.value.toLowerCase().trim() : "";
    const selectedStatus = statusFilter ? statusFilter.value : "";

    // Start with all flights
    let filtered = flightsData;

    // Apply status filter
    if (selectedStatus) {
        filtered = filtered.filter(flight => flight.status === selectedStatus);
    }

    // Apply search filter
    if (searchTerm) {
        filtered = filtered.filter(flight => {
            const route = `${flight.routeFrom} ${flight.routeTo}`.toLowerCase();
            return (
                flight.flightNumber.toLowerCase().includes(searchTerm) ||
                route.includes(searchTerm) ||
                flight.aircraftModel.toLowerCase().includes(searchTerm)
            );
        });
    }

    filteredFlightsData = filtered;
    renderFlightsTable(filtered);
}

function filterFlights(searchTerm) {
    // Keep old function for backward compatibility, but use new combined filter
    applyFlightsFilters();
}

/* ═══════════════════════════════════════════════════════════════
   FLIGHT DETAILS MODAL
   ═══════════════════════════════════════════════════════════════ */

function showFlightDetailsModal(flight) {
    console.log("[FLIGHT DEBUG] ========== DETAILS FLIGHT OBJECT ==========");
    console.log(JSON.stringify(flight, null, 2));
    console.log("[FLIGHT DEBUG] ============================================");
    
    const modal = document.getElementById("flightDetailsModal");
    if (!modal) return;

    // Helper to format duration
    const formatDurationDisplay = (minutes) => {
        if (!minutes) return '-';
        const hours = Math.floor(minutes / 60);
        const mins = minutes % 60;
        
        const parts = [];
        if (hours > 0) {
            const hourShort = window.translations?.duration_hour_short || 'h';
            parts.push(`${hours}${hourShort}`);
        }
        if (mins > 0) {
            const minuteShort = window.translations?.duration_minute_short || 'm';
            parts.push(`${mins}${minuteShort}`);
        }
        
        return parts.length > 0 ? parts.join(' ') : '-';
    };

    // Helper to format UTC offset
    const formatUtcOffset = (offset) => {
        if (offset === null || offset === undefined) return '';
        const sign = offset >= 0 ? '+' : '-';
        const absOffset = Math.abs(offset);
        return `UTC${sign}${absOffset}`;
    };

    // Helper to format time with timezone
    const formatTimeWithTimezone = (time, utcOffset, timeZoneId) => {
        if (!time) return '-';
        const offsetStr = formatUtcOffset(utcOffset);
        return offsetStr ? `${time} (${offsetStr})` : time;
    };

    // Determine trip type
    const isRoundTrip = flight.returnLeg !== null && flight.returnLeg !== undefined;
    const tripType = isRoundTrip ? 'roundtrip' : 'oneway';

    // Basic Information
    document.getElementById("modalFlightAirline").textContent = flight.airline || '-';
    document.getElementById("modalFlightNumber").textContent = flight.flightNumber || '-';
    document.getElementById("modalFlightAircraft").textContent = flight.aircraft || flight.aircraftModel || '-';
    
    const typeKey = `flights_type_${tripType}`;
    const typeText = (window.translations && window.translations[typeKey]) || tripType;
    document.getElementById("modalFlightTravelType").textContent = typeText;
    
    const routeFrom = flight.route?.from || flight.routeFrom || '';
    const routeTo = flight.route?.to || flight.routeTo || '';
    const arrow = isRoundTrip ? '↔' : '→';
    document.getElementById("modalFlightRoute").textContent = `${routeFrom} ${arrow} ${routeTo}`;
    
    const stopsText = flight.stops === 0 
        ? (window.translations?.flights_modal_stops_direct || 'Direct')
        : `${flight.stops}`;
    document.getElementById("modalFlightStops").textContent = stopsText;

    // Outbound Flight Details
    document.getElementById("modalOutboundDepartureAirport").textContent = routeFrom;
    document.getElementById("modalOutboundArrivalAirport").textContent = routeTo;
    
    // Format dates using the project's date formatting
    const depDate = flight.flightDate || flight.departureDate;
    document.getElementById("modalOutboundDepartureDate").textContent = depDate ? formatDisplayDate(depDate) : '-';
    
    const depTime = flight.schedule?.departureTime || flight.departureTime;
    document.getElementById("modalOutboundDepartureTime").textContent = 
        formatTimeWithTimezone(depTime, flight.departureUtcOffset, flight.departureTimeZoneId);
    
    const duration = flight.schedule?.durationMinutes || flight.durationMinutes;
    document.getElementById("modalOutboundDuration").textContent = formatDurationDisplay(duration);
    
    const arrDate = flight.arrivalDate;
    document.getElementById("modalOutboundArrivalDate").textContent = arrDate ? formatDisplayDate(arrDate) : '-';
    
    const arrTime = flight.schedule?.arrivalTime || flight.arrivalTime;
    document.getElementById("modalOutboundArrivalTime").textContent = 
        formatTimeWithTimezone(arrTime, flight.arrivalUtcOffset, flight.arrivalTimeZoneId);

    // Return Flight Details (show only if round-trip)
    const returnSection = document.getElementById("detailsReturnFlightSection");
    if (isRoundTrip && flight.returnLeg) {
        returnSection.style.display = "block";
        
        document.getElementById("modalReturnDepartureAirport").textContent = flight.returnLeg.from || routeTo;
        document.getElementById("modalReturnArrivalAirport").textContent = flight.returnLeg.to || routeFrom;
        
        const retDepDate = flight.returnLeg.flightDate;
        document.getElementById("modalReturnDepartureDate").textContent = retDepDate ? formatDisplayDate(retDepDate) : '-';
        
        document.getElementById("modalReturnDepartureTime").textContent = 
            formatTimeWithTimezone(flight.returnLeg.departureTime, flight.returnLeg.departureUtcOffset, flight.returnLeg.departureTimeZoneId);
        
        document.getElementById("modalReturnDuration").textContent = formatDurationDisplay(flight.returnLeg.durationMinutes);
        
        const retArrDate = flight.returnLeg.arrivalDate;
        document.getElementById("modalReturnArrivalDate").textContent = retArrDate ? formatDisplayDate(retArrDate) : '-';
        
        document.getElementById("modalReturnArrivalTime").textContent = 
            formatTimeWithTimezone(flight.returnLeg.arrivalTime, flight.returnLeg.arrivalUtcOffset, flight.returnLeg.arrivalTimeZoneId);
    } else {
        returnSection.style.display = "none";
    }

    // Capacity (no pricing here - already shown in table)
    document.getElementById("modalFlightTotalSeats").textContent = flight.totalSeats || '-';

    // Store flight reference for potential re-rendering
    modal.dataset.flightId = flight.id;

    // Show modal
    modal.style.display = "flex";

    // Apply translations to modal
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
}

// Helper function to update flight details modal if open
function updateFlightDetailsModalIfOpen() {
    const modal = document.getElementById("flightDetailsModal");
    if (!modal || modal.style.display !== "flex") return;
    
    const flightId = modal.dataset.flightId;
    if (!flightId || !flightsData) return;
    
    // Find the flight in current data
    const flight = flightsData.find(f => f.id == flightId);
    if (flight) {
        // Re-render modal content with new translations
        const durationText = formatDuration(flight.durationMinutes);
        document.getElementById("modalFlightDuration").textContent = durationText;
        
        // Apply translations to update all labels
        if (typeof applyLanguage === "function") {
            applyLanguage();
        }
    }
}

function closeFlightDetailsModal() {
    const modal = document.getElementById("flightDetailsModal");
    if (modal) {
        modal.style.display = "none";
    }
}

// Initialize modal close handlers
document.addEventListener("DOMContentLoaded", () => {
    const modal = document.getElementById("flightDetailsModal");
    const closeBtn = document.getElementById("closeFlightDetailsModal");
    const closeFooterBtn = document.getElementById("closeFlightDetailsModalBtn");

    if (closeBtn) {
        closeBtn.addEventListener("click", closeFlightDetailsModal);
    }

    if (closeFooterBtn) {
        closeFooterBtn.addEventListener("click", closeFlightDetailsModal);
    }

    // Close modal when clicking overlay
    if (modal) {
        modal.addEventListener("click", (e) => {
            if (e.target === modal) {
                closeFlightDetailsModal();
            }
        });
    }
});

/* ═══════════════════════════════════════════════════════════════
   UPDATE FLIGHT TYPE/STATUS TRANSLATIONS
   ═══════════════════════════════════════════════════════════════ */

function updateFlightTypeTranslations() {
    // Update all type spans with current language
    const typeElements = document.querySelectorAll(".flight-type");
    
    typeElements.forEach(typeElement => {
        const originalType = typeElement.getAttribute("data-original-type");
        if (originalType) {
            const typeKey = `flights_type_${originalType.toLowerCase()}`;
            if (window.translations && window.translations[typeKey]) {
                typeElement.textContent = window.translations[typeKey];
            }
        }
    });
}

function updateFlightStatusTranslations() {
    // Update all status badges with current language
    const statusElements = document.querySelectorAll(".flight-status");
    
    statusElements.forEach(statusElement => {
        const classList = Array.from(statusElement.classList);
        const statusClass = classList.find(cls => cls.startsWith("status-"));
        
        if (statusClass) {
            const status = statusClass.replace("status-", "");
            const statusKey = `flights_status_${status}`;
            if (window.translations && window.translations[statusKey]) {
                statusElement.textContent = window.translations[statusKey];
            }
        }
    });
}

/* ═══════════════════════════════════════════════════════════════
   HELPER FUNCTION FOR DATE FORMATTING
   ═══════════════════════════════════════════════════════════════ */

function formatDisplayDate(dateString) {
    if (!dateString) return "-";
    // Input format: "yyyy-MM-dd"
    // Output format: "DD/MM/YYYY"
    const parts = dateString.split("-");
    if (parts.length === 3) {
        return `${parts[2]}/${parts[1]}/${parts[0]}`;
    }
    return dateString;
}

/* ═══════════════════════════════════════════════════════════════
   DELETE FLIGHT
   ═══════════════════════════════════════════════════════════════ */

let pendingFlightDeletion = null; // Store flight info for modal confirmation
let pendingFlightCancellation = null; // Store flight info for cancel confirmation

function confirmCancelFlight(flight) {
    console.log("[CANCEL FLIGHT DEBUG] BUTTON CLICKED");
    console.log("[CANCEL FLIGHT DEBUG] FLIGHT ID:", flight.id);
    console.log("[CANCEL FLIGHT DEBUG] FLIGHT NUMBER:", flight.flightNumber);
    console.log("[CANCEL FLIGHT DEBUG] STATUS:", flight.status);
    
    // Store flight info for later use
    pendingFlightCancellation = {
        id: flight.id,
        flightNumber: flight.flightNumber
    };
    
    // Set modal message
    const modal = document.getElementById('flightCancelConfirmModal');
    const messageElement = document.getElementById('flightCancelConfirmMessage');
    
    // Debug: Check if modal exists
    if (!modal) {
        console.error("[CANCEL FLIGHT DEBUG] MODAL NOT FOUND IN DOM!");
        return;
    }
    
    if (!messageElement) {
        console.error("[CANCEL FLIGHT DEBUG] MESSAGE ELEMENT NOT FOUND IN DOM!");
        return;
    }
    
    // CRITICAL: Ensure modal is at body level before showing
    if (modal.parentElement !== document.body) {
        console.warn("[CANCEL FLIGHT DEBUG] MODAL NOT AT BODY LEVEL - Moving it now");
        document.body.appendChild(modal);
    }
    
    const confirmMessage = window.translations?.flights_cancel_confirm || 
        `${flight.flightNumber} nömrəli uçuşu ləğv etmək istəyirsiniz?`;
    
    messageElement.textContent = confirmMessage;
    
    console.log("[CANCEL FLIGHT DEBUG] CONFIRMATION SHOWN");
    
    // Show modal
    modal.style.display = 'flex';
    modal.style.position = 'fixed';
    modal.style.top = '0';
    modal.style.left = '0';
    modal.style.right = '0';
    modal.style.bottom = '0';
    modal.style.width = '100vw';
    modal.style.height = '100vh';
    modal.style.zIndex = '100000';
    modal.style.alignItems = 'center';
    modal.style.justifyContent = 'center';
    modal.style.visibility = 'visible';
    modal.style.opacity = '1';
    
    // Apply translations to modal
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
}

function confirmDeleteFlight(flight) {
    console.log("[DELETE FLIGHT DEBUG] BUTTON CLICKED");
    console.log("[DELETE FLIGHT DEBUG] FLIGHT ID:", flight.id);
    console.log("[DELETE FLIGHT DEBUG] FLIGHT NUMBER:", flight.flightNumber);
    console.log("[DELETE FLIGHT DEBUG] STATUS:", flight.status);
    
    // Store flight info for later use
    pendingFlightDeletion = {
        id: flight.id,
        flightNumber: flight.flightNumber
    };
    
    // Set modal message
    const modal = document.getElementById('flightDeleteConfirmModal');
    const messageElement = document.getElementById('flightDeleteConfirmMessage');
    
    // Debug: Check if modal exists
    if (!modal) {
        console.error("[DELETE FLIGHT DEBUG] MODAL NOT FOUND IN DOM!");
        return;
    }
    
    if (!messageElement) {
        console.error("[DELETE FLIGHT DEBUG] MESSAGE ELEMENT NOT FOUND IN DOM!");
        return;
    }
    
    // CRITICAL: Ensure modal is at body level before showing
    if (modal.parentElement !== document.body) {
        console.warn("[DELETE FLIGHT DEBUG] MODAL NOT AT BODY LEVEL - Moving it now");
        console.log("[DELETE FLIGHT DEBUG] Current parent:", modal.parentElement?.tagName);
        document.body.appendChild(modal);
        console.log("[DELETE FLIGHT DEBUG] New parent:", modal.parentElement?.tagName);
    }
    
    const confirmMessage = window.translations?.flights_delete_confirm || 
        `${flight.flightNumber} nömrəli uçuşu silməyə əminsiniz? Bütün bağlı rezervasyonlar rezervasyon siyasətinə uyğun şəkildə idarə ediləcəkdir.`;
    
    messageElement.textContent = confirmMessage;
    
    console.log("[DELETE FLIGHT DEBUG] CONFIRMATION SHOWN");
    console.log("[DELETE FLIGHT DEBUG] MODAL ELEMENT:", modal);
    console.log("[DELETE FLIGHT DEBUG] MODAL PARENT:", modal?.parentElement?.tagName);
    console.log("[DELETE FLIGHT DEBUG] IS BODY CHILD:", modal.parentElement === document.body);
    console.log("[DELETE FLIGHT DEBUG] MODAL INITIAL DISPLAY:", modal.style.display);
    
    // Show modal
    modal.style.display = 'flex';
    modal.style.position = 'fixed';
    modal.style.top = '0';
    modal.style.left = '0';
    modal.style.right = '0';
    modal.style.bottom = '0';
    modal.style.width = '100vw';
    modal.style.height = '100vh';
    modal.style.zIndex = '100000';
    modal.style.alignItems = 'center';
    modal.style.justifyContent = 'center';
    modal.style.visibility = 'visible';
    modal.style.opacity = '1';
    console.log("[DELETE FLIGHT DEBUG] MODAL AFTER SETTING FLEX:", modal.style.display);
    
    // Debug: Check actual visual state after display change
    setTimeout(() => {
        console.log("[DELETE FLIGHT DEBUG] MODAL COMPUTED DISPLAY:", getComputedStyle(modal).display);
        console.log("[DELETE FLIGHT DEBUG] MODAL VISUAL:", {
            position: getComputedStyle(modal).position,
            visibility: getComputedStyle(modal).visibility,
            opacity: getComputedStyle(modal).opacity,
            zIndex: getComputedStyle(modal).zIndex,
            width: modal.getBoundingClientRect().width,
            height: modal.getBoundingClientRect().height,
            top: modal.getBoundingClientRect().top,
            left: modal.getBoundingClientRect().left
        });
        
        const content = modal.querySelector('.confirmation-modal-content');
        console.log("[DELETE FLIGHT DEBUG] MODAL CONTENT:", content);
        if (content) {
            console.log("[DELETE FLIGHT DEBUG] CONTENT HTML:", content.innerHTML);
            console.log("[DELETE FLIGHT DEBUG] CONTENT CHILDREN:", content.children.length);
            console.log("[DELETE FLIGHT DEBUG] CONTENT GEOMETRY:", 
                content.getBoundingClientRect()
            );
            console.log("[DELETE FLIGHT DEBUG] CONTENT DISPLAY:",
                getComputedStyle(content).display
            );
        }
    }, 100);
    
    // Apply translations to modal
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
}

// Initialize modal event listeners
document.addEventListener('DOMContentLoaded', () => {
    // ═══ ENSURE FLIGHT DELETE MODAL IS AT BODY LEVEL ═══
    const flightDeleteModal = document.getElementById('flightDeleteConfirmModal');
    if (flightDeleteModal && flightDeleteModal.parentElement !== document.body) {
        console.warn('[FLIGHT DELETE MODAL] Moving to body level from:', flightDeleteModal.parentElement);
        document.body.appendChild(flightDeleteModal);
    }
    if (flightDeleteModal) {
        console.log('[FLIGHT DELETE MODAL] Parent element:', flightDeleteModal.parentElement?.tagName);
        console.log('[FLIGHT DELETE MODAL] Is body child:', flightDeleteModal.parentElement === document.body);
    }
    
    // ═══ ENSURE BOOKING CANCEL MODAL IS AT BODY LEVEL ═══
    const bookingCancelModal = document.getElementById('bookingDeleteConfirmModal');
    if (bookingCancelModal) {
        console.log('[BOOKING CANCEL MODAL] Initial parent:', bookingCancelModal.parentElement?.tagName, bookingCancelModal.parentElement?.id);
        if (bookingCancelModal.parentElement !== document.body) {
            console.warn('[BOOKING CANCEL MODAL] Moving to body level from:', bookingCancelModal.parentElement);
            document.body.appendChild(bookingCancelModal);
            console.log('[BOOKING CANCEL MODAL] Moved to body level');
        }
        console.log('[BOOKING CANCEL MODAL] Final parent:', bookingCancelModal.parentElement?.tagName);
        console.log('[BOOKING CANCEL MODAL] Is body child:', bookingCancelModal.parentElement === document.body);
    } else {
        console.error('[BOOKING CANCEL MODAL] Modal element not found in DOM!');
    }
    
    // ═══ ENSURE BOOKING DELETE MODAL IS AT BODY LEVEL ═══
    const bookingDeleteModal = document.getElementById('bookingPhysicalDeleteConfirmModal');
    if (bookingDeleteModal) {
        console.log('[BOOKING DELETE MODAL] Initial parent:', bookingDeleteModal.parentElement?.tagName, bookingDeleteModal.parentElement?.id);
        if (bookingDeleteModal.parentElement !== document.body) {
            console.warn('[BOOKING DELETE MODAL] Moving to body level from:', bookingDeleteModal.parentElement);
            document.body.appendChild(bookingDeleteModal);
            console.log('[BOOKING DELETE MODAL] Moved to body level');
        }
        console.log('[BOOKING DELETE MODAL] Final parent:', bookingDeleteModal.parentElement?.tagName);
        console.log('[BOOKING DELETE MODAL] Is body child:', bookingDeleteModal.parentElement === document.body);
    } else {
        console.error('[BOOKING DELETE MODAL] Modal element not found in DOM!');
    }
    
    // ═══ Flight Delete Modal ═══
    const flightModal = document.getElementById('flightDeleteConfirmModal');
    const flightOverlay = flightModal?.querySelector('.confirmation-modal-overlay');
    const flightCancelBtn = document.getElementById('flightDeleteCancelBtn');
    const flightConfirmBtn = document.getElementById('flightDeleteConfirmBtn');
    
    if (flightCancelBtn) {
        flightCancelBtn.addEventListener('click', () => {
            flightModal.style.display = 'none';
            pendingFlightDeletion = null;
        });
    }
    
    if (flightOverlay) {
        flightOverlay.addEventListener('click', () => {
            flightModal.style.display = 'none';
            pendingFlightDeletion = null;
        });
    }
    
    if (flightConfirmBtn) {
        flightConfirmBtn.addEventListener('click', () => {
            if (pendingFlightDeletion) {
                flightModal.style.display = 'none';
                handleDeleteFlight(pendingFlightDeletion.id, pendingFlightDeletion.flightNumber);
                pendingFlightDeletion = null;
            }
        });
    }

    // ═══ Flight Cancel Modal ═══
    const flightCancelModal = document.getElementById('flightCancelConfirmModal');
    const flightCancelOverlay = flightCancelModal?.querySelector('.confirmation-modal-overlay');
    const flightCancelCancelBtn = document.getElementById('flightCancelCancelBtn');
    const flightCancelConfirmBtn = document.getElementById('flightCancelConfirmBtn');
    
    if (flightCancelCancelBtn) {
        flightCancelCancelBtn.addEventListener('click', () => {
            flightCancelModal.style.display = 'none';
            pendingFlightCancellation = null;
        });
    }
    
    if (flightCancelOverlay) {
        flightCancelOverlay.addEventListener('click', () => {
            flightCancelModal.style.display = 'none';
            pendingFlightCancellation = null;
        });
    }
    
    if (flightCancelConfirmBtn) {
        flightCancelConfirmBtn.addEventListener('click', () => {
            if (pendingFlightCancellation) {
                flightCancelModal.style.display = 'none';
                handleCancelFlight(pendingFlightCancellation.id, pendingFlightCancellation.flightNumber);
                pendingFlightCancellation = null;
            }
        });
    }

    // ═══ Booking Delete Modal ═══
    const bookingModal = document.getElementById('bookingDeleteConfirmModal');
    const bookingOverlay = bookingModal?.querySelector('.confirmation-modal-overlay');
    const bookingCancelBtn = document.getElementById('bookingDeleteCancelBtn');
    const bookingConfirmBtn = document.getElementById('bookingDeleteConfirmBtn');
    
    console.log(`[ADMIN RESERVATIONS][CANCEL] Modal setup - Modal found: ${bookingModal ? 'YES' : 'NO'}`);
    console.log(`[ADMIN RESERVATIONS][CANCEL] Modal setup - Cancel button found: ${bookingCancelBtn ? 'YES' : 'NO'}`);
    console.log(`[ADMIN RESERVATIONS][CANCEL] Modal setup - Confirm button found: ${bookingConfirmBtn ? 'YES' : 'NO'}`);
    
    if (bookingCancelBtn) {
        bookingCancelBtn.addEventListener('click', () => {
            console.log(`[ADMIN RESERVATIONS][CANCEL] Cancel button clicked - closing modal`);
            bookingModal.style.display = 'none';
            pendingBookingCancellation = null;
        });
    }
    
    if (bookingOverlay) {
        bookingOverlay.addEventListener('click', () => {
            console.log(`[ADMIN RESERVATIONS][CANCEL] Overlay clicked - closing modal`);
            bookingModal.style.display = 'none';
            pendingBookingCancellation = null;
        });
    }
    
    if (bookingConfirmBtn) {
        bookingConfirmBtn.addEventListener('click', () => {
            console.log(`[ADMIN RESERVATIONS][CANCEL] Confirm button clicked`);
            if (pendingBookingCancellation) {
                console.log(`[ADMIN RESERVATIONS][CANCEL] Pending cancellation found: ${pendingBookingCancellation.bookingReference}`);
                bookingModal.style.display = 'none';
                handleDeleteBooking(pendingBookingCancellation.bookingReference);
                pendingBookingCancellation = null;
            } else {
                console.warn(`[ADMIN RESERVATIONS][CANCEL] No pending cancellation found!`);
            }
        });
    }

    // ═══ Physical Delete Booking Modal ═══
    const physicalDeleteModal = document.getElementById('bookingPhysicalDeleteConfirmModal');
    const physicalDeleteOverlay = physicalDeleteModal?.querySelector('.confirmation-modal-overlay');
    const physicalDeleteCancelBtn = document.getElementById('bookingPhysicalDeleteCancelBtn');
    const physicalDeleteConfirmBtn = document.getElementById('bookingPhysicalDeleteConfirmBtn');
    
    console.log(`[ADMIN RESERVATIONS][DELETE] Modal setup - Modal found: ${physicalDeleteModal ? 'YES' : 'NO'}`);
    console.log(`[ADMIN RESERVATIONS][DELETE] Modal setup - Cancel button found: ${physicalDeleteCancelBtn ? 'YES' : 'NO'}`);
    console.log(`[ADMIN RESERVATIONS][DELETE] Modal setup - Confirm button found: ${physicalDeleteConfirmBtn ? 'YES' : 'NO'}`);
    
    if (physicalDeleteCancelBtn) {
        physicalDeleteCancelBtn.addEventListener('click', () => {
            console.log(`[ADMIN RESERVATIONS][DELETE] Cancel button clicked - closing modal`);
            physicalDeleteModal.style.display = 'none';
            pendingBookingPhysicalDeletion = null;
        });
    }
    
    if (physicalDeleteOverlay) {
        physicalDeleteOverlay.addEventListener('click', () => {
            console.log(`[ADMIN RESERVATIONS][DELETE] Overlay clicked - closing modal`);
            physicalDeleteModal.style.display = 'none';
            pendingBookingPhysicalDeletion = null;
        });
    }
    
    if (physicalDeleteConfirmBtn) {
        physicalDeleteConfirmBtn.addEventListener('click', () => {
            console.log(`[ADMIN RESERVATIONS][DELETE] Confirm button clicked`);
            if (pendingBookingPhysicalDeletion) {
                console.log(`[ADMIN RESERVATIONS][DELETE] Pending deletion found: ${pendingBookingPhysicalDeletion.bookingReference}`);
                physicalDeleteModal.style.display = 'none';
                handlePhysicalDeleteBooking(pendingBookingPhysicalDeletion.bookingReference);
                pendingBookingPhysicalDeletion = null;
            } else {
                console.warn(`[ADMIN RESERVATIONS][DELETE] No pending deletion found!`);
            }
        });
    }

    // ═══ Aircraft Delete Modal ═══
    const aircraftModal = document.getElementById('aircraftDeleteConfirmModal');
    const aircraftOverlay = aircraftModal?.querySelector('.confirmation-modal-overlay');
    const aircraftCancelBtn = document.getElementById('aircraftDeleteCancelBtn');
    const aircraftConfirmBtn = document.getElementById('aircraftDeleteConfirmBtn');
    
    if (aircraftCancelBtn) {
        aircraftCancelBtn.addEventListener('click', () => {
            aircraftModal.style.display = 'none';
            pendingAircraftDeletion = null;
        });
    }
    
    if (aircraftOverlay) {
        aircraftOverlay.addEventListener('click', () => {
            aircraftModal.style.display = 'none';
            pendingAircraftDeletion = null;
        });
    }
    
    if (aircraftConfirmBtn) {
        aircraftConfirmBtn.addEventListener('click', () => {
            if (pendingAircraftDeletion) {
                aircraftModal.style.display = 'none';
                deleteAircraft(pendingAircraftDeletion.id, pendingAircraftDeletion.model);
                pendingAircraftDeletion = null;
            }
        });
    }
});

async function handleCancelFlight(flightId, flightNumber) {
    console.log("[CANCEL FLIGHT DEBUG] CANCEL REQUEST");
    console.log("[CANCEL FLIGHT DEBUG] Flight ID:", flightId);
    
    try {
        // Use the existing DELETE endpoint which does soft delete (sets status to Cancelled)
        const response = await apiFetch(`/flights/${flightId}`, {
            method: "DELETE",
        });

        console.log("[CANCEL FLIGHT DEBUG] CANCEL RESPONSE");
        console.log("[CANCEL FLIGHT DEBUG] Response OK:", response?.ok);
        console.log("[CANCEL FLIGHT DEBUG] Response Status:", response?.status);

        if (!response || !response.ok) {
            const errorData = await response?.json().catch(() => ({ message: "Unknown error" }));
            console.log("[CANCEL FLIGHT DEBUG] ERROR DATA:", errorData);
            
            const errorMessage = window.translations?.flights_cancel_error || 
                `Failed to cancel flight: ${errorData.message}`;
            showToast(errorMessage, 'error', 4000);
            return;
        }

        // Success - show toast
        const successMessage = window.translations?.flights_cancel_success || 
            `Flight ${flightNumber} has been cancelled successfully.`;
        showToast(successMessage, 'success', 3000);

        // Update flight status in table without full reload - find and update the row
        updateFlightStatusInTable(flightId, "Cancelled");
        
        // Also update cached data
        if (flightsData) {
            const flight = flightsData.find(f => f.id === flightId);
            if (flight) flight.status = "Cancelled";
        }
        if (filteredFlightsData) {
            const flight = filteredFlightsData.find(f => f.id === flightId);
            if (flight) flight.status = "Cancelled";
        }
        
        console.log("[CANCEL FLIGHT DEBUG] Flight status updated to Cancelled in UI and cache");
    } catch (error) {
        console.error("[CANCEL FLIGHT DEBUG] EXCEPTION:", error);
        const errorMessage = window.translations?.flights_cancel_error || 
            "An error occurred while cancelling the flight.";
        showToast(errorMessage, 'error', 4000);
    }
}

async function handleDeleteFlight(flightId, flightNumber) {
    console.log("[DELETE FLIGHT DEBUG] DELETE REQUEST");
    console.log("[DELETE FLIGHT DEBUG] Flight ID:", flightId);
    
    try {
        // Use hard delete endpoint for cancelled flights
        const response = await apiFetch(`/flights/${flightId}/hard`, {
            method: "DELETE",
        });

        console.log("[DELETE FLIGHT DEBUG] DELETE RESPONSE");
        console.log("[DELETE FLIGHT DEBUG] Response OK:", response?.ok);
        console.log("[DELETE FLIGHT DEBUG] Response Status:", response?.status);

        if (!response || !response.ok) {
            const errorData = await response?.json().catch(() => ({ message: "Unknown error" }));
            console.log("[DELETE FLIGHT DEBUG] ERROR DATA:", errorData);
            
            const errorMessage = window.translations?.flights_delete_error || 
                `Failed to delete flight: ${errorData.message}`;
            showToast(errorMessage, 'error', 4000);
            return;
        }

        // Success - show toast
        const successMessage = window.translations?.flights_delete_success || 
            `Flight ${flightNumber} has been deleted successfully.`;
        showToast(successMessage, 'success', 3000);

        // Remove the row from the table immediately without reloading
        removeFlightFromTable(flightId);
        
        // Also remove from cached data
        if (flightsData) {
            flightsData = flightsData.filter(f => f.id !== flightId);
        }
        if (filteredFlightsData) {
            filteredFlightsData = filteredFlightsData.filter(f => f.id !== flightId);
        }
        
        console.log("[DELETE FLIGHT DEBUG] Flight removed from UI and cache");
    } catch (error) {
        console.error("[DELETE FLIGHT DEBUG] EXCEPTION:", error);
        const errorMessage = window.translations?.flights_delete_error || 
            "An error occurred while deleting the flight.";
        showToast(errorMessage, 'error', 4000);
    }
}

/**
 * Update flight status in the table without full reload
 * @param {number} flightId - The flight ID to update
 * @param {string} newStatus - The new status to set
 */
function updateFlightStatusInTable(flightId, newStatus) {
    const tbody = document.getElementById("flightsTableBody");
    if (!tbody) return;
    
    // Find and update the row - match by flight ID stored in cached data
    const rows = tbody.querySelectorAll('tr');
    rows.forEach((row, index) => {
        // Check if this row corresponds to the flight by comparing index with cached data
        const currentFilteredData = filteredFlightsData || flightsData;
        if (currentFilteredData && currentFilteredData[index] && currentFilteredData[index].id === flightId) {
            // Find status cell (it's the 7th column: #, Flight, Route, Type, Aircraft, Prices, Status)
            const statusCell = row.querySelector('td:nth-child(7)');
            if (statusCell) {
                const statusSpan = statusCell.querySelector('.flight-status');
                if (statusSpan) {
                    // Update status text with localized version
                    const statusKey = `flights_status_${newStatus.toLowerCase()}`;
                    const statusText = (window.translations && window.translations[statusKey]) || newStatus;
                    statusSpan.textContent = statusText;
                    
                    // Remove old status classes and add new one
                    statusSpan.className = 'flight-status';
                    statusSpan.classList.add(`status-${newStatus.toLowerCase()}`);
                }
            }
            
            // Update Cancel and Delete button states based on new status
            const cancelCell = row.querySelector('td:nth-child(8)'); // Cancel button cell
            const deleteCell = row.querySelector('td:nth-child(9)'); // Delete button cell
            
            if (cancelCell) {
                const cancelBtn = cancelCell.querySelector('.flight-cancel-btn');
                if (cancelBtn) {
                    if (newStatus === "Scheduled") {
                        cancelBtn.disabled = false;
                        cancelBtn.style.opacity = "1";
                        cancelBtn.style.cursor = "pointer";
                    } else {
                        cancelBtn.disabled = true;
                        cancelBtn.style.opacity = "0.5";
                        cancelBtn.style.cursor = "not-allowed";
                    }
                }
            }
            
            if (deleteCell) {
                const deleteBtn = deleteCell.querySelector('.flight-delete-btn');
                if (deleteBtn) {
                    // Remove old event listeners by cloning the button
                    const newDeleteBtn = deleteBtn.cloneNode(true);
                    deleteBtn.parentNode.replaceChild(newDeleteBtn, deleteBtn);
                    
                    if (newStatus === "Cancelled") {
                        // Cancelled flights can be deleted (hard delete)
                        newDeleteBtn.disabled = false;
                        newDeleteBtn.style.opacity = "1";
                        newDeleteBtn.style.cursor = "pointer";
                        newDeleteBtn.addEventListener("click", () => {
                            const flight = currentFilteredData[index];
                            if (flight) confirmDeleteFlight(flight);
                        });
                    } else {
                        // All other statuses: disabled
                        newDeleteBtn.disabled = true;
                        newDeleteBtn.style.opacity = "0.5";
                        newDeleteBtn.style.cursor = "not-allowed";
                        newDeleteBtn.addEventListener("click", () => {
                            const message = window.translations?.flights_delete_use_cancel || "Planlaşdırılan uçuşlar üçün 'Ləğv et' istifadə edin.";
                            showToast(message, "error");
                        });
                    }
                }
            }
        }
    });
}

/**
 * Removes a flight row from the table by flight ID
 * @param {number} flightId - The flight ID to remove
 */
function removeFlightFromTable(flightId) {
    const tbody = document.getElementById("flightsTableBody");
    if (!tbody) return;
    
    // Find and remove the row - match by flight ID stored in a data attribute or by checking flight data
    const rows = tbody.querySelectorAll('tr');
    rows.forEach((row, index) => {
        // Check if this row corresponds to the deleted flight by comparing index with cached data
        const currentFilteredData = filteredFlightsData || flightsData;
        if (currentFilteredData && currentFilteredData[index] && currentFilteredData[index].id === flightId) {
            // Add fade-out animation
            row.style.transition = 'opacity 0.3s ease-out';
            row.style.opacity = '0';
            
            // Remove after animation
            setTimeout(() => {
                row.remove();
                
                // Renumber remaining rows
                renumberFlightsTable();
                
                // Check if table is empty
                if (tbody.querySelectorAll('tr').length === 0) {
                    showFlightsState("no-results");
                }
            }, 300);
        }
    });
}

/**
 * Renumbers the flights table rows after deletion
 */
function renumberFlightsTable() {
    const tbody = document.getElementById("flightsTableBody");
    if (!tbody) return;
    
    const rows = tbody.querySelectorAll('tr');
    rows.forEach((row, index) => {
        const numberCell = row.querySelector('td:first-child');
        if (numberCell) {
            numberCell.textContent = index + 1;
        }
    });
}

/* ═══════════════════════════════════════════════════════════════
   AIRCRAFTS DATA
   ═══════════════════════════════════════════════════════════════ */

let aircraftsData = null;
let filteredAircraftsData = null;

async function loadAircraftsData() {
    // If already loaded, just render
    if (aircraftsData) {
        renderAircraftsTable(aircraftsData);
        return;
    }

    // Show loading state
    showAircraftsState("loading");

    try {
        const response = await apiFetch("/aircrafts");
        
        if (!response || !response.ok) {
            console.error("Failed to load aircrafts:", response?.status);
            showAircraftsState("error");
            return;
        }

        const rawData = await response.json();
        
        // DEBUG: Check if response is wrapped
        console.log('[AIRCRAFT DEBUG] RAW API RESPONSE:', rawData);
        console.log('[AIRCRAFT DEBUG] Response type:', typeof rawData);
        console.log('[AIRCRAFT DEBUG] Is array?:', Array.isArray(rawData));
        console.log('[AIRCRAFT DEBUG] Has data property?:', rawData?.data !== undefined);
        console.log('[AIRCRAFT DEBUG] First item (direct):', rawData?.[0]);
        console.log('[AIRCRAFT DEBUG] First item (via data):', rawData?.data?.[0]);
        
        // Extract aircraft array from response
        aircraftsData = Array.isArray(rawData) ? rawData : (rawData?.data || rawData);
        filteredAircraftsData = aircraftsData;
        
        // DEBUG: Log API response to find correct property names
        console.log('[AIRCRAFT DEBUG] API RESPONSE - Full data:', aircraftsData);
        if (aircraftsData && aircraftsData.length > 0) {
            console.log('[AIRCRAFT DEBUG] First aircraft object:', aircraftsData[0]);
            console.log('[AIRCRAFT DEBUG] Available properties:', Object.keys(aircraftsData[0]));
        }
        
        if (!aircraftsData || aircraftsData.length === 0) {
            showAircraftsState("no-data");
            return;
        }

        renderAircraftsTable(aircraftsData);
        initializeAircraftsSearch();
        
    } catch (error) {
        console.error("Failed to load aircrafts:", error);
        showAircraftsState("error");
    }
}

function showAircraftsState(state) {
    const loading = document.getElementById("aircraftsLoading");
    const error = document.getElementById("aircraftsError");
    const noData = document.getElementById("aircraftsNoData");
    const noResults = document.getElementById("aircraftsNoResults");
    const table = document.getElementById("aircraftsTableContainer");

    // Hide all
    if (loading) loading.style.display = "none";
    if (error) error.style.display = "none";
    if (noData) noData.style.display = "none";
    if (noResults) noResults.style.display = "none";
    if (table) table.style.display = "none";

    // Show requested state
    switch (state) {
        case "loading":
            if (loading) loading.style.display = "block";
            break;
        case "error":
            if (error) error.style.display = "block";
            break;
        case "no-data":
            if (noData) noData.style.display = "block";
            break;
        case "no-results":
            if (noResults) noResults.style.display = "block";
            break;
        case "table":
            if (table) table.style.display = "block";
            break;
    }
}

function renderAircraftsTable(aircrafts) {
    const tbody = document.getElementById("aircraftsTableBody");
    if (!tbody) return;

    // Clear existing rows
    tbody.innerHTML = "";

    if (!aircrafts || aircrafts.length === 0) {
        showAircraftsState("no-results");
        return;
    }

    // Render each aircraft
    aircrafts.forEach((aircraft, index) => {
        const row = document.createElement("tr");
        
        // Calculate total capacity from cabins
        let totalCapacity = 0;
        if (aircraft.cabins && Array.isArray(aircraft.cabins)) {
            aircraft.cabins.forEach(cabin => {
                if (cabin.rows && cabin.seatLetters && Array.isArray(cabin.seatLetters)) {
                    totalCapacity += cabin.rows * cabin.seatLetters.length;
                }
            });
        }
        
        // Row number
        const numberCell = document.createElement("td");
        numberCell.textContent = index + 1;
        row.appendChild(numberCell);

        // Aircraft model
        const modelCell = document.createElement("td");
        const modelSpan = document.createElement("span");
        modelSpan.className = "aircraft-model";
        modelSpan.textContent = aircraft.model;
        modelCell.appendChild(modelSpan);
        row.appendChild(modelCell);

        // Capacity (calculated from cabins)
        const capacityCell = document.createElement("td");
        const capacitySpan = document.createElement("span");
        capacitySpan.className = "aircraft-capacity";
        capacitySpan.textContent = totalCapacity;
        capacityCell.appendChild(capacitySpan);
        row.appendChild(capacityCell);

        // Total Flights count (use backend flightCount property)
        const totalFlightsCell = document.createElement("td");
        const totalFlightsSpan = document.createElement("span");
        totalFlightsSpan.className = "aircraft-total-flights-count";
        totalFlightsSpan.textContent = aircraft.flightCount || 0;
        totalFlightsCell.appendChild(totalFlightsSpan);
        row.appendChild(totalFlightsCell);

        // Planned Flights count (use backend plannedFlightCount property)
        const plannedFlightsCell = document.createElement("td");
        const plannedFlightsSpan = document.createElement("span");
        plannedFlightsSpan.className = "aircraft-planned-flights-count";
        plannedFlightsSpan.textContent = aircraft.plannedFlightCount || 0;
        plannedFlightsCell.appendChild(plannedFlightsSpan);
        row.appendChild(plannedFlightsCell);

        // In-progress Flights count
        const inProgressFlightsCell = document.createElement("td");
        const inProgressFlightsSpan = document.createElement("span");
        inProgressFlightsSpan.className = "aircraft-inprogress-flights-count";
        inProgressFlightsSpan.textContent = aircraft.inProgressFlightCount || 0;
        inProgressFlightsCell.appendChild(inProgressFlightsSpan);
        row.appendChild(inProgressFlightsCell);

        // Status column - based on planned and in-progress flight counts
        const statusCell = document.createElement("td");
        const statusSpan = document.createElement("span");
        const hasPlannedFlights = aircraft.plannedFlightCount && aircraft.plannedFlightCount > 0;
        const hasInProgressFlights = aircraft.inProgressFlightCount && aircraft.inProgressFlightCount > 0;
        const isActive = hasPlannedFlights || hasInProgressFlights;
        
        statusSpan.className = isActive ? "status-badge status-active" : "status-badge status-inactive";
        const statusText = isActive ? 
            (window.translations && window.translations.aircrafts_status_active) || "Active" :
            (window.translations && window.translations.aircrafts_status_inactive) || "Inactive";
        statusSpan.textContent = statusText;
        statusSpan.setAttribute("data-lang", isActive ? "aircrafts_status_active" : "aircrafts_status_inactive");
        statusCell.appendChild(statusSpan);
        row.appendChild(statusCell);

        // Details button
        const detailsCell = document.createElement("td");
        const detailsBtn = document.createElement("button");
        detailsBtn.className = "aircraft-details-btn";
        detailsBtn.setAttribute("data-lang", "aircrafts_table_details");
        const detailsText = (window.translations && window.translations.aircrafts_table_details) || "Details";
        detailsBtn.textContent = detailsText;
        detailsBtn.addEventListener("click", () => showAircraftDetailsModal(aircraft));
        detailsCell.appendChild(detailsBtn);
        row.appendChild(detailsCell);

        // Edit button
        const editCell = document.createElement("td");
        const editBtn = document.createElement("button");
        editBtn.className = "aircraft-edit-btn";
        editBtn.setAttribute("data-lang", "aircrafts_table_edit");
        const editText = (window.translations && window.translations.aircrafts_table_edit) || "Edit";
        editBtn.textContent = editText;
        
        // Check if aircraft has planned or in-progress flights - if so, block editing
        editBtn.addEventListener("click", () => {
            const hasPlannedFlights = aircraft.plannedFlightCount && aircraft.plannedFlightCount > 0;
            const hasInProgressFlights = aircraft.inProgressFlightCount && aircraft.inProgressFlightCount > 0;
            
            if (hasPlannedFlights || hasInProgressFlights) {
                // Show toast - do NOT open modal
                const toastMessage = (window.translations && window.translations.aircrafts_delete_in_use) || 
                    "An aircraft with a planned or in-progress flight cannot be edited or deleted.";
                showToast(toastMessage, "error");
            } else {
                // No planned/in-progress flights - allow editing
                openEditAircraftModal(aircraft);
            }
        });
        
        editCell.appendChild(editBtn);
        row.appendChild(editCell);

        // Delete button
        const deleteCell = document.createElement("td");
        const deleteBtn = document.createElement("button");
        deleteBtn.className = "aircraft-delete-btn";
        deleteBtn.setAttribute("data-lang", "aircrafts_table_delete");
        const deleteText = (window.translations && window.translations.aircrafts_table_delete) || "Delete";
        deleteBtn.textContent = deleteText;
        
        // Use the confirmDeleteAircraft function directly
        deleteBtn.addEventListener("click", () => {
            confirmDeleteAircraft(aircraft);
        });
        
        deleteCell.appendChild(deleteBtn);
        row.appendChild(deleteCell);

        tbody.appendChild(row);
    });

    // Show table
    showAircraftsState("table");

    // Apply translations
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
}

/* ═══════════════════════════════════════════════════════════════
   AIRCRAFTS SEARCH
   ═══════════════════════════════════════════════════════════════ */

function initializeAircraftsSearch() {
    const searchInput = document.getElementById("aircraftsSearch");
    const statusFilter = document.getElementById("aircraftsStatusFilter");
    
    if (searchInput) {
        searchInput.addEventListener("input", (e) => {
            filterAircrafts();
        });
    }
    
    if (statusFilter) {
        statusFilter.addEventListener("change", (e) => {
            filterAircrafts();
        });
    }
}

function filterAircrafts() {
    if (!aircraftsData) return;

    const searchInput = document.getElementById("aircraftsSearch");
    const statusFilter = document.getElementById("aircraftsStatusFilter");
    
    const searchTerm = searchInput ? searchInput.value.toLowerCase().trim() : "";
    const statusValue = statusFilter ? statusFilter.value : "all";

    // Apply both filters
    filteredAircraftsData = aircraftsData.filter(aircraft => {
        // Status filter
        let statusMatch = true;
        if (statusValue === "active") {
            // Active: has planned or in-progress flights
            const plannedCount = aircraft.plannedFlightCount || 0;
            const inProgressCount = aircraft.inProgressFlightCount || 0;
            statusMatch = (plannedCount > 0) || (inProgressCount > 0);
        } else if (statusValue === "inactive") {
            // Inactive: no planned and no in-progress flights
            const plannedCount = aircraft.plannedFlightCount || 0;
            const inProgressCount = aircraft.inProgressFlightCount || 0;
            statusMatch = (plannedCount === 0) && (inProgressCount === 0);
        }
        // "all" shows everything
        
        // Search filter
        let searchMatch = true;
        if (searchTerm) {
            const model = aircraft.model || "";
            const manufacturer = aircraft.manufacturer || "";
            searchMatch = (
                model.toLowerCase().includes(searchTerm) ||
                manufacturer.toLowerCase().includes(searchTerm)
            );
        }
        
        return statusMatch && searchMatch;
    });

    renderAircraftsTable(filteredAircraftsData);
}

/* ═══════════════════════════════════════════════════════════════
   AIRCRAFT DETAILS MODAL
   ═══════════════════════════════════════════════════════════════ */

function showAircraftDetailsModal(aircraft) {
    const modal = document.getElementById("aircraftDetailsModal");
    if (!modal) return;

    // Calculate total capacity from cabins
    let totalCapacity = 0;
    if (aircraft.cabins && Array.isArray(aircraft.cabins)) {
        aircraft.cabins.forEach(cabin => {
            if (cabin.rows && cabin.seatLetters && Array.isArray(cabin.seatLetters)) {
                totalCapacity += cabin.rows * cabin.seatLetters.length;
            }
        });
    }

    // Populate basic information
    document.getElementById("modalAircraftModel").textContent = aircraft.model;

    // Populate cabin configuration table
    const cabinConfigTbody = document.getElementById("modalAircraftCabinConfig");
    cabinConfigTbody.innerHTML = "";

    if (aircraft.cabins && aircraft.cabins.length > 0) {
        aircraft.cabins.forEach(cabin => {
            const translationKey = getCabinClassTranslationKey(cabin.cabinClass);
            const cabinClassName = (window.translations && window.translations[translationKey]) || cabin.cabinClass;
            
            // Format seat letters - use actual data from cabin
            const seatLettersDisplay = cabin.seatLetters && cabin.seatLetters.length > 0 
                ? cabin.seatLetters.join(", ") 
                : "-";
            
            const row = document.createElement("tr");
            row.innerHTML = `
                <td><span data-translate="${translationKey}">${cabinClassName}</span></td>
                <td>${cabin.layout}</td>
                <td>${cabin.rows}</td>
                <td>${seatLettersDisplay}</td>
            `;
            cabinConfigTbody.appendChild(row);
        });
    }

    // Show modal
    modal.style.display = "flex";

    // Apply translations to modal
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
}

function closeAircraftDetailsModal() {
    const modal = document.getElementById("aircraftDetailsModal");
    if (modal) {
        modal.style.display = "none";
    }
}

// Initialize modal close handlers
document.addEventListener("DOMContentLoaded", () => {
    const modal = document.getElementById("aircraftDetailsModal");
    const closeBtn = document.getElementById("closeAircraftModal");
    const closeFooterBtn = document.getElementById("closeAircraftModalBtn");

    if (closeBtn) {
        closeBtn.addEventListener("click", closeAircraftDetailsModal);
    }

    if (closeFooterBtn) {
        closeFooterBtn.addEventListener("click", closeAircraftDetailsModal);
    }

    // Close modal when clicking overlay
    if (modal) {
        modal.addEventListener("click", (e) => {
            if (e.target === modal) {
                closeAircraftDetailsModal();
            }
        });
    }
});

/* ═══════════════════════════════════════════════════════════════
   AIRCRAFT CREATE/DELETE
   ═══════════════════════════════════════════════════════════════ */

let cabinConfigIndex = 0;
let currentEditingAircraftId = null;
let currentAircraftUsageStatus = null;
let originalAircraftData = null;

function openAddAircraftModal() {
    currentEditingAircraftId = null;
    currentAircraftUsageStatus = null;
    const modal = document.getElementById("addAircraftModal");
    const titleElement = modal?.querySelector("h3");
    const submitBtn = modal?.querySelector('button[type="submit"]');
    
    if (!modal) return;

    // Set title to "Add New Aircraft"
    if (titleElement) {
        titleElement.setAttribute("data-lang", "aircrafts_modal_add_title");
        titleElement.textContent = window.translations?.aircrafts_modal_add_title || "Add New Aircraft";
    }
    
    // Set button text to "Save"
    if (submitBtn) {
        submitBtn.setAttribute("data-lang", "aircrafts_modal_save");
        submitBtn.textContent = window.translations?.aircrafts_modal_save || "Save Aircraft";
    }

    // Reset form
    document.getElementById("addAircraftForm").reset();
    document.getElementById("cabinConfigsList").innerHTML = "";
    cabinConfigIndex = 0;

    // Hide usage warning
    hideAircraftUsageWarning();

    // Reset model validation
    isModelValid = true;
    const errorElement = document.getElementById("aircraftModelError");
    if (errorElement) {
        errorElement.style.display = "none";
    }

    // Setup model validation listener
    const modelField = document.getElementById("aircraftModel");
    if (modelField) {
        // Remove existing listener if any
        const newModelField = modelField.cloneNode(true);
        modelField.parentNode.replaceChild(newModelField, modelField);
        
        // Add new listener
        newModelField.addEventListener('input', (e) => {
            validateAircraftModel(e.target.value, null);
        });
    }

    // Add one default cabin configuration
    addCabinConfiguration();

    // Show modal
    modal.style.display = "flex";

    // Update add cabin button state
    updateAddCabinButtonState();

    // Apply translations
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
}

async function openEditAircraftModal(aircraft) {
    // First, check if aircraft has active flights
    try {
        const usageResponse = await apiFetch(`/aircrafts/${aircraft.id}/usage`);
        
        if (usageResponse && usageResponse.ok) {
            const usageData = await usageResponse.json();
            
            // Block editing if aircraft has active flights
            if (usageData.hasActiveFlights) {
                const errorMessage = window.translations?.aircraft_edit_blocked || 
                    "This aircraft model cannot be edited because there is an existing flight for this aircraft.";
                showToast(errorMessage, 'error', 4000);
                return; // DO NOT open the modal
            }
            
            // Store usage status for later use
            currentAircraftUsageStatus = usageData;
        } else {
            // If endpoint doesn't exist yet, assume not used
            currentAircraftUsageStatus = { isUsed: false, canEditSeats: true, hasActiveFlights: false };
        }
    } catch (error) {
        console.error('[Aircraft Edit] Error checking aircraft usage:', error);
        const errorMessage = window.translations?.aircrafts_load_error || "Failed to load aircraft details.";
        showToast(errorMessage, 'error', 4000);
        return;
    }
    
    currentEditingAircraftId = aircraft.id;
    const modal = document.getElementById("addAircraftModal");
    const titleElement = modal?.querySelector("h3");
    const submitBtn = modal?.querySelector('button[type="submit"]');
    
    if (!modal) return;

    // Set title to "Edit Aircraft"
    if (titleElement) {
        titleElement.setAttribute("data-lang", "aircrafts_modal_edit_title");
        titleElement.textContent = window.translations?.aircrafts_modal_edit_title || "Edit Aircraft";
    }
    
    // Set button text to "Update"
    if (submitBtn) {
        submitBtn.setAttribute("data-lang", "aircrafts_modal_update");
        submitBtn.textContent = window.translations?.aircrafts_modal_update || "Update";
    }

    try {
        // Fetch full aircraft details
        const detailsResponse = await apiFetch(`/aircrafts/${aircraft.id}`);
        
        if (!detailsResponse || !detailsResponse.ok) {
            const errorMessage = window.translations?.aircrafts_load_error || "Failed to load aircraft details.";
            showToast(errorMessage, 'error', 4000);
            return;
        }

        const fullAircraft = await detailsResponse.json();

        // Store original values for change detection
        originalAircraftData = {
            model: fullAircraft.model || "",
            cabins: JSON.parse(JSON.stringify(fullAircraft.cabins || []))
        };

        // Reset form and cabin configs
        document.getElementById("addAircraftForm").reset();
        document.getElementById("cabinConfigsList").innerHTML = "";
        cabinConfigIndex = 0;

        // Populate model
        document.getElementById("aircraftModel").value = fullAircraft.model || "";

        // Reset model validation for edit mode
        isModelValid = true;
        const errorElement = document.getElementById("aircraftModelError");
        if (errorElement) {
            errorElement.style.display = "none";
        }

        // Setup model validation listener for edit mode
        const modelField = document.getElementById("aircraftModel");
        if (modelField) {
            // Remove existing listener if any
            const newModelField = modelField.cloneNode(true);
            modelField.parentNode.replaceChild(newModelField, modelField);
            
            // Add new listener with currentEditingAircraftId
            newModelField.addEventListener('input', (e) => {
                validateAircraftModel(e.target.value, currentEditingAircraftId);
            });
        }

        // Populate cabin configurations
        if (fullAircraft.cabins && fullAircraft.cabins.length > 0) {
            fullAircraft.cabins.forEach(cabin => {
                addCabinConfiguration();
                const cabinItem = document.querySelector(`[data-cabin-id="${cabinConfigIndex - 1}"]`);
                if (cabinItem) {
                    cabinItem.querySelector(".cabin-class").value = cabin.cabinClass || "";
                    cabinItem.querySelector(".cabin-layout").value = cabin.layout || "";
                    cabinItem.querySelector(".cabin-rows").value = cabin.rows || "";
                    cabinItem.querySelector(".cabin-seat-letters").value = (cabin.seatLetters || []).join(",");
                    cabinItem.querySelector(".cabin-window-seats").value = (cabin.windowSeats || []).join(",");
                    cabinItem.querySelector(".cabin-aisle-seats").value = (cabin.aisleSeats || []).join(",");
                    cabinItem.querySelector(".cabin-middle-seats").value = (cabin.middleSeats || []).join(",");
                }
            });
        } else {
            // Add one default empty cabin if no cabins exist
            addCabinConfiguration();
        }

        // Update cabin class availability after all cabins are loaded
        updateCabinClassAvailability();

        // Update add cabin button state after cabins are loaded
        updateAddCabinButtonState();

        // Initially disable submit button
        if (submitBtn) {
            submitBtn.disabled = true;
        }

        // Only disable and warn if bookings exist (not just if aircraft is used)
        // Allow editing if aircraft is assigned to flights but has zero bookings
        if (currentAircraftUsageStatus?.bookingCount > 0 && !currentAircraftUsageStatus?.canEditSeats) {
            disableAircraftSeatFields();
            showAircraftUsageWarning();
        } else {
            hideAircraftUsageWarning();
        }

        // Show modal
        modal.style.display = "flex";

        // Apply translations
        if (typeof applyLanguage === "function") {
            applyLanguage();
        }

        // Set up change listeners AFTER all initialization and only if editing is allowed
        if (!(currentAircraftUsageStatus?.bookingCount > 0 && !currentAircraftUsageStatus?.canEditSeats)) {
            setupAircraftFormChangeListeners(submitBtn);
            // Force disable button after everything is initialized
            if (submitBtn) {
                submitBtn.disabled = true;
            }
        }

    } catch (error) {
        console.error("Failed to load aircraft for editing:", error);
        const errorMessage = window.translations?.aircrafts_load_error || "Failed to load aircraft details.";
        showToast(errorMessage, 'error', 4000);
    }
}

function setupAircraftFormChangeListeners(submitBtn) {
    if (!submitBtn || !originalAircraftData) return;

    const checkForChanges = () => {
        // First check if model is valid (not duplicate)
        if (!isModelValid) {
            submitBtn.disabled = true;
            return;
        }

        // Check model change
        const currentModel = document.getElementById("aircraftModel")?.value || "";
        if (currentModel !== originalAircraftData.model) {
            submitBtn.disabled = false;
            return;
        }

        // Check cabin changes
        const cabinItems = Array.from(document.querySelectorAll(".cabin-config-item"));
        if (cabinItems.length !== originalAircraftData.cabins.length) {
            submitBtn.disabled = false;
            return;
        }

        for (let i = 0; i < cabinItems.length; i++) {
            const item = cabinItems[i];
            const origCabin = originalAircraftData.cabins[i];
            
            const currentClass = item.querySelector(".cabin-class")?.value || "";
            const currentLayout = item.querySelector(".cabin-layout")?.value || "";
            const currentRows = item.querySelector(".cabin-rows")?.value || "";
            const currentLetters = item.querySelector(".cabin-seat-letters")?.value || "";
            const currentWindow = item.querySelector(".cabin-window-seats")?.value || "";
            const currentAisle = item.querySelector(".cabin-aisle-seats")?.value || "";
            const currentMiddle = item.querySelector(".cabin-middle-seats")?.value || "";

            const origLetters = (origCabin.seatLetters || []).join(",");
            const origWindow = (origCabin.windowSeats || []).join(",");
            const origAisle = (origCabin.aisleSeats || []).join(",");
            const origMiddle = (origCabin.middleSeats || []).join(",");

            if (currentClass !== (origCabin.cabinClass || "") ||
                currentLayout !== (origCabin.layout || "") ||
                currentRows !== String(origCabin.rows || "") ||
                currentLetters !== origLetters ||
                currentWindow !== origWindow ||
                currentAisle !== origAisle ||
                currentMiddle !== origMiddle) {
                submitBtn.disabled = false;
                return;
            }
        }

        submitBtn.disabled = true;
    };

    // Listen to model field
    const modelField = document.getElementById("aircraftModel");
    if (modelField) {
        modelField.addEventListener('input', checkForChanges);
        modelField.addEventListener('change', checkForChanges);
        modelField.addEventListener('keyup', checkForChanges);
    }

    // Listen to cabin fields using event delegation
    const cabinConfigsList = document.getElementById("cabinConfigsList");
    if (cabinConfigsList) {
        cabinConfigsList.addEventListener('input', checkForChanges);
        cabinConfigsList.addEventListener('change', checkForChanges);
        cabinConfigsList.addEventListener('keyup', checkForChanges);
    }

    // Use MutationObserver to prevent external code from enabling the button
    const observer = new MutationObserver((mutations) => {
        mutations.forEach((mutation) => {
            if (mutation.type === 'attributes' && mutation.attributeName === 'disabled') {
                // Re-check if button should be disabled
                setTimeout(checkForChanges, 0);
            }
        });
    });

    observer.observe(submitBtn, {
        attributes: true,
        attributeFilter: ['disabled']
    });

    // Store observer for cleanup
    submitBtn._changeObserver = observer;

    // Initial check
    setTimeout(checkForChanges, 0);
}

function disableAircraftSeatFields() {
    // Disable all seat-related fields in cabin configurations
    const cabinItems = document.querySelectorAll(".cabin-config-item");
    cabinItems.forEach(item => {
        item.querySelector(".cabin-class")?.setAttribute("disabled", "disabled");
        item.querySelector(".cabin-layout")?.setAttribute("disabled", "disabled");
        item.querySelector(".cabin-rows")?.setAttribute("disabled", "disabled");
        item.querySelector(".cabin-seat-letters")?.setAttribute("disabled", "disabled");
        item.querySelector(".cabin-window-seats")?.setAttribute("disabled", "disabled");
        item.querySelector(".cabin-aisle-seats")?.setAttribute("disabled", "disabled");
        item.querySelector(".cabin-middle-seats")?.setAttribute("disabled", "disabled");
        
        // Disable remove button
        const removeBtn = item.querySelector(".btn-remove");
        if (removeBtn) {
            removeBtn.style.display = "none";
        }
    });

    // Disable add cabin button
    const addCabinBtn = document.querySelector('button[onclick*="addCabinConfiguration"]');
    if (addCabinBtn) {
        addCabinBtn.style.display = "none";
    }
}

function showAircraftUsageWarning() {
    let warningDiv = document.getElementById("aircraftUsageWarning");
    
    if (!warningDiv) {
        // Create warning div if it doesn't exist
        warningDiv = document.createElement("div");
        warningDiv.id = "aircraftUsageWarning";
        warningDiv.className = "aircraft-usage-warning";
        warningDiv.setAttribute("data-lang", "aircrafts_usage_warning");
        warningDiv.textContent = window.translations?.aircrafts_usage_warning || 
            "This aircraft is already assigned to existing flights. Seat layout and capacity cannot be modified to preserve reservation integrity.";
        
        const cabinConfigsList = document.getElementById("cabinConfigsList");
        if (cabinConfigsList) {
            cabinConfigsList.parentNode.insertBefore(warningDiv, cabinConfigsList);
        }
    }
    
    warningDiv.style.display = "block";
}

function hideAircraftUsageWarning() {
    const warningDiv = document.getElementById("aircraftUsageWarning");
    if (warningDiv) {
        warningDiv.style.display = "none";
    }
}

function addCabinConfiguration() {
    const container = document.getElementById("cabinConfigsList");
    if (!container) return;

    // Check cabin limit (max 4 cabins)
    const existingCabins = container.querySelectorAll('.cabin-config-item');
    if (existingCabins.length >= 4) {
        return; // Prevent adding more than 4 cabins
    }

    const cabinId = cabinConfigIndex++;
    const t = window.translations || {};

    const cabinHtml = `
        <div class="cabin-config-item" data-cabin-id="${cabinId}">
            <div class="cabin-config-header">
                <h5><span data-lang="aircrafts_modal_cabin">Cabin</span> #${cabinId + 1}</h5>
                <button type="button" class="btn-remove" onclick="removeCabinConfiguration(${cabinId})">
                    &times;
                </button>
            </div>
            <div class="cabin-config-body">
                <div class="form-row">
                    <div class="form-group">
                        <label data-lang="aircrafts_modal_cabin_class">Cabin Class *</label>
                        <select class="form-input cabin-class" required>
                            <option value="" data-lang="aircrafts_modal_select_class">${t.aircrafts_modal_select_class || "Select class..."}</option>
                            <option value="Economy" data-lang="aircrafts_modal_class_economy">${t.aircrafts_modal_class_economy || "Economy"}</option>
                            <option value="PremiumEconomy" data-lang="aircrafts_modal_class_premium_economy">${t.aircrafts_modal_class_premium_economy || "Premium Economy"}</option>
                            <option value="Business" data-lang="aircrafts_modal_class_business">${t.aircrafts_modal_class_business || "Business"}</option>
                            <option value="First" data-lang="aircrafts_modal_class_first">${t.aircrafts_modal_class_first || "First"}</option>
                        </select>
                    </div>
                    <div class="form-group">
                        <label data-lang="aircrafts_modal_layout">Layout *</label>
                        <input type="text" class="form-input cabin-layout" data-lang-placeholder="aircrafts_modal_layout_placeholder" placeholder="${t.aircrafts_modal_layout_placeholder || "e.g., 3-3, 2-2-2"}" required>
                    </div>
                    <div class="form-group">
                        <label data-lang="aircrafts_modal_rows">Rows *</label>
                        <input type="number" class="form-input cabin-rows" min="1" data-lang-placeholder="aircrafts_modal_rows_placeholder" placeholder="${t.aircrafts_modal_rows_placeholder || "e.g., 30"}" required>
                    </div>
                </div>
                <div class="form-row">
                    <div class="form-group">
                        <label data-lang="aircrafts_modal_seat_letters">Seat Letters *</label>
                        <input type="text" class="form-input cabin-seat-letters" data-lang-placeholder="aircrafts_modal_seat_letters_placeholder" placeholder="${t.aircrafts_modal_seat_letters_placeholder || "e.g., A,B,C,D,E,F"}" required>
                        <small data-lang="aircrafts_modal_seat_letters_hint">Comma-separated</small>
                    </div>
                </div>
                <div class="form-row">
                    <div class="form-group">
                        <label data-lang="aircrafts_modal_window_seats">Window Seats</label>
                        <input type="text" class="form-input cabin-window-seats" data-lang-placeholder="aircrafts_modal_window_seats_placeholder" placeholder="${t.aircrafts_modal_window_seats_placeholder || "e.g., A,F"}">
                        <small data-lang="aircrafts_modal_window_seats_hint">Comma-separated (optional)</small>
                    </div>
                    <div class="form-group">
                        <label data-lang="aircrafts_modal_aisle_seats">Aisle Seats</label>
                        <input type="text" class="form-input cabin-aisle-seats" data-lang-placeholder="aircrafts_modal_aisle_seats_placeholder" placeholder="${t.aircrafts_modal_aisle_seats_placeholder || "e.g., C,D"}">
                        <small data-lang="aircrafts_modal_aisle_seats_hint">Comma-separated (optional)</small>
                    </div>
                    <div class="form-group">
                        <label data-lang="aircrafts_modal_middle_seats">Middle Seats</label>
                        <input type="text" class="form-input cabin-middle-seats" data-lang-placeholder="aircrafts_modal_middle_seats_placeholder" placeholder="${t.aircrafts_modal_middle_seats_placeholder || "e.g., B,E"}">
                        <small data-lang="aircrafts_modal_middle_seats_hint">Comma-separated (optional)</small>
                    </div>
                </div>
            </div>
        </div>
    `;

    container.insertAdjacentHTML("beforeend", cabinHtml);

    // Apply translations
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }

    // Renumber all cabins to keep sequential numbering
    renumberCabins();

    // Update cabin class availability
    updateCabinClassAvailability();

    // Add event listener to the newly added cabin class dropdown
    const newCabin = container.querySelector(`[data-cabin-id="${cabinId}"]`);
    if (newCabin) {
        const classSelect = newCabin.querySelector('.cabin-class');
        if (classSelect) {
            classSelect.addEventListener('change', updateCabinClassAvailability);
        }
    }

    // Update add cabin button state
    updateAddCabinButtonState();
}

function removeCabinConfiguration(cabinId) {
    const cabin = document.querySelector(`[data-cabin-id="${cabinId}"]`);
    if (cabin) {
        cabin.remove();
        // Renumber all remaining cabins
        renumberCabins();
        // Update cabin class availability after removal
        updateCabinClassAvailability();
        // Update add cabin button state after removal
        updateAddCabinButtonState();
    }
}

function renumberCabins() {
    const allCabins = document.querySelectorAll('.cabin-config-item');
    allCabins.forEach((cabin, index) => {
        // Update the cabin number in the header
        const header = cabin.querySelector('.cabin-config-header h5');
        if (header) {
            const cabinLabel = header.querySelector('[data-lang="aircrafts_modal_cabin"]');
            if (cabinLabel) {
                // Keep the translated text and update only the number
                header.innerHTML = `<span data-lang="aircrafts_modal_cabin">${cabinLabel.textContent}</span> #${index + 1}`;
            } else {
                // Fallback if span not found
                const t = window.translations || {};
                header.innerHTML = `<span data-lang="aircrafts_modal_cabin">${t.aircrafts_modal_cabin || "Cabin"}</span> #${index + 1}`;
            }
        }
    });
}

function updateCabinClassAvailability() {
    // Get all cabin class dropdowns
    const allCabinSelects = document.querySelectorAll('.cabin-class');
    
    // Get currently selected cabin classes
    const selectedClasses = Array.from(allCabinSelects)
        .map(select => select.value)
        .filter(value => value !== ""); // Filter out empty selections
    
    // For each dropdown, disable options that are already selected in other dropdowns
    allCabinSelects.forEach(select => {
        const currentValue = select.value;
        const options = select.querySelectorAll('option');
        
        options.forEach(option => {
            const optionValue = option.value;
            
            // Skip the empty/placeholder option
            if (optionValue === "") {
                option.disabled = false;
                return;
            }
            
            // If this option is selected in another dropdown (and not this one), disable it
            if (selectedClasses.includes(optionValue) && optionValue !== currentValue) {
                option.disabled = true;
            } else {
                option.disabled = false;
            }
        });
    });
}

function updateAddCabinButtonState() {
    const addCabinBtn = document.getElementById("addCabinBtn");
    if (!addCabinBtn) return;

    const container = document.getElementById("cabinConfigsList");
    if (!container) return;

    const existingCabins = container.querySelectorAll('.cabin-config-item');
    
    // Disable button if 4 cabins exist, enable otherwise
    if (existingCabins.length >= 4) {
        addCabinBtn.disabled = true;
        addCabinBtn.style.opacity = "0.5";
        addCabinBtn.style.cursor = "not-allowed";
    } else {
        addCabinBtn.disabled = false;
        addCabinBtn.style.opacity = "1";
        addCabinBtn.style.cursor = "pointer";
    }
}

// Aircraft model duplicate validation
let modelValidationTimeout = null;
let isModelValid = true;

function validateAircraftModel(modelValue, currentEditingId = null) {
    const errorElement = document.getElementById("aircraftModelError");
    const submitBtn = document.querySelector('#addAircraftForm button[type="submit"]');
    
    if (!errorElement) return;

    // Clear previous timeout
    if (modelValidationTimeout) {
        clearTimeout(modelValidationTimeout);
    }

    // Reset if empty
    if (!modelValue || modelValue.trim() === "") {
        errorElement.style.display = "none";
        isModelValid = true;
        return;
    }

    // Debounce validation to avoid too many checks
    modelValidationTimeout = setTimeout(() => {
        checkModelDuplicate(modelValue.trim(), currentEditingId, errorElement, submitBtn);
    }, 500);
}

function checkModelDuplicate(modelValue, currentEditingId, errorElement, submitBtn) {
    // Check against existing aircrafts in memory
    if (!aircraftsData || aircraftsData.length === 0) {
        isModelValid = true;
        errorElement.style.display = "none";
        return;
    }

    // Check for duplicate (case-insensitive comparison)
    const isDuplicate = aircraftsData.some(aircraft => {
        // Skip current aircraft when editing
        if (currentEditingId && aircraft.id === currentEditingId) {
            return false;
        }
        return aircraft.model && aircraft.model.toLowerCase() === modelValue.toLowerCase();
    });

    if (isDuplicate) {
        isModelValid = false;
        errorElement.textContent = window.translations?.aircrafts_modal_model_duplicate || "This aircraft model already exists.";
        errorElement.setAttribute("data-lang", "aircrafts_modal_model_duplicate");
        errorElement.style.display = "block";
        
        // Disable submit button
        if (submitBtn) {
            submitBtn.disabled = true;
        }
    } else {
        isModelValid = true;
        errorElement.style.display = "none";
        
        // Re-enable submit button only if model is valid
        // For edit mode, checkForChanges will handle submit button state
        if (submitBtn && !currentEditingId) {
            submitBtn.disabled = false;
        }
    }
}

async function handleAddAircraftSubmit(event) {
    event.preventDefault();

    // Check if model is valid (no duplicate)
    if (!isModelValid) {
        const errorMessage = window.translations?.aircrafts_modal_model_duplicate || "This aircraft model already exists.";
        showToast(errorMessage, 'error', 3000);
        return;
    }

    const model = document.getElementById("aircraftModel").value.trim();
    if (!model) {
        const errorMessage = window.translations?.aircrafts_validation_model_required || "Aircraft model is required.";
        showToast(errorMessage, 'error', 3000);
        return;
    }

    // Collect cabin configurations
    const cabinItems = document.querySelectorAll(".cabin-config-item");
    if (cabinItems.length === 0) {
        const errorMessage = window.translations?.aircrafts_validation_cabin_required || "At least one cabin configuration is required.";
        showToast(errorMessage, 'error', 3000);
        return;
    }

    const cabins = [];
    for (const item of cabinItems) {
        const cabinClass = item.querySelector(".cabin-class").value;
        const layout = item.querySelector(".cabin-layout").value.trim();
        const rows = parseInt(item.querySelector(".cabin-rows").value);
        const seatLetters = item.querySelector(".cabin-seat-letters").value.trim();
        const windowSeats = item.querySelector(".cabin-window-seats").value.trim();
        const aisleSeats = item.querySelector(".cabin-aisle-seats").value.trim();
        const middleSeats = item.querySelector(".cabin-middle-seats").value.trim();

        if (!cabinClass || !layout || !rows || !seatLetters) {
            const errorMessage = window.translations?.aircrafts_validation_cabin_fields || "All required cabin fields must be filled.";
            showToast(errorMessage, 'error', 3000);
            return;
        }

        cabins.push({
            cabinClass,
            layout,
            rows,
            seatLetters: seatLetters.split(",").map(s => s.trim()).filter(s => s),
            windowSeats: windowSeats ? windowSeats.split(",").map(s => s.trim()).filter(s => s) : [],
            aisleSeats: aisleSeats ? aisleSeats.split(",").map(s => s.trim()).filter(s => s) : [],
            middleSeats: middleSeats ? middleSeats.split(",").map(s => s.trim()).filter(s => s) : []
        });
    }

    try {
        let response;
        
        if (currentEditingAircraftId) {
            // Update existing aircraft
            response = await apiFetch(`/aircrafts/${currentEditingAircraftId}`, {
                method: "PUT",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ model, cabins })
            });
        } else {
            // Create new aircraft
            response = await apiFetch("/aircrafts", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ model, cabins })
            });
        }

        if (!response || !response.ok) {
            let errorMessage;
            try {
                const error = await response.json();
                errorMessage = error.error || error.message || error.details;
            } catch (jsonError) {
                // Response is not JSON (e.g., 404 HTML page)
                errorMessage = `Server returned ${response.status}: ${response.statusText}`;
            }
            
            const defaultMessage = currentEditingAircraftId ?
                (window.translations?.aircrafts_update_error || "Error updating aircraft.") :
                (window.translations?.aircrafts_add_error || "Error creating aircraft.");
            
            showToast(errorMessage || defaultMessage, 'error', 4000);
            return;
        }

        const successMessage = currentEditingAircraftId ?
            (window.translations?.aircrafts_update_success || "Aircraft updated successfully.") :
            (window.translations?.aircrafts_add_success || "Aircraft created successfully.");
        showToast(successMessage, 'success', 3000);
        
        closeAddAircraftModal();

        // Reload aircrafts data
        aircraftsData = null;
        await loadAircraftsData();

    } catch (error) {
        console.error("Failed to save aircraft:", error);
        const errorMessage = currentEditingAircraftId ?
            (window.translations?.aircrafts_update_error || "Error updating aircraft.") :
            (window.translations?.aircrafts_add_error || "Error creating aircraft.");
        showToast(errorMessage, 'error', 4000);
    }
}

function closeAddAircraftModal() {
    const modal = document.getElementById("addAircraftModal");
    if (modal) {
        modal.style.display = "none";
    }
    currentEditingAircraftId = null;
    currentAircraftUsageStatus = null;
    hideAircraftUsageWarning();
}

/* ═══════════════════════════════════════════════════════════════
   DELETE AIRCRAFT
   ═══════════════════════════════════════════════════════════════ */

let pendingAircraftDeletion = null;

function confirmDeleteAircraft(aircraft) {
    // Check if aircraft has planned or in-progress flights - if so, block deletion
    const hasPlannedFlights = aircraft.plannedFlightCount && aircraft.plannedFlightCount > 0;
    const hasInProgressFlights = aircraft.inProgressFlightCount && aircraft.inProgressFlightCount > 0;
    const hasBlockingFlights = hasPlannedFlights || hasInProgressFlights;
    
    if (hasBlockingFlights) {
        // Show toast - do NOT open modal
        const toastMessage = (window.translations && window.translations.aircrafts_delete_in_use) || 
            "An aircraft with a planned or in-progress flight cannot be edited or deleted.";
        showToast(toastMessage, "error");
        return;
    }
    
    // Store aircraft info for later use
    pendingAircraftDeletion = {
        id: aircraft.id,
        model: aircraft.model
    };
    
    // Show modal
    const modal = document.getElementById('aircraftDeleteConfirmModal');
    
    if (!modal) {
        console.error("Aircraft delete modal not found");
        return;
    }
    
    // Ensure modal is at body level (like other modals)
    if (modal.parentElement !== document.body) {
        console.log('Moving aircraft delete modal to body level from:', modal.parentElement?.tagName);
        document.body.appendChild(modal);
    }
    
    modal.style.display = 'flex';
    
    // Apply translations to modal
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
}

async function deleteAircraft(aircraftId, aircraftModel) {
    try {
        const response = await apiFetch(`/aircrafts/${aircraftId}`, {
            method: "DELETE"
        });

        if (!response) {
            const errorMessage = window.translations?.aircrafts_delete_error || "Error deleting aircraft.";
            showToast(errorMessage, 'error', 4000);
            return;
        }

        if (response.status === 400 || response.status === 409) {
            const error = await response.json();
            const errorMessage = error.error || window.translations?.aircrafts_delete_in_use || 
                "An aircraft with a planned or in-progress flight cannot be edited or deleted.";
            showToast(errorMessage, 'error', 5000);
            return;
        }

        if (!response.ok) {
            const errorMessage = window.translations?.aircrafts_delete_error || "Error deleting aircraft.";
            showToast(errorMessage, 'error', 4000);
            return;
        }

        const successMessage = window.translations?.aircrafts_delete_success || "Aircraft deleted successfully.";
        showToast(successMessage, 'success', 3000);

        // Reload aircrafts data
        aircraftsData = null;
        await loadAircraftsData();

    } catch (error) {
        console.error("Failed to delete aircraft:", error);
        const errorMessage = window.translations?.aircrafts_delete_error || "Error deleting aircraft.";
        showToast(errorMessage, 'error', 4000);
    }
}

// Initialize aircraft modal handlers
document.addEventListener("DOMContentLoaded", () => {
    const addAircraftBtn = document.getElementById("addAircraftBtn");
    const addCabinBtn = document.getElementById("addCabinBtn");
    const addAircraftForm = document.getElementById("addAircraftForm");
    const closeAddAircraftModalBtn = document.getElementById("closeAddAircraftModal");
    const cancelAddAircraftBtn = document.getElementById("cancelAddAircraftBtn");
    const addAircraftModal = document.getElementById("addAircraftModal");

    if (addAircraftBtn) {
        addAircraftBtn.addEventListener("click", openAddAircraftModal);
    }

    if (addCabinBtn) {
        addCabinBtn.addEventListener("click", addCabinConfiguration);
    }

    if (addAircraftForm) {
        addAircraftForm.addEventListener("submit", handleAddAircraftSubmit);
    }

    if (closeAddAircraftModalBtn) {
        closeAddAircraftModalBtn.addEventListener("click", closeAddAircraftModal);
    }

    if (cancelAddAircraftBtn) {
        cancelAddAircraftBtn.addEventListener("click", closeAddAircraftModal);
    }

    // Close modal when clicking outside
    if (addAircraftModal) {
        addAircraftModal.addEventListener("click", (e) => {
            if (e.target === addAircraftModal) {
                closeAddAircraftModal();
            }
        });
    }
});

/* ═══════════════════════════════════════════════════════════════
   AIRPORTS DATA
   ═══════════════════════════════════════════════════════════════ */

let airportsData = null;
let filteredAirportsData = null;

async function loadAirportsData() {
    // If already loaded, just render
    if (airportsData) {
        renderAirportsTable(airportsData);
        return;
    }

    // Show loading state
    showAirportsState("loading");

    try {
        // Get current language for localized fields
        const currentLang = localStorage.getItem("lang") || "en";
        
        const response = await apiFetch(`/admin/airports?language=${currentLang}`);
        
        if (!response || !response.ok) {
            console.error("Failed to load airports:", response?.status);
            showAirportsState("error");
            return;
        }

        airportsData = await response.json();
        filteredAirportsData = airportsData;
        
        if (!airportsData || airportsData.length === 0) {
            showAirportsState("no-data");
            return;
        }

        renderAirportsTable(airportsData);
        initializeAirportsSearch();
        initializeAirportModals();
        
    } catch (error) {
        console.error("Failed to load airports:", error);
        showAirportsState("error");
    }
}

function showAirportsState(state) {
    const loadingState = document.getElementById("airportsLoadingState");
    const errorState = document.getElementById("airportsErrorState");
    const emptyState = document.getElementById("airportsEmptyState");
    const noResultsState = document.getElementById("airportsNoResultsState");
    const table = document.getElementById("airportsTable");

    // Hide all
    if (loadingState) loadingState.style.display = "none";
    if (errorState) errorState.style.display = "none";
    if (emptyState) emptyState.style.display = "none";
    if (noResultsState) noResultsState.style.display = "none";
    if (table) table.style.display = "none";

    // Show requested state
    switch (state) {
        case "loading":
            if (loadingState) loadingState.style.display = "flex";
            break;
        case "error":
            if (errorState) errorState.style.display = "flex";
            break;
        case "no-data":
            if (emptyState) emptyState.style.display = "flex";
            break;
        case "no-results":
            if (noResultsState) noResultsState.style.display = "flex";
            break;
        case "table":
            if (table) table.style.display = "table";
            break;
    }
}

function renderAirportsTable(airports) {
    const tbody = document.getElementById("airportsTableBody");
    if (!tbody) return;

    // Clear existing rows
    tbody.innerHTML = "";

    if (!airports || airports.length === 0) {
        showAirportsState("no-results");
        return;
    }

    // Render each airport
    airports.forEach((airport, index) => {
        const row = document.createElement("tr");
        
        // Row number
        const numberCell = document.createElement("td");
        numberCell.textContent = index + 1;
        row.appendChild(numberCell);

        // Airport name
        const nameCell = document.createElement("td");
        const nameSpan = document.createElement("span");
        nameSpan.className = "airport-name";
        nameSpan.textContent = airport.name;
        nameCell.appendChild(nameSpan);
        row.appendChild(nameCell);

        // IATA code
        const iataCell = document.createElement("td");
        const iataSpan = document.createElement("span");
        iataSpan.className = "airport-iata";
        iataSpan.textContent = airport.code;
        iataCell.appendChild(iataSpan);
        row.appendChild(iataCell);

        // Country
        const countryCell = document.createElement("td");
        countryCell.textContent = airport.country;
        row.appendChild(countryCell);

        // City
        const cityCell = document.createElement("td");
        cityCell.textContent = airport.city;
        row.appendChild(cityCell);

        // Timezone
        const timezoneCell = document.createElement("td");
        const timezoneSpan = document.createElement("span");
        timezoneSpan.className = "airport-timezone";
        timezoneSpan.textContent = airport.timeZoneId;
        timezoneCell.appendChild(timezoneSpan);
        row.appendChild(timezoneCell);

        // Total Flights count
        const totalFlightsCell = document.createElement("td");
        const totalFlightsSpan = document.createElement("span");
        totalFlightsSpan.className = "airport-total-flights-count";
        totalFlightsSpan.textContent = airport.flightCount || 0;
        totalFlightsCell.appendChild(totalFlightsSpan);
        row.appendChild(totalFlightsCell);

        // Planned Flights count
        const plannedFlightsCell = document.createElement("td");
        const plannedFlightsSpan = document.createElement("span");
        plannedFlightsSpan.className = "airport-planned-flights-count";
        plannedFlightsSpan.textContent = airport.plannedFlightCount || 0;
        plannedFlightsCell.appendChild(plannedFlightsSpan);
        row.appendChild(plannedFlightsCell);

        // In-progress Flights count
        const inProgressFlightsCell = document.createElement("td");
        const inProgressFlightsSpan = document.createElement("span");
        inProgressFlightsSpan.className = "airport-inprogress-flights-count";
        inProgressFlightsSpan.textContent = airport.inProgressFlightCount || 0;
        inProgressFlightsCell.appendChild(inProgressFlightsSpan);
        row.appendChild(inProgressFlightsCell);

        // Status
        const statusCell = document.createElement("td");
        const statusSpan = document.createElement("span");
        statusSpan.className = "airport-status";
        
        // Get localized status text
        const statusKey = airport.isActive ? "airports_status_active" : "airports_status_inactive";
        const statusText = (window.translations && window.translations[statusKey]) || 
                          (airport.isActive ? "Active" : "Inactive");
        statusSpan.textContent = statusText;
        
        // Add status-specific class
        statusSpan.classList.add(airport.isActive ? "status-active" : "status-inactive");
        
        statusCell.appendChild(statusSpan);
        row.appendChild(statusCell);

        // Edit button
        const editCell = document.createElement("td");
        const editBtn = document.createElement("button");
        editBtn.className = "airport-edit-btn";
        editBtn.setAttribute("data-lang", "airports_table_edit");
        const editText = (window.translations && window.translations.airports_table_edit) || "Edit";
        editBtn.textContent = editText;
        
        // Check if airport has planned or in-progress flights - if so, block editing
        editBtn.addEventListener("click", () => {
            const hasPlanned = airport.plannedFlightCount && airport.plannedFlightCount > 0;
            const hasInProgress = airport.inProgressFlightCount && airport.inProgressFlightCount > 0;
            
            if (hasPlanned || hasInProgress) {
                // Show toast - do NOT open modal
                const toastMessage = (window.translations && window.translations.airport_edit_delete_blocked) || 
                    "This airport cannot be edited or deleted because it has a planned or in-progress flight.";
                showToast(toastMessage, "error");
            } else {
                // No planned or in-progress flights - allow editing
                openEditAirportModal(airport);
            }
        });
        
        editCell.appendChild(editBtn);
        row.appendChild(editCell);

        // Delete button
        const deleteCell = document.createElement("td");
        const deleteBtn = document.createElement("button");
        deleteBtn.className = "airport-delete-btn";
        deleteBtn.setAttribute("data-lang", "airports_table_delete");
        const deleteText = (window.translations && window.translations.airports_table_delete) || "Delete";
        deleteBtn.textContent = deleteText;
        
        // Check if airport has planned or in-progress flights - if so, block deletion
        deleteBtn.addEventListener("click", () => {
            const hasPlanned = airport.plannedFlightCount && airport.plannedFlightCount > 0;
            const hasInProgress = airport.inProgressFlightCount && airport.inProgressFlightCount > 0;
            
            if (hasPlanned || hasInProgress) {
                // Show toast - do NOT open modal
                // Use the same message as Edit button
                const toastMessage = (window.translations && window.translations.airport_edit_delete_blocked) || 
                    "This airport cannot be edited or deleted because it has a planned or in-progress flight.";
                showToast(toastMessage, "error");
            } else {
                // No planned or in-progress flights - allow deletion
                showDeleteAirportModal(airport);
            }
        });
        
        deleteCell.appendChild(deleteBtn);
        row.appendChild(deleteCell);

        tbody.appendChild(row);
    });

    // Show table
    showAirportsState("table");

    // Apply translations
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
}

/* ═══════════════════════════════════════════════════════════════
   AIRPORTS SEARCH
   ═══════════════════════════════════════════════════════════════ */

function initializeAirportsSearch() {
    const searchInput = document.getElementById("airportsSearchInput");
    const statusFilter = document.getElementById("airportsStatusFilter");
    
    if (searchInput) {
        searchInput.addEventListener("input", (e) => {
            filterAirports();
        });
    }
    
    if (statusFilter) {
        statusFilter.addEventListener("change", (e) => {
            filterAirports();
        });
    }
}

function filterAirports() {
    if (!airportsData) return;

    const searchInput = document.getElementById("airportsSearchInput");
    const statusFilter = document.getElementById("airportsStatusFilter");
    
    const searchTerm = searchInput ? searchInput.value.toLowerCase().trim() : "";
    const statusValue = statusFilter ? statusFilter.value : "all";

    // Apply both filters
    filteredAirportsData = airportsData.filter(airport => {
        // Status filter
        let statusMatch = true;
        if (statusValue === "active") {
            // Active: has planned or in-progress flights
            statusMatch = (airport.plannedFlightCount > 0) || (airport.inProgressFlightCount > 0);
        } else if (statusValue === "inactive") {
            // Inactive: no planned and no in-progress flights
            statusMatch = (airport.plannedFlightCount === 0) && (airport.inProgressFlightCount === 0);
        }
        // "all" shows everything
        
        // Search filter
        let searchMatch = true;
        if (searchTerm) {
            searchMatch = (
                airport.name.toLowerCase().includes(searchTerm) ||
                airport.code.toLowerCase().includes(searchTerm) ||
                airport.country.toLowerCase().includes(searchTerm) ||
                airport.city.toLowerCase().includes(searchTerm)
            );
        }
        
        return statusMatch && searchMatch;
    });

    renderAirportsTable(filteredAirportsData);
}

/* ═══════════════════════════════════════════════════════════════
   ADD/EDIT AIRPORT MODAL
   ═══════════════════════════════════════════════════════════════ */

let currentEditingAirportId = null;
let originalAirportData = null;

function showAddAirportModal() {
    currentEditingAirportId = null;
    const modal = document.getElementById("addEditAirportModal");
    const titleElement = document.getElementById("addEditAirportModalTitle");
    const submitBtn = document.getElementById("saveAirportBtn"); // Use the actual button ID
    
    if (!modal) return;

    // Set title to "Add New Airport"
    titleElement.setAttribute("data-lang", "airports_modal_add_title");
    const addTitle = window.translations?.airports_modal_add_title || "Add New Airport";
    titleElement.textContent = addTitle;
    
    // Set button text to "Save"
    if (submitBtn) {
        submitBtn.textContent = window.translations?.airports_modal_save || "Save";
        submitBtn.setAttribute("data-lang", "airports_modal_save");
    }

    // Clear form
    document.getElementById("airportFormId").value = "";
    document.getElementById("airportForm").reset();
    clearAirportFormErrors();

    // Show modal
    modal.style.display = "flex";

    // Apply translations
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
}

async function openEditAirportModal(airport) {
    currentEditingAirportId = airport.id;
    const modal = document.getElementById("addEditAirportModal");
    const titleElement = document.getElementById("addEditAirportModalTitle");
    const submitBtn = document.getElementById("saveAirportBtn"); // Use the actual button ID
    
    if (!modal) return;

    // Set title to "Edit Airport"
    titleElement.setAttribute("data-lang", "airports_modal_edit_title");
    const editTitle = window.translations?.airports_modal_edit_title || "Edit Airport";
    titleElement.textContent = editTitle;
    
    // Set button text to "Update"
    if (submitBtn) {
        submitBtn.textContent = window.translations?.airports_modal_update || "Update";
        submitBtn.setAttribute("data-lang", "airports_modal_update");
    }

    try {
        // Fetch full airport details with all multilingual fields
        const response = await apiFetch(`/admin/airports/${airport.id}`);
        
        if (!response || !response.ok) {
            const errorMessage = window.translations?.airports_load_error || "Failed to load airport details.";
            showToast(errorMessage, 'error', 4000);
            return;
        }

        const fullAirport = await response.json();

        // Store original values for change detection
        originalAirportData = {
            code: fullAirport.code || "",
            nameAz: fullAirport.nameAz || "",
            nameEn: fullAirport.nameEn || "",
            nameRu: fullAirport.nameRu || "",
            cityAz: fullAirport.cityAz || "",
            cityEn: fullAirport.cityEn || "",
            cityRu: fullAirport.cityRu || "",
            countryAz: fullAirport.countryAz || "",
            countryEn: fullAirport.countryEn || "",
            countryRu: fullAirport.countryRu || "",
            timeZoneId: fullAirport.timeZoneId || ""
        };

        // Populate form with airport data
        document.getElementById("airportFormId").value = fullAirport.id;
        document.getElementById("airportFormCode").value = fullAirport.code || "";
        document.getElementById("airportFormNameAz").value = fullAirport.nameAz || "";
        document.getElementById("airportFormNameEn").value = fullAirport.nameEn || "";
        document.getElementById("airportFormNameRu").value = fullAirport.nameRu || "";
        document.getElementById("airportFormCityAz").value = fullAirport.cityAz || "";
        document.getElementById("airportFormCityEn").value = fullAirport.cityEn || "";
        document.getElementById("airportFormCityRu").value = fullAirport.cityRu || "";
        document.getElementById("airportFormCountryAz").value = fullAirport.countryAz || "";
        document.getElementById("airportFormCountryEn").value = fullAirport.countryEn || "";
        document.getElementById("airportFormCountryRu").value = fullAirport.countryRu || "";
        document.getElementById("airportFormTimeZoneId").value = fullAirport.timeZoneId || "";

        clearAirportFormErrors();

        // Show modal first
        modal.style.display = "flex";

        // Apply translations
        if (typeof applyLanguage === "function") {
            applyLanguage();
        }

        // Set up change listeners AFTER all initialization
        setupAirportFormChangeListeners(submitBtn);
        
        // Force disable button after everything is initialized
        if (submitBtn) {
            submitBtn.disabled = true;
        }
    } catch (error) {
        console.error("Failed to load airport for editing:", error);
        const errorMessage = window.translations?.airports_load_error || "Failed to load airport details.";
        showToast(errorMessage, 'error', 4000);
    }
}

function setupAirportFormChangeListeners(submitBtn) {
    if (!submitBtn || !originalAirportData) return;

    const fieldIds = [
        'airportFormCode', 'airportFormNameAz', 'airportFormNameEn', 'airportFormNameRu',
        'airportFormCityAz', 'airportFormCityEn', 'airportFormCityRu',
        'airportFormCountryAz', 'airportFormCountryEn', 'airportFormCountryRu',
        'airportFormTimeZoneId'
    ];

    const checkForChanges = () => {
        const hasChanges = 
            (document.getElementById('airportFormCode')?.value || "") !== originalAirportData.code ||
            (document.getElementById('airportFormNameAz')?.value || "") !== originalAirportData.nameAz ||
            (document.getElementById('airportFormNameEn')?.value || "") !== originalAirportData.nameEn ||
            (document.getElementById('airportFormNameRu')?.value || "") !== originalAirportData.nameRu ||
            (document.getElementById('airportFormCityAz')?.value || "") !== originalAirportData.cityAz ||
            (document.getElementById('airportFormCityEn')?.value || "") !== originalAirportData.cityEn ||
            (document.getElementById('airportFormCityRu')?.value || "") !== originalAirportData.cityRu ||
            (document.getElementById('airportFormCountryAz')?.value || "") !== originalAirportData.countryAz ||
            (document.getElementById('airportFormCountryEn')?.value || "") !== originalAirportData.countryEn ||
            (document.getElementById('airportFormCountryRu')?.value || "") !== originalAirportData.countryRu ||
            (document.getElementById('airportFormTimeZoneId')?.value || "") !== originalAirportData.timeZoneId;

        submitBtn.disabled = !hasChanges;
    };

    // Add listeners to all fields
    fieldIds.forEach(fieldId => {
        const field = document.getElementById(fieldId);
        if (field) {
            field.addEventListener('input', checkForChanges);
            field.addEventListener('change', checkForChanges);
            field.addEventListener('keyup', checkForChanges);
        }
    });

    // Use MutationObserver to prevent external code from enabling the button
    const observer = new MutationObserver((mutations) => {
        mutations.forEach((mutation) => {
            if (mutation.type === 'attributes' && mutation.attributeName === 'disabled') {
                // Re-check if button should be disabled
                setTimeout(checkForChanges, 0);
            }
        });
    });

    observer.observe(submitBtn, {
        attributes: true,
        attributeFilter: ['disabled']
    });

    // Store observer for cleanup
    submitBtn._changeObserver = observer;

    // Initial check
    setTimeout(checkForChanges, 0);
}

function showEditAirportModal(airport) {
    // Alias for openEditAirportModal to match naming convention
    openEditAirportModal(airport);
}

function closeAddEditAirportModal() {
    const modal = document.getElementById("addEditAirportModal");
    if (modal) {
        modal.style.display = "none";
    }
    currentEditingAirportId = null;
}

function clearAirportFormErrors() {
    const errorElements = document.querySelectorAll(".form-error");
    errorElements.forEach(el => el.textContent = "");
    
    const inputElements = document.querySelectorAll(".form-group input");
    inputElements.forEach(el => el.classList.remove("error"));
}

async function saveAirport() {
    // Clear previous errors
    clearAirportFormErrors();

    // Get form values
    const code = document.getElementById("airportFormCode").value.trim().toUpperCase();
    const nameAz = document.getElementById("airportFormNameAz").value.trim();
    const nameEn = document.getElementById("airportFormNameEn").value.trim();
    const nameRu = document.getElementById("airportFormNameRu").value.trim();
    const cityAz = document.getElementById("airportFormCityAz").value.trim();
    const cityEn = document.getElementById("airportFormCityEn").value.trim();
    const cityRu = document.getElementById("airportFormCityRu").value.trim();
    const countryAz = document.getElementById("airportFormCountryAz").value.trim();
    const countryEn = document.getElementById("airportFormCountryEn").value.trim();
    const countryRu = document.getElementById("airportFormCountryRu").value.trim();
    const timeZoneId = document.getElementById("airportFormTimeZoneId").value.trim();

    // Client-side validation
    let hasError = false;

    if (!code || code.length !== 3 || !/^[A-Z]{3}$/.test(code)) {
        document.getElementById("airportFormCodeError").textContent = 
            window.translations?.airports_validation_iata_format || "IATA code must be exactly 3 uppercase letters.";
        document.getElementById("airportFormCode").classList.add("error");
        hasError = true;
    }

    const requiredFields = [
        { id: "airportFormNameAz", errorId: "airportFormNameAzError" },
        { id: "airportFormNameEn", errorId: "airportFormNameEnError" },
        { id: "airportFormNameRu", errorId: "airportFormNameRuError" },
        { id: "airportFormCityAz", errorId: "airportFormCityAzError" },
        { id: "airportFormCityEn", errorId: "airportFormCityEnError" },
        { id: "airportFormCityRu", errorId: "airportFormCityRuError" },
        { id: "airportFormCountryAz", errorId: "airportFormCountryAzError" },
        { id: "airportFormCountryEn", errorId: "airportFormCountryEnError" },
        { id: "airportFormCountryRu", errorId: "airportFormCountryRuError" },
        { id: "airportFormTimeZoneId", errorId: "airportFormTimeZoneIdError" }
    ];

    requiredFields.forEach(field => {
        const element = document.getElementById(field.id);
        if (!element.value.trim()) {
            document.getElementById(field.errorId).textContent = 
                window.translations?.airports_validation_required || "This field is required.";
            element.classList.add("error");
            hasError = true;
        }
    });

    if (hasError) {
        return;
    }

    // Prepare request data
    const requestData = {
        code,
        nameAz,
        nameEn,
        nameRu,
        cityAz,
        cityEn,
        cityRu,
        countryAz,
        countryEn,
        countryRu,
        timeZoneId
    };

    try {
        let response;
        if (currentEditingAirportId) {
            // Update existing airport
            response = await apiFetch(`/admin/airports/${currentEditingAirportId}`, {
                method: "PUT",
                body: JSON.stringify(requestData)
            });
        } else {
            // Create new airport
            response = await apiFetch("/admin/airports", {
                method: "POST",
                body: JSON.stringify(requestData)
            });
        }

        if (!response || !response.ok) {
            const errorData = await response?.json().catch(() => ({ message: "Unknown error" }));
            const errorMessage = errorData.message || (currentEditingAirportId ? 
                (window.translations?.airports_update_error || "Error updating airport.") :
                (window.translations?.airports_add_error || "Error creating airport."));
            showToast(errorMessage, 'error', 4000);
            return;
        }

        // Success
        const successMessage = currentEditingAirportId ?
            (window.translations?.airports_update_success || "Airport updated successfully.") :
            (window.translations?.airports_add_success || "Airport created successfully.");
        showToast(successMessage, 'success', 3000);

        // Close modal
        closeAddEditAirportModal();

        // Reload airports data
        airportsData = null;
        await loadAirportsData();

    } catch (error) {
        console.error("Failed to save airport:", error);
        const errorMessage = currentEditingAirportId ?
            (window.translations?.airports_update_error || "Error updating airport.") :
            (window.translations?.airports_add_error || "Error creating airport.");
        showToast(errorMessage, 'error', 4000);
    }
}

/* ═══════════════════════════════════════════════════════════════
   DELETE AIRPORT MODAL
   ═══════════════════════════════════════════════════════════════ */

let currentDeletingAirport = null;

function showDeleteAirportModal(airport) {
    currentDeletingAirport = airport;
    const modal = document.getElementById("deleteAirportModal");
    if (!modal) return;

    // Set airport name
    document.getElementById("deleteAirportName").textContent = `${airport.name} (${airport.code})`;

    // Show modal
    modal.style.display = "flex";

    // Apply translations
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
}

function closeDeleteAirportModal() {
    const modal = document.getElementById("deleteAirportModal");
    if (modal) {
        modal.style.display = "none";
    }
    currentDeletingAirport = null;
}

async function confirmDeleteAirport() {
    if (!currentDeletingAirport) return;

    try {
        const response = await apiFetch(`/admin/airports/${currentDeletingAirport.id}`, {
            method: "DELETE"
        });

        if (!response || !response.ok) {
            const errorData = await response?.json().catch(() => ({ message: "Unknown error" }));
            
            // Check if airport is in use (referenced by flights)
            if (response?.status === 400 || (errorData.message && errorData.message.toLowerCase().includes("flight"))) {
                const warningMessage = window.translations?.airports_delete_in_use || 
                     "Cannot delete airport that is currently referenced by flights or schedules.";
                showToast(warningMessage, 'error', 5000);
            } else {
                const errorMessage = errorData.message || 
                     (window.translations?.airports_delete_error || "Error deleting airport.");
                showToast(errorMessage, 'error', 4000);
            }
            return;
        }

        // Success
        const successMessage = window.translations?.airports_delete_success || "Airport deleted successfully.";
        showToast(successMessage, 'success', 3000);

        // Close modal
        closeDeleteAirportModal();

        // Reload airports data
        airportsData = null;
        await loadAirportsData();

    } catch (error) {
        console.error("Failed to delete airport:", error);
        const errorMessage = window.translations?.airports_delete_error || "Error deleting airport.";
        showToast(errorMessage, 'error', 4000);
    }
}

/* ═══════════════════════════════════════════════════════════════
   INITIALIZE AIRPORT MODALS
   ═══════════════════════════════════════════════════════════════ */

function initializeAirportModals() {
    // Add Airport button
    const addBtn = document.getElementById("addAirportBtn");
    if (addBtn) {
        addBtn.addEventListener("click", showAddAirportModal);
    }

    // Add/Edit Airport Modal - Close handlers
    const addEditModal = document.getElementById("addEditAirportModal");
    const closeAddEditBtn = document.getElementById("closeAddEditAirportModal");
    const cancelBtn = document.getElementById("cancelAirportFormBtn");
    const saveBtn = document.getElementById("saveAirportBtn");

    if (closeAddEditBtn) {
        closeAddEditBtn.addEventListener("click", closeAddEditAirportModal);
    }
    if (cancelBtn) {
        cancelBtn.addEventListener("click", closeAddEditAirportModal);
    }
    if (saveBtn) {
        saveBtn.addEventListener("click", saveAirport);
    }
    if (addEditModal) {
        addEditModal.addEventListener("click", (e) => {
            if (e.target === addEditModal) {
                closeAddEditAirportModal();
            }
        });
    }

    // Delete Airport Modal - Close handlers
    const deleteModal = document.getElementById("deleteAirportModal");
    const closeDeleteBtn = document.getElementById("closeDeleteAirportModal");
    const cancelDeleteBtn = document.getElementById("cancelDeleteAirportBtn");
    const confirmDeleteBtn = document.getElementById("confirmDeleteAirportBtn");

    if (closeDeleteBtn) {
        closeDeleteBtn.addEventListener("click", closeDeleteAirportModal);
    }
    if (cancelDeleteBtn) {
        cancelDeleteBtn.addEventListener("click", closeDeleteAirportModal);
    }
    if (confirmDeleteBtn) {
        confirmDeleteBtn.addEventListener("click", confirmDeleteAirport);
    }
    if (deleteModal) {
        deleteModal.addEventListener("click", (e) => {
            if (e.target === deleteModal) {
                closeDeleteAirportModal();
            }
        });
    }
}

// Initialize airports modal handlers on page load
document.addEventListener("DOMContentLoaded", () => {
    initializeAirportModals();
});

/* ═══════════════════════════════════════════════════════════════
   UPDATE DASHBOARD STATS ERROR MESSAGES
   ═══════════════════════════════════════════════════════════════ */

function updateDashboardStats() {
    // If stats show error, update error text to current language
    const totalUsers = document.getElementById("totalUsers");
    const totalFlights = document.getElementById("totalFlights");
    const totalAirports = document.getElementById("totalAirports");
    const totalAircrafts = document.getElementById("totalAircrafts");
    const totalBookings = document.getElementById("totalBookings");
    const currentBalance = document.getElementById("currentBalance");
    
    const errorText = (window.translations && window.translations.error) || "Error";
    
    if (totalUsers && totalUsers.textContent === "Error") {
        totalUsers.textContent = errorText;
    }
    if (totalFlights && totalFlights.textContent === "Error") {
        totalFlights.textContent = errorText;
    }
    if (totalAirports && totalAirports.textContent === "Error") {
        totalAirports.textContent = errorText;
    }
    if (totalAircrafts && totalAircrafts.textContent === "Error") {
        totalAircrafts.textContent = errorText;
    }
    if (totalBookings && totalBookings.textContent === "Error") {
        totalBookings.textContent = errorText;
    }
    if (currentBalance && currentBalance.textContent === "Error") {
        currentBalance.textContent = errorText;
    }
}

/* ═══════════════════════════════════════════════════════════════
   UPDATE SEARCH PLACEHOLDERS
   ═══════════════════════════════════════════════════════════════ */

function updateSearchPlaceholders() {
    const usersSearch = document.getElementById("usersSearch");
    const flightsSearch = document.getElementById("flightsSearch");
    const aircraftsSearch = document.getElementById("aircraftsSearch");
    const airportsSearch = document.getElementById("airportsSearchInput");
    
    if (usersSearch) {
        usersSearch.placeholder = window.translations?.users_search_placeholder || 
            "Search by name, code, email or phone...";
    }
    if (flightsSearch) {
        flightsSearch.placeholder = window.translations?.flights_search_placeholder || 
            "Search by flight, route or aircraft...";
    }
    if (aircraftsSearch) {
        aircraftsSearch.placeholder = window.translations?.aircrafts_search_placeholder || 
            "Search by aircraft model or manufacturer...";
    }
    if (airportsSearch) {
        airportsSearch.placeholder = window.translations?.airports_search_placeholder || 
            "Search by airport, IATA, country or city...";
    }
}

/* ═══════════════════════════════════════════════════════════════
   UPDATE AIRPORT STATUS TRANSLATIONS
   ═══════════════════════════════════════════════════════════════ */

function updateAirportStatusTranslations() {
    // Update all airport status badges with current language
    const statusElements = document.querySelectorAll(".airport-status");
    
    statusElements.forEach(statusElement => {
        const classList = Array.from(statusElement.classList);
        const statusClass = classList.find(cls => cls.startsWith("status-"));
        
        if (statusClass) {
            const status = statusClass.replace("status-", "");
            const statusKey = `airports_status_${status}`;
            if (window.translations && window.translations[statusKey]) {
                statusElement.textContent = window.translations[statusKey];
            }
        }
    });
}


/* ═══════════════════════════════════════════════════════════════
   RELOAD AIRPORTS FOR LANGUAGE CHANGE
   ═══════════════════════════════════════════════════════════════ */

async function reloadAirportsForLanguage() {
    // Only reload if airports section is active and data has been loaded
    const airportsSection = document.getElementById("airports-section");
    if (!airportsSection || !airportsSection.classList.contains("active")) {
        // If airports section was loaded before, clear the cache so it reloads with new language next time
        if (airportsData) {
            airportsData = null;
            filteredAirportsData = null;
        }
        return;
    }
    
    // If airports section is active, reload the data
    if (airportsData) {
        // Clear cache and reload
        airportsData = null;
        filteredAirportsData = null;
        await loadAirportsData();
    }
}


/* ═══════════════════════════════════════════════════════════════
   REPORTS SECTION
   ═══════════════════════════════════════════════════════════════ */

let reportsData = null;
let revenueChart = null;
let statusChart = null;

async function loadReports() {
    const dateFrom = document.getElementById("reportsDateFrom").value;
    const dateTo = document.getElementById("reportsDateTo").value;
    
    showReportsState("loading");
    
    try {
        let endpoint = "/admin/reports";
        const params = new URLSearchParams();
        
        if (dateFrom) params.append("dateFrom", dateFrom);
        if (dateTo) params.append("dateTo", dateTo);
        
        if (params.toString()) {
            endpoint += `?${params.toString()}`;
        }
        
        const response = await apiFetch(endpoint);
        
        if (!response || !response.ok) {
            console.error("Failed to load reports:", response?.status);
            showReportsState("error");
            return;
        }
        
        reportsData = await response.json();
        renderReports(reportsData);
        showReportsState("content");
        
        // Update last updated timestamp in 24-hour UTC+0 format
        const lastUpdated = document.getElementById("reportsLastUpdated");
        // Format: 2026-08-24 00:02:10 UTC+0
        const utcString = reportsData.generatedAt.replace('T', ' ').substring(0, 19) + ' UTC+0';
        
        // Use localized label
        const label = window.translations?.reports_last_updated || "Last updated";
        lastUpdated.innerHTML = `<span data-lang="reports_last_updated">${label}</span>: ${utcString}`;
        
    } catch (error) {
        console.error("Failed to load reports:", error);
        showReportsState("error");
    }
}

function showReportsState(state) {
    const loading = document.getElementById("reportsLoading");
    const error = document.getElementById("reportsError");
    const content = document.getElementById("reportsContent");
    
    if (loading) loading.style.display = "none";
    if (error) error.style.display = "none";
    if (content) content.style.display = "none";
    
    switch (state) {
        case "loading":
            if (loading) loading.style.display = "block";
            break;
        case "error":
            if (error) error.style.display = "block";
            break;
        case "content":
            if (content) content.style.display = "block";
            break;
    }
}

function renderReports(data) {
    // Booking Report
    document.getElementById("reportBookingTotal").textContent = data.bookingReport.totalBookings.toLocaleString();
    document.getElementById("reportBookingCheckedIn").textContent = data.bookingReport.checkedInBookings.toLocaleString();
    document.getElementById("reportBookingCancelled").textContent = data.bookingReport.cancelledBookings.toLocaleString();
    document.getElementById("reportBookingPending").textContent = data.bookingReport.pendingBookings.toLocaleString();
    
    // Revenue Report - use CurrencyService for conversion
    const currentCurrency = getFlightsAdminCurrency();
    const currencyMeta = window.CurrencyService ? CurrencyService.getMeta(currentCurrency) : { symbol: "$" };
    
    const formatCurrency = (usdAmount) => {
        if (window.CurrencyService) {
            return CurrencyService.format(usdAmount, currentCurrency);
        }
        return `$${usdAmount.toFixed(0)}`;
    };
    
    document.getElementById("reportRevenueIncome").textContent = formatCurrency(data.revenueReport.totalIncome);
    document.getElementById("reportRevenueRefunds").textContent = formatCurrency(data.revenueReport.totalRefunds);
    document.getElementById("reportRevenueBalance").textContent = formatCurrency(data.revenueReport.currentBalance);
    
    // Flight Report - same source as Dashboard (all flights, not date-filtered)
    document.getElementById("reportFlightTotal").textContent = data.flightReport.totalFlights.toLocaleString();
    document.getElementById("reportFlightScheduled").textContent = data.flightReport.scheduledFlights.toLocaleString();
    document.getElementById("reportFlightInProgress").textContent = data.flightReport.inProgressFlights.toLocaleString();
    document.getElementById("reportFlightCompleted").textContent = data.flightReport.completedFlights.toLocaleString();
    document.getElementById("reportFlightCancelled").textContent = data.flightReport.cancelledFlights.toLocaleString();
    
    // Passenger Report
    document.getElementById("reportPassengerTotal").textContent = data.passengerReport.totalPassengers.toLocaleString();
    
    // Airport Report
    document.getElementById("reportAirportTotal").textContent = data.airportReport.totalAirports.toLocaleString();
    document.getElementById("reportAirportActive").textContent = data.airportReport.activeAirports.toLocaleString();
    document.getElementById("reportAirportInactive").textContent = data.airportReport.inactiveAirports.toLocaleString();
    
    // Aircraft Report
    document.getElementById("reportAircraftTotal").textContent = data.aircraftReport.totalAircraft.toLocaleString();
    document.getElementById("reportAircraftActive").textContent = data.aircraftReport.activeAircraft.toLocaleString();
    document.getElementById("reportAircraftInactive").textContent = data.aircraftReport.inactiveAircraft.toLocaleString();
    
    // Render Charts with currency conversion
    renderRevenueChart(data.revenueByMonth, currentCurrency, currencyMeta.symbol);
    renderStatusChart(data.bookingsByStatus);
    
    // Render Tables with currency conversion
    renderTopFlightsTable(data.topFlights, currentCurrency);
    renderTopAirportsTable(data.topAirports, currentCurrency);
}

function renderRevenueChart(monthlyData, currentCurrency, currencySymbol) {
    const canvas = document.getElementById("revenueByMonthChart");
    const ctx = canvas.getContext("2d");
    
    // Destroy existing chart
    if (revenueChart) {
        revenueChart.destroy();
    }
    
    // Get date range from inputs to generate complete month range
    const dateFromInput = document.getElementById("reportsDateFrom");
    const dateToInput = document.getElementById("reportsDateTo");
    
    let completeMonthlyData = monthlyData;
    
    if (dateFromInput && dateToInput && dateFromInput.value && dateToInput.value) {
        const dateFrom = new Date(dateFromInput.value);
        const dateTo = new Date(dateToInput.value);
        
        // Generate complete month range between from and to dates
        const allMonths = [];
        const currentDate = new Date(dateFrom.getFullYear(), dateFrom.getMonth(), 1);
        const endDate = new Date(dateTo.getFullYear(), dateTo.getMonth(), 1);
        
        while (currentDate <= endDate) {
            const year = currentDate.getFullYear();
            const month = currentDate.getMonth() + 1; // 1-12
            
            // Check if this month has revenue data from backend
            const existingData = monthlyData.find(m => 
                (m.year || m.Year) === year && (m.month || m.Month) === month
            );
            
            if (existingData) {
                // Use existing revenue data
                allMonths.push(existingData);
            } else {
                // Create month with $0.00 revenue
                allMonths.push({
                    year: year,
                    month: month,
                    revenue: 0,
                    bookingCount: 0,
                    monthName: `Month ${month} ${year}` // Fallback, will be localized
                });
            }
            
            // Move to next month
            currentDate.setMonth(currentDate.getMonth() + 1);
        }
        
        completeMonthlyData = allMonths;
    }
    
    // Function to localize month names using numeric values
    const localizeMonthName = (monthData) => {
        // Use the numeric month and year values (check both camelCase and PascalCase)
        const monthIndex = monthData.month || monthData.Month; // 1-12
        const year = monthData.year || monthData.Year;
        
        // Map month number to month name key
        const monthKeys = [
            'january', 'february', 'march', 'april', 'may', 'june',
            'july', 'august', 'september', 'october', 'november', 'december'
        ];
        
        const monthKey = monthKeys[monthIndex - 1]; // Convert 1-12 to 0-11 index
        
        // Get localized month name
        const monthNames = window.translations?.month_names;
        
        if (monthNames && monthNames[monthKey] && monthIndex && year) {
            return `${monthNames[monthKey]} ${year}`;
        }
        
        // Fallback: try to parse the backend's monthName if numeric values fail
        const backendMonthName = monthData.monthName || monthData.MonthName;
        if (backendMonthName) {
            // Extract year from the backend string (e.g., "Avqust 2026" -> "2026")
            const backendParts = backendMonthName.split(' ');
            const backendYear = backendParts[backendParts.length - 1];
            
            if (monthNames && monthNames[monthKey] && monthIndex) {
                return `${monthNames[monthKey]} ${backendYear}`;
            }
        }
        
        // Final fallback to original backend string
        return backendMonthName || 'Unknown';
    };
    
    // Use complete monthly data (includes $0.00 months)
    const localizedLabels = completeMonthlyData.map(m => localizeMonthName(m));
    const usdData = completeMonthlyData.map(m => m.revenue || 0);
    
    // Get exchange rate for Y-axis label conversion only
    let exchangeRate = 1;
    if (window.CurrencyService && currentCurrency !== "USD") {
        // Convert $1 to get the exchange rate
        exchangeRate = CurrencyService.convert(1, currentCurrency);
    }
    
    revenueChart = new Chart(ctx, {
        type: 'line',
        data: {
            labels: localizedLabels,
            datasets: [{
                label: window.translations?.reports_chart_revenue_date || 'Revenue',
                data: usdData, // Keep original USD values for chart positioning
                borderColor: '#1a73e8',
                backgroundColor: 'rgba(26, 115, 232, 0.1)',
                tension: 0.4,
                fill: true
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: true,
            scales: {
                x: {
                    // Enable horizontal scrolling when there are many months
                    ticks: {
                        maxTicksLimit: 12, // Show max 12 labels at once
                        maxRotation: 45,
                        minRotation: 0
                    }
                },
                y: {
                    beginAtZero: true,
                    ticks: {
                        callback: function(value) {
                            // Convert Y-axis labels only (value is in USD)
                            const convertedValue = value * exchangeRate;
                            return currencySymbol + convertedValue.toLocaleString(undefined, {
                                minimumFractionDigits: 2,
                                maximumFractionDigits: 2
                            });
                        }
                    }
                }
            },
            plugins: {
                legend: {
                    display: false
                },
                tooltip: {
                    callbacks: {
                        label: function(context) {
                            // Convert the USD value for tooltip display
                            const usdValue = context.parsed.y;
                            const convertedValue = usdValue * exchangeRate;
                            return `${currencySymbol}${convertedValue.toFixed(2)}`;
                        }
                    }
                }
            },
            // Enable pan and zoom for horizontal scrolling
            interaction: {
                intersect: false,
                mode: 'index'
            }
        }
    });
}

function renderStatusChart(statusData) {
    const canvas = document.getElementById("bookingStatusChart");
    const ctx = canvas.getContext("2d");
    
    // Destroy existing chart
    if (statusChart) {
        statusChart.destroy();
    }
    
    // Check for empty data and show localized message
    if (!statusData || statusData.length === 0) {
        // Hide the chart canvas and show empty state
        canvas.style.display = 'none';
        
        // Look for or create empty state container
        let emptyStateContainer = document.getElementById("bookingStatusChartEmpty");
        if (!emptyStateContainer) {
            emptyStateContainer = document.createElement("div");
            emptyStateContainer.id = "bookingStatusChartEmpty";
            emptyStateContainer.style.cssText = `
                display: flex;
                align-items: center;
                justify-content: center;
                height: 200px;
                color: var(--text-secondary);
                font-style: italic;
            `;
            canvas.parentNode.appendChild(emptyStateContainer);
        }
        
        const noReservationsMessage = window.translations?.reports_no_reservations || "NO RESERVATIONS";
        emptyStateContainer.textContent = noReservationsMessage;
        emptyStateContainer.style.display = 'flex';
        return;
    }
    
    // Show chart and hide empty state if data exists
    canvas.style.display = 'block';
    const emptyStateContainer = document.getElementById("bookingStatusChartEmpty");
    if (emptyStateContainer) {
        emptyStateContainer.style.display = 'none';
    }
    
    const colors = {
        'CheckedIn': '#1a73e8',  // mavi
        'Cancelled': '#FF0000',  // qırmızı
        'Pending': '#34a853'     // yaşıl
    };
    
    // Localize status labels
    const t = window.translations || {};
    const localizedLabels = statusData.map(s => {
        const statusKey = `bookings_status_${s.status.toLowerCase()}`;
        return t[statusKey] || s.status;
    });
    
    statusChart = new Chart(ctx, {
        type: 'doughnut',
        data: {
            labels: localizedLabels,
            datasets: [{
                data: statusData.map(s => s.count),
                backgroundColor: statusData.map(s => colors[s.status] || '#5f6368'),
                borderWidth: 2,
                borderColor: '#ffffff'
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: true,
            plugins: {
                legend: {
                    position: 'bottom'
                },
                tooltip: {
                    callbacks: {
                        label: function(context) {
                            const label = context.label || '';
                            const value = context.parsed || 0;
                            const percentage = statusData[context.dataIndex].percentage.toFixed(1);
                            return `${label}: ${value} (${percentage}%)`;
                        }
                    }
                }
            }
        }
    });
}

function renderTopFlightsTable(flights, currentCurrency = 'USD') {
    const tbody = document.getElementById("topFlightsTableBody");
    tbody.innerHTML = "";
    
    if (!flights || flights.length === 0) {
        const row = document.createElement("tr");
        const noDataMessage = window.translations?.reports_no_data || "No data available";
        row.innerHTML = `<td colspan="5" style="text-align: center; color: var(--text-secondary);">${noDataMessage}</td>`;
        tbody.appendChild(row);
        return;
    }
    
    const formatCurrency = (usdAmount) => {
        if (window.CurrencyService) {
            return CurrencyService.format(usdAmount, currentCurrency);
        }
        return `$${usdAmount.toFixed(0)}`;
    };
    
    flights.forEach((flight, index) => {
        const row = document.createElement("tr");
        row.innerHTML = `
            <td style="text-align: center; color: var(--text-secondary);">${index + 1}</td>
            <td><strong>${flight.flightNumber}</strong></td>
            <td>${flight.route}</td>
            <td style="text-align: center;">${flight.bookingCount}</td>
            <td style="text-align: right;"><strong style="color: var(--secondary-color);">${formatCurrency(flight.revenue)}</strong></td>
        `;
        tbody.appendChild(row);
    });
}

function renderTopAirportsTable(airports, currentCurrency = 'USD') {
    const tbody = document.getElementById("topAirportsTableBody");
    tbody.innerHTML = "";
    
    if (!airports || airports.length === 0) {
        const row = document.createElement("tr");
        const noDataMessage = window.translations?.reports_no_data || "No data available";
        row.innerHTML = `<td colspan="5" style="text-align: center; color: var(--text-secondary);">${noDataMessage}</td>`;
        tbody.appendChild(row);
        return;
    }
    
    const formatCurrency = (usdAmount) => {
        if (window.CurrencyService) {
            return CurrencyService.format(usdAmount, currentCurrency);
        }
        return `$${usdAmount.toFixed(0)}`;
    };
    
    const t = window.translations || {};
    const currentLang = localStorage.getItem("language") || "en";
    
    airports.forEach((airport, index) => {
        // Try to get localized airport name based on current language
        const airportKey = `airport_${airport.airportCode.toLowerCase()}`;
        const localizedName = t[airportKey] || airport.airportName;
        
        const row = document.createElement("tr");
        row.innerHTML = `
            <td style="text-align: center; color: var(--text-secondary);">${index + 1}</td>
            <td><strong>${airport.airportCode}</strong> - ${localizedName}</td>
            <td style="text-align: center;">${airport.flightCount}</td>
            <td style="text-align: center;">${airport.passengerCount.toLocaleString()}</td>
            <td style="text-align: right;"><strong style="color: var(--secondary-color);">${formatCurrency(airport.revenue)}</strong></td>
        `;
        tbody.appendChild(row);
    });
}

// Initialize Reports section
function initializeReports() {
    // Set default date range dynamically: (today - 1 year) to (today + 1 year)
    const today = new Date();
    const oneYearAgo = new Date(today);
    oneYearAgo.setFullYear(today.getFullYear() - 1);
    const oneYearFromToday = new Date(today);
    oneYearFromToday.setFullYear(today.getFullYear() + 1);
    
    // Format dates as YYYY-MM-DD for HTML date inputs
    const formatDate = (date) => {
        return date.toISOString().split('T')[0];
    };
    
    const dateFromInput = document.getElementById("reportsDateFrom");
    const dateToInput = document.getElementById("reportsDateTo");
    
    if (dateFromInput) {
        dateFromInput.value = formatDate(oneYearAgo); // From: today - 1 year
        // Auto-refresh on date change
        dateFromInput.addEventListener("change", loadReports);
    }
    if (dateToInput) {
        dateToInput.value = formatDate(oneYearFromToday); // To: today + 1 year
        // Auto-refresh on date change
        dateToInput.addEventListener("change", loadReports);
    }
    
    // Export button handlers
    const exportPdfBtn = document.getElementById("exportPdfBtn");
    const exportExcelBtn = document.getElementById("exportExcelBtn");
    const printBtn = document.getElementById("printReportBtn");
    
    if (exportPdfBtn) {
        exportPdfBtn.addEventListener("click", exportReportsPDF);
    }
    if (exportExcelBtn) {
        exportExcelBtn.addEventListener("click", exportReportsExcel);
    }
    if (printBtn) {
        printBtn.addEventListener("click", printReports);
    }
    
    // Initialize currency switcher
    initializeReportsCurrencySwitcher();

    // Auto-load reports on initialization
    loadReports();
}

// Export functions (placeholders for now)
function exportReportsPDF() {
    alert("PDF export will be implemented with jsPDF library");
}

function exportReportsExcel() {
    alert("Excel export will be implemented with SheetJS library");
}

function printReports() {
    window.print();
}

// Add to navigation handler
document.addEventListener("DOMContentLoaded", () => {
    // Existing initialization...
    initializeReports();
});

/* ═══════════════════════════════════════════════════════════════
   SETTINGS SECTION
   ═══════════════════════════════════════════════════════════════ */

let settingsData = null;
let originalProfileData = null;

async function loadSettings() {
    // If already loaded, just populate forms
    if (settingsData) {
        populateSettingsForms(settingsData);
        return;
    }

    try {
        const response = await apiFetch("/admin/settings");
        
        if (!response || !response.ok) {
            console.error("Failed to load settings:", response?.status);
            const errorMessage = window.translations?.settings_error || "Error loading settings.";
            showToast(errorMessage, 'error', 4000);
            return;
        }

        settingsData = await response.json();
        populateSettingsForms(settingsData);
        
    } catch (error) {
        console.error("Failed to load settings:", error);
        const errorMessage = window.translations?.settings_error || "Error loading settings.";
        showToast(errorMessage, 'error', 4000);
    }
}

function populateSettingsForms(data) {
    // Admin Profile
    document.getElementById("profile-firstname").value = data.profile.firstName || "";
    document.getElementById("profile-lastname").value = data.profile.lastName || "";
    document.getElementById("profile-email").value = data.profile.email || "";
    document.getElementById("profile-phone").value = data.profile.phone || "";

    // Store original profile values for change detection
    originalProfileData = {
        firstName: data.profile.firstName || "",
        lastName: data.profile.lastName || "",
        email: data.profile.email || "",
        phone: data.profile.phone || ""
    };

    // Update localStorage with backend data
    const currentUser = JSON.parse(localStorage.getItem("current_user") || "{}");
    currentUser.fullName = `${data.profile.firstName || ""} ${data.profile.lastName || ""}`.trim();
    currentUser.firstName = data.profile.firstName || "";
    currentUser.lastName = data.profile.lastName || "";
    currentUser.email = data.profile.email || "";
    currentUser.phone = data.profile.phone || "";
    localStorage.setItem("current_user", JSON.stringify(currentUser));
    
    // Update navbar with fresh backend data
    initializeAccountInfo();

    // Set Save Profile button to disabled initially
    toggleProfileSaveButton();
    
    // Initialize real-time validation for email and phone
    initializeProfileValidation();

    // Reservation Rules
    document.getElementById("refund-over7d").value = data.reservationRules.refundOver7Days || 100;
    document.getElementById("refund-24h7d").value = data.reservationRules.refund24hTo7d || 80;
    document.getElementById("refund-3h24h").value = data.reservationRules.refund3hTo24h || 50;
    // NOTE: Cancellation settings removed - now using fixed rules

    // Load exchange rates
    loadExchangeRates();
}

// Debounce helper function
let emailValidationTimeout;
let phoneValidationTimeout;

// Validate email availability
async function validateEmailAvailability() {
    const emailInput = document.getElementById("profile-email");
    const emailError = document.getElementById("profileEmailError");
    const t = window.translations || {};
    
    if (!emailInput || !emailError) return;
    
    const email = emailInput.value.trim();
    
    // Clear error if email is empty or same as original
    if (!email || (originalProfileData && email === originalProfileData.email)) {
        emailError.textContent = "";
        emailError.classList.remove("visible");
        toggleProfileSaveButton();
        return;
    }
    
    // Basic email format validation
    const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    if (!emailRegex.test(email)) {
        // Don't show duplicate error for invalid format
        emailError.textContent = "";
        emailError.classList.remove("visible");
        toggleProfileSaveButton();
        return;
    }
    
    try {
        const token = localStorage.getItem("access_token");
        const response = await fetch(`${API_BASE}/admin/settings/check-email?email=${encodeURIComponent(email)}`, {
            headers: {
                "Authorization": `Bearer ${token}`
            }
        });
        
        if (!response.ok) {
            console.error("[Email Validation] Server error:", response.status);
            return;
        }
        
        const result = await response.json();
        
        if (result.isAvailable === false) {
            emailError.textContent = t.settings_profile_email_duplicate || "Email address is already in use.";
            emailError.classList.add("visible");
        } else {
            emailError.textContent = "";
            emailError.classList.remove("visible");
        }
        
        toggleProfileSaveButton();
    } catch (error) {
        console.error("[Email Validation] Error:", error);
    }
}

// Validate phone availability
async function validatePhoneAvailability() {
    const phoneInput = document.getElementById("profile-phone");
    const phoneError = document.getElementById("profilePhoneError");
    const t = window.translations || {};
    
    if (!phoneInput || !phoneError) return;
    
    const phone = phoneInput.value.trim();
    
    // Clear error if phone is empty or same as original
    if (!phone || (originalProfileData && phone === originalProfileData.phone)) {
        phoneError.textContent = "";
        phoneError.classList.remove("visible");
        toggleProfileSaveButton();
        return;
    }
    
    try {
        const token = localStorage.getItem("access_token");
        const response = await fetch(`${API_BASE}/admin/settings/check-phone?phone=${encodeURIComponent(phone)}`, {
            headers: {
                "Authorization": `Bearer ${token}`
            }
        });
        
        if (!response.ok) {
            console.error("[Phone Validation] Server error:", response.status);
            return;
        }
        
        const result = await response.json();
        
        if (result.isAvailable === false) {
            phoneError.textContent = t.settings_profile_phone_duplicate || "Phone number is already in use.";
            phoneError.classList.add("visible");
        } else {
            phoneError.textContent = "";
            phoneError.classList.remove("visible");
        }
        
        toggleProfileSaveButton();
    } catch (error) {
        console.error("[Phone Validation] Error:", error);
    }
}

// Initialize profile validation listeners
function initializeProfileValidation() {
    const emailInput = document.getElementById("profile-email");
    const phoneInput = document.getElementById("profile-phone");
    
    if (emailInput) {
        emailInput.addEventListener("input", () => {
            clearTimeout(emailValidationTimeout);
            emailValidationTimeout = setTimeout(validateEmailAvailability, 500);
        });
        
        emailInput.addEventListener("blur", validateEmailAvailability);
    }
    
    if (phoneInput) {
        phoneInput.addEventListener("input", () => {
            clearTimeout(phoneValidationTimeout);
            phoneValidationTimeout = setTimeout(validatePhoneAvailability, 500);
        });
        
        phoneInput.addEventListener("blur", validatePhoneAvailability);
    }
}

function checkProfileChanges() {
    if (!originalProfileData) return false;

    const currentFirstName = document.getElementById("profile-firstname").value.trim();
    const currentLastName = document.getElementById("profile-lastname").value.trim();
    const currentEmail = document.getElementById("profile-email").value.trim();
    const currentPhone = document.getElementById("profile-phone").value.trim();

    return (
        currentFirstName !== originalProfileData.firstName ||
        currentLastName !== originalProfileData.lastName ||
        currentEmail !== originalProfileData.email ||
        currentPhone !== originalProfileData.phone
    );
}

function toggleProfileSaveButton() {
    const profileForm = document.getElementById("profileForm");
    if (!profileForm) return;

    const saveButton = profileForm.querySelector('button[type="submit"]');
    if (!saveButton) return;

    const hasChanges = checkProfileChanges();
    
    // Check if there are any validation errors
    const emailError = document.getElementById("profileEmailError");
    const phoneError = document.getElementById("profilePhoneError");
    
    const hasEmailError = emailError && emailError.classList.contains("visible");
    const hasPhoneError = phoneError && phoneError.classList.contains("visible");
    
    // Disable button if no changes OR if there are validation errors
    saveButton.disabled = !hasChanges || hasEmailError || hasPhoneError;
}

/* ═══════════════════════════════════════════════════════════════
   EXCHANGE RATES
   ═══════════════════════════════════════════════════════════════ */

// Load exchange rates from backend
async function loadExchangeRates() {
    try {
        const aznInput = document.getElementById("exchangeRateAZN");
        const eurInput = document.getElementById("exchangeRateEUR");
        
        // Exit gracefully if inputs don't exist (not on Settings page)
        if (!aznInput || !eurInput) {
            console.warn("[loadExchangeRates] Exchange rate inputs not found. Skipping load.");
            return;
        }
        
        const rates = await ExchangeRatesAPI.get();
        
        if (!rates || rates.usdToAzn == null || rates.usdToEur == null) {
            console.warn("[loadExchangeRates] Invalid rate data received from backend.");
            return;
        }
        
        // Populate form fields
        aznInput.value = rates.usdToAzn.toFixed(4);
        eurInput.value = rates.usdToEur.toFixed(4);
        
    } catch (error) {
        console.error("Failed to load exchange rates:", error);
        const errorMessage = window.translations?.exchange_rates_load_error || "Error loading exchange rates.";
        showToast(errorMessage, 'error', 4000);
    }
}

// Exchange Rates Form Submit
async function updateExchangeRates(event) {
    event.preventDefault();

    const aznInput = document.getElementById("exchangeRateAZN");
    const eurInput = document.getElementById("exchangeRateEUR");
    
    if (!aznInput || !eurInput) {
        console.error("[updateExchangeRates] Exchange rate inputs not found.");
        return;
    }

    const aznRate = parseFloat(aznInput.value);
    const eurRate = parseFloat(eurInput.value);

    // Validate rates
    if (isNaN(aznRate) || aznRate <= 0) {
        showToast(window.translations?.exchange_rates_invalid_azn || "Invalid AZN exchange rate.", 'error', 4000);
        return;
    }

    if (isNaN(eurRate) || eurRate <= 0) {
        showToast(window.translations?.exchange_rates_invalid_eur || "Invalid EUR exchange rate.", 'error', 4000);
        return;
    }

    try {
        await ExchangeRatesAPI.update({
            usdToAzn: aznRate,
            usdToEur: eurRate
        });

        // Success
        const successMessage = window.translations?.exchange_rates_updated || "Exchange rates updated successfully.";
        showToast(successMessage, 'success', 3000);

        // Reload currency service to pick up new rates
        if (window.CurrencyService && typeof window.CurrencyService.reload === "function") {
            await window.CurrencyService.reload();
        }

        // Update original values and re-disable button
        updateOriginalExchangeRatesData();
        const exchangeRatesSaveBtn = document.querySelector("#exchangeRatesForm button[type='submit']");
        if (exchangeRatesSaveBtn) {
            exchangeRatesSaveBtn.disabled = true;
            exchangeRatesSaveBtn.style.cursor = "not-allowed";
        }

    } catch (error) {
        console.error("Failed to update exchange rates:", error);
        const errorMessage = window.translations?.exchange_rates_update_error || "Error updating exchange rates.";
        showToast(errorMessage, 'error', 4000);
    }
}

// Profile Form Submit
async function updateProfile(event) {
    event.preventDefault();

    const emailInput = document.getElementById("profile-email");
    const phoneInput = document.getElementById("profile-phone");
    
    const formData = {
        firstName: document.getElementById("profile-firstname").value.trim(),
        lastName: document.getElementById("profile-lastname").value.trim(),
        email: emailInput.value.trim(),
        phone: phoneInput.value.trim()
    };

    // Validate required fields
    if (!formData.firstName || !formData.lastName || !formData.email) {
        showToast(window.translations?.settings_profile_required || "First name, last name, and email are required.", 'error', 4000);
        return;
    }

    // Check if email or phone have errors from backend validation
    const emailError = document.getElementById("profileEmailError");
    const phoneError = document.getElementById("profilePhoneError");
    
    if (emailError && emailError.classList.contains("visible")) {
        showToast(window.translations?.settings_profile_email_taken || "This email address belongs to another user.", 'error', 4000);
        return;
    }
    
    if (phoneError && phoneError.classList.contains("visible")) {
        showToast(window.translations?.settings_profile_phone_taken || "This phone number belongs to another user.", 'error', 4000);
        return;
    }

    try {
        const response = await apiFetch("/admin/settings/profile", {
            method: "PUT",
            body: JSON.stringify(formData)
        });

        if (!response || !response.ok) {
            const errorData = await response?.json().catch(() => ({ message: "Unknown error" }));
            const errorMessage = errorData.message || window.translations?.settings_update_error || "Error updating profile.";
            showToast(errorMessage, 'error', 4000);
            return;
        }

        // Success
        const successMessage = window.translations?.settings_profile_updated || "Profile updated successfully.";
        showToast(successMessage, 'success', 3000);

        // Update settingsData cache
        if (settingsData) {
            settingsData.profile = formData;
        }

        // Update original profile data after successful save
        originalProfileData = { ...formData };

        // Update current user info in localStorage with the new backend values
        const currentUser = JSON.parse(localStorage.getItem("current_user") || "{}");
        currentUser.fullName = `${formData.firstName} ${formData.lastName}`;
        currentUser.firstName = formData.firstName;
        currentUser.lastName = formData.lastName;
        currentUser.email = formData.email;
        currentUser.phone = formData.phone;
        localStorage.setItem("current_user", JSON.stringify(currentUser));
        
        // Update navbar immediately without page refresh
        initializeAccountInfo();

        // Disable save button now that changes are saved
        toggleProfileSaveButton();

    } catch (error) {
        console.error("Failed to update profile:", error);
        const errorMessage = window.translations?.settings_update_error || "Error updating profile.";
        showToast(errorMessage, 'error', 4000);
    }
}

// Validate email against backend (check if already taken by another user)
async function validateProfileEmail(email) {
    const emailError = document.getElementById("profileEmailError");
    const emailInput = document.getElementById("profile-email");
    
    // Clear previous error
    if (emailError) {
        emailError.textContent = "";
        emailError.classList.remove("visible");
    }
    if (emailInput) {
        emailInput.classList.remove("error");
    }
    
    // Skip validation if email is empty or unchanged
    if (!email || email === originalProfileData.email) {
        return true;
    }
    
    try {
        const response = await apiFetch(`/auth/check-email?email=${encodeURIComponent(email)}`);
        
        if (!response || !response.ok) {
            // If endpoint doesn't exist or fails, allow the change
            console.warn("[Profile Validation] Email check endpoint failed, allowing change");
            return true;
        }
        
        const data = await response.json();
        
        // If email is taken (exists: true), show error
        if (data.exists) {
            const errorMessage = window.translations?.settings_profile_email_taken || 
                "This email address belongs to another user.";
            
            if (emailError) {
                emailError.textContent = errorMessage;
                emailError.classList.add("visible");
            }
            if (emailInput) {
                emailInput.classList.add("error");
            }
            
            return false;
        }
        
        return true;
        
    } catch (error) {
        console.error("[Profile Validation] Email check error:", error);
        // On error, allow the change (fail open)
        return true;
    }
}

// Validate phone against backend (check if already taken by another user)
async function validateProfilePhone(phone) {
    const phoneError = document.getElementById("profilePhoneError");
    const phoneInput = document.getElementById("profile-phone");
    
    // Clear previous error
    if (phoneError) {
        phoneError.textContent = "";
        phoneError.classList.remove("visible");
    }
    if (phoneInput) {
        phoneInput.classList.remove("error");
    }
    
    // Skip validation if phone is empty or unchanged
    if (!phone || phone === originalProfileData.phone) {
        return true;
    }
    
    try {
        const response = await apiFetch(`/auth/check-phone?phone=${encodeURIComponent(phone)}`);
        
        if (!response || !response.ok) {
            // If endpoint doesn't exist or fails, allow the change
            console.warn("[Profile Validation] Phone check endpoint failed, allowing change");
            return true;
        }
        
        const data = await response.json();
        
        // If phone is taken (exists: true), show error
        if (data.exists) {
            const errorMessage = window.translations?.settings_profile_phone_taken || 
                "This phone number belongs to another user.";
            
            if (phoneError) {
                phoneError.textContent = errorMessage;
                phoneError.classList.add("visible");
            }
            if (phoneInput) {
                phoneInput.classList.add("error");
            }
            
            return false;
        }
        
        return true;
        
    } catch (error) {
        console.error("[Profile Validation] Phone check error:", error);
        // On error, allow the change (fail open)
        return true;
    }
}

// ═══════════════════════════════════════════════════════════════
//  PASSWORD VALIDATION (Admin Settings)
// ═══════════════════════════════════════════════════════════════

const ADMIN_PASSWORD_SPECIAL_RE = /[!@#$%^&*()\-_+=]/;
const ADMIN_PASSWORD_RULES = [
    { id: "admin-rule-length", test: (v) => v.length >= 8 },
    { id: "admin-rule-upper", test: (v) => /[A-Z]/.test(v) },
    { id: "admin-rule-lower", test: (v) => /[a-z]/.test(v) },
    { id: "admin-rule-digit", test: (v) => /\d/.test(v) },
    { id: "admin-rule-special", test: (v) => ADMIN_PASSWORD_SPECIAL_RE.test(v) }
];

// Helper functions for password validation
function setPasswordFieldError(elementId, message) {
    const el = document.getElementById(elementId);
    if (!el) return;
    el.textContent = message;
    el.style.display = message ? "block" : "none";
    el.classList.add("visible");
}

function clearPasswordFieldError(elementId) {
    const el = document.getElementById(elementId);
    if (!el) return;
    el.textContent = "";
    el.style.display = "none";
    el.classList.remove("visible");
}

// Update password rules checklist live
function updateAdminPasswordRules(value) {
    const rulesContainer = document.getElementById("adminPasswordRules");
    if (!rulesContainer) return;
    
    ADMIN_PASSWORD_RULES.forEach(rule => {
        const li = document.getElementById(rule.id);
        if (!li) return;
        
        const pass = rule.test(value);
        li.classList.toggle("rule-pass", pass);
        li.classList.toggle("rule-fail", value.length > 0 && !pass);
        
        // Update icon: ☑ when pass, ☐ otherwise
        const icon = pass ? "☑" : "☐";
        const span = li.querySelector("span");
        if (span) {
            const langKey = span.getAttribute("data-lang");
            const text = span.textContent;
            li.innerHTML = `${icon} <span ${langKey ? `data-lang="${langKey}"` : ""}>${text}</span>`;
        }
    });
    
    // Update password button state
    updatePasswordButtonState();
}

// Check if all password rules pass
function allAdminPasswordRulesPass(value) {
    return ADMIN_PASSWORD_RULES.every(rule => rule.test(value));
}

// Debounced backend current password verification
let _adminVerifyPasswordTimeout = null;
let _adminCurrentPasswordValid = false;

async function verifyAdminCurrentPassword(password) {
    const t = window.translations || {};
    
    if (!password) {
        clearPasswordFieldError("errorPasswordCurrent");
        _adminCurrentPasswordValid = false;
        updatePasswordButtonState();
        return;
    }

    try {
        // Call backend to verify current password
        const response = await apiFetch("/auth/verify-password", {
            method: "POST",
            body: JSON.stringify({ password })
        });

        if (response && response.ok) {
            const result = await response.json();
            if (result.valid) {
                clearPasswordFieldError("errorPasswordCurrent");
                _adminCurrentPasswordValid = true;
            } else {
                setPasswordFieldError("errorPasswordCurrent", t.settings_password_current_wrong || "The current password is incorrect.");
                _adminCurrentPasswordValid = false;
            }
        } else {
            setPasswordFieldError("errorPasswordCurrent", t.settings_password_current_wrong || "The current password is incorrect.");
            _adminCurrentPasswordValid = false;
        }
    } catch (error) {
        console.error("Failed to verify password:", error);
        setPasswordFieldError("errorPasswordCurrent", t.settings_password_current_wrong || "The current password is incorrect.");
        _adminCurrentPasswordValid = false;
    }
    
    updatePasswordButtonState();
}

// Check if new password is same as current password
function checkAdminSamePassword(currentPassword, newPassword) {
    const t = window.translations || {};
    
    // Only check if current password is validated and new password is entered
    if (!_adminCurrentPasswordValid || !newPassword) {
        return;
    }
    
    if (currentPassword === newPassword) {
        setPasswordFieldError("errorPasswordNew", t.settings_password_same || "Your new password cannot be the same as your current password.");
        return false;
    } else {
        // Only clear if not showing prerequisite message
        const errorEl = document.getElementById("errorPasswordNew");
        if (errorEl && errorEl.textContent !== (t.settings_password_prerequisite || "Please enter your current password first.")) {
            clearPasswordFieldError("errorPasswordNew");
        }
        return true;
    }
}

// Validate password match
function validateAdminPasswordMatch() {
    const t = window.translations || {};
    const newPasswordInput = document.getElementById("password-new");
    const confirmPasswordInput = document.getElementById("password-confirm");
    
    if (!confirmPasswordInput.value) {
        clearPasswordFieldError("errorPasswordConfirm");
        updatePasswordButtonState();
        return;
    }
    
    if (newPasswordInput.value !== confirmPasswordInput.value) {
        setPasswordFieldError("errorPasswordConfirm", t.settings_password_mismatch || "New passwords do not match.");
    } else {
        clearPasswordFieldError("errorPasswordConfirm");
    }
    
    updatePasswordButtonState();
}

// Update password button state based on all validations
function updatePasswordButtonState() {
    const currentPasswordInput = document.getElementById("password-current");
    const newPasswordInput = document.getElementById("password-new");
    const confirmPasswordInput = document.getElementById("password-confirm");
    const passwordSubmitBtn = document.querySelector("#passwordForm button[type='submit']");
    
    if (!passwordSubmitBtn) return;
    
    // Step 1: Current password must be valid
    const currentValid = _adminCurrentPasswordValid;
    
    // Step 2: New password fields enabled only if current is valid
    if (newPasswordInput) {
        newPasswordInput.disabled = !currentValid;
    }
    
    // Step 3: All password rules must pass for new password
    const rulesPass = allAdminPasswordRulesPass(newPasswordInput?.value || '');
    
    // Step 4: New password must be different from current
    const passwordsDifferent = currentPasswordInput?.value !== newPasswordInput?.value;
    
    // Step 5: Confirm field enabled only if new password is valid and different
    const confirmEnabled = currentValid && rulesPass && passwordsDifferent;
    if (confirmPasswordInput) {
        confirmPasswordInput.disabled = !confirmEnabled;
    }
    
    // Step 6: Passwords must match
    const passwordsMatch = newPasswordInput?.value && confirmPasswordInput?.value && 
                           newPasswordInput.value === confirmPasswordInput.value;
    
    // Step 7: All validations must pass to enable submit
    const allFieldsFilled = currentPasswordInput?.value && newPasswordInput?.value && confirmPasswordInput?.value;
    const shouldEnable = allFieldsFilled && currentValid && rulesPass && passwordsDifferent && passwordsMatch;
    
    passwordSubmitBtn.disabled = !shouldEnable;
}

// Password Form Submit
async function changePassword(event) {
    event.preventDefault();
    const t = window.translations || {};

    const currentPassword = document.getElementById("password-current").value;
    const newPassword = document.getElementById("password-new").value;
    const confirmPassword = document.getElementById("password-confirm").value;

    // Clear all previous errors
    clearPasswordFieldError("errorPasswordCurrent");
    clearPasswordFieldError("errorPasswordNew");
    clearPasswordFieldError("errorPasswordConfirm");

    let hasError = false;

    // Validate current password is verified
    if (!_adminCurrentPasswordValid) {
        setPasswordFieldError("errorPasswordCurrent", t.settings_password_current_wrong || "The current password is incorrect.");
        hasError = true;
    }

    // Validate new password passes all rules
    if (!allAdminPasswordRulesPass(newPassword)) {
        setPasswordFieldError("errorPasswordNew", t.rule_min_length || "Password does not meet requirements.");
        hasError = true;
    }

    // Check if new password is same as current
    if (currentPassword === newPassword) {
        setPasswordFieldError("errorPasswordNew", t.settings_password_same || "Your new password cannot be the same as your current password.");
        hasError = true;
    }

    // Validate passwords match
    if (newPassword !== confirmPassword) {
        setPasswordFieldError("errorPasswordConfirm", t.settings_password_mismatch || "New passwords do not match.");
        hasError = true;
    }

    if (hasError) {
        return;
    }

    const formData = {
        currentPassword,
        newPassword,
        confirmPassword
    };

    try {
        const response = await apiFetch("/admin/settings/password", {
            method: "PUT",
            body: JSON.stringify(formData)
        });

        if (!response || !response.ok) {
            const errorData = await response?.json().catch(() => ({ message: "Unknown error" }));
            const errorMessage = errorData.message || t.settings_password_error || "Password change failed. Please try again.";
            setPasswordFieldError("errorPasswordNew", errorMessage);
            return;
        }

        // Success - show inline success message
        const successMessage = t.settings_password_success || "Your password has been updated successfully.";
        setPasswordFieldError("errorPasswordNew", successMessage);
        document.getElementById("errorPasswordNew").style.color = "#16a34a"; // Green for success

        // Clear password fields after 2 seconds
        setTimeout(() => {
            document.getElementById("passwordForm").reset();
            clearPasswordFieldError("errorPasswordNew");
            document.getElementById("errorPasswordNew").style.color = ""; // Reset color
            _adminCurrentPasswordValid = false;
            
            // Reset password rules display
            const adminPasswordRules = document.getElementById("adminPasswordRules");
            if (adminPasswordRules) {
                ADMIN_PASSWORD_RULES.forEach(rule => {
                    const li = document.getElementById(rule.id);
                    if (li) {
                        li.classList.remove("rule-pass", "rule-fail");
                        const span = li.querySelector("span");
                        if (span) {
                            const langKey = span.getAttribute("data-lang");
                            const text = span.textContent;
                            li.innerHTML = `☐ <span ${langKey ? `data-lang="${langKey}"` : ""}>${text}</span>`;
                        }
                    }
                });
            }
            
            updatePasswordButtonState();
        }, 2000);

    } catch (error) {
        console.error("Failed to change password:", error);
        const errorMessage = t.settings_password_error || "Password change failed. Please try again.";
        setPasswordFieldError("errorPasswordNew", errorMessage);
    }
}

// Reservation Rules Form Submit
async function updateReservationRules(event) {
    event.preventDefault();

    const formData = {
        refundOver7Days: parseInt(document.getElementById("refund-over7d").value, 10),
        refund24hTo7d: parseInt(document.getElementById("refund-24h7d").value, 10),
        refund3hTo24h: parseInt(document.getElementById("refund-3h24h").value, 10)
        // NOTE: Cancellation settings removed - now using fixed rules
    };

    try {
        const response = await apiFetch("/admin/settings/reservation-rules", {
            method: "PUT",
            body: JSON.stringify(formData)
        });

        if (!response || !response.ok) {
            const errorMessage = window.translations?.settings_update_error || "Error updating settings.";
            showToast(errorMessage, 'error', 4000);
            return;
        }

        // Success - Show right-side success message
        const successMessage = document.getElementById("reservationRulesSuccessMessage");
        if (successMessage) {
            successMessage.style.display = "flex";
            setTimeout(() => {
                successMessage.style.display = "none";
            }, 5000);
        }

        // Update settingsData cache
        if (settingsData) {
            settingsData.reservationRules = formData;
        }

        // Update original values and re-disable button
        updateOriginalReservationRulesData();
        const reservationSaveBtn = document.querySelector("#reservationRulesForm button[type='submit']");
        if (reservationSaveBtn) {
            reservationSaveBtn.disabled = true;
            reservationSaveBtn.style.cursor = "not-allowed";
        }

    } catch (error) {
        console.error("Failed to update reservation rules:", error);
        const errorMessage = window.translations?.settings_update_error || "Error updating settings.";
        showToast(errorMessage, 'error', 4000);
    }
}

// Initialize Settings Forms
function initializeSettingsForms() {
    const profileForm = document.getElementById("profileForm");
    const passwordForm = document.getElementById("passwordForm");
    const reservationRulesForm = document.getElementById("reservationRulesForm");
    const exchangeRatesForm = document.getElementById("exchangeRatesForm");

    if (profileForm) {
        profileForm.addEventListener("submit", updateProfile);

        // Add input event listeners to profile fields for change detection
        const profileFields = [
            document.getElementById("profile-firstname"),
            document.getElementById("profile-lastname"),
            document.getElementById("profile-email"),
            document.getElementById("profile-phone")
        ];

        profileFields.forEach(field => {
            if (field) {
                field.addEventListener("input", toggleProfileSaveButton);
            }
        });
        
        // Add backend validation for email and phone fields (debounced)
        const emailInput = document.getElementById("profile-email");
        const phoneInput = document.getElementById("profile-phone");
        
        let emailValidationTimeout;
        let phoneValidationTimeout;
        
        if (emailInput) {
            emailInput.addEventListener("input", () => {
                // Clear previous timeout
                if (emailValidationTimeout) {
                    clearTimeout(emailValidationTimeout);
                }
                
                // Clear error immediately when typing
                const emailError = document.getElementById("profileEmailError");
                if (emailError) {
                    emailError.textContent = "";
                    emailError.classList.remove("visible");
                }
                emailInput.classList.remove("error");
                
                // Validate after 800ms delay
                emailValidationTimeout = setTimeout(async () => {
                    const isValid = await validateProfileEmail(emailInput.value.trim());
                    toggleProfileSaveButton(); // Update button state after validation
                }, 800);
            });
            
            emailInput.addEventListener("blur", async () => {
                // Validate immediately on blur
                if (emailValidationTimeout) {
                    clearTimeout(emailValidationTimeout);
                }
                const isValid = await validateProfileEmail(emailInput.value.trim());
                toggleProfileSaveButton();
            });
        }
        
        if (phoneInput) {
            phoneInput.addEventListener("input", () => {
                // Clear previous timeout
                if (phoneValidationTimeout) {
                    clearTimeout(phoneValidationTimeout);
                }
                
                // Clear error immediately when typing
                const phoneError = document.getElementById("profilePhoneError");
                if (phoneError) {
                    phoneError.textContent = "";
                    phoneError.classList.remove("visible");
                }
                phoneInput.classList.remove("error");
                
                // Validate after 800ms delay
                phoneValidationTimeout = setTimeout(async () => {
                    const isValid = await validateProfilePhone(phoneInput.value.trim());
                    toggleProfileSaveButton(); // Update button state after validation
                }, 800);
            });
            
            phoneInput.addEventListener("blur", async () => {
                // Validate immediately on blur
                if (phoneValidationTimeout) {
                    clearTimeout(phoneValidationTimeout);
                }
                const isValid = await validateProfilePhone(phoneInput.value.trim());
                toggleProfileSaveButton();
            });
        }
    }

    if (passwordForm) {
        passwordForm.addEventListener("submit", changePassword);
        
        // Initialize password validation
        const currentPasswordInput = document.getElementById("password-current");
        const newPasswordInput = document.getElementById("password-new");
        const confirmPasswordInput = document.getElementById("password-confirm");
        
        // Initialize: disable new password fields until current is valid
        if (newPasswordInput) {
            newPasswordInput.disabled = true;
            updateAdminPasswordRules(newPasswordInput.value);
        }
        if (confirmPasswordInput) {
            confirmPasswordInput.disabled = true;
        }
        
        // Current Password - real-time validation
        if (currentPasswordInput) {
            currentPasswordInput.addEventListener("input", () => {
                // Clear validation timeout
                if (_adminVerifyPasswordTimeout) {
                    clearTimeout(_adminVerifyPasswordTimeout);
                }
                // Clear error immediately when user starts typing
                clearPasswordFieldError("errorPasswordCurrent");
                _adminCurrentPasswordValid = false;
                updatePasswordButtonState();
                
                // Verify password after 500ms delay
                _adminVerifyPasswordTimeout = setTimeout(() => {
                    verifyAdminCurrentPassword(currentPasswordInput.value);
                }, 500);
            });

            currentPasswordInput.addEventListener("blur", () => {
                // Verify immediately on blur if not already verified
                if (_adminVerifyPasswordTimeout) {
                    clearTimeout(_adminVerifyPasswordTimeout);
                }
                verifyAdminCurrentPassword(currentPasswordInput.value);
            });
        }

        // New Password - show prerequisite message if trying to interact before current is valid
        if (newPasswordInput) {
            newPasswordInput.addEventListener("focus", () => {
                const t = window.translations || {};
                if (!_adminCurrentPasswordValid) {
                    setPasswordFieldError("errorPasswordNew", t.settings_password_prerequisite || "Please enter your current password first.");
                    // Move focus back to current password
                    setTimeout(() => {
                        if (currentPasswordInput) currentPasswordInput.focus();
                    }, 100);
                }
            });
            
            newPasswordInput.addEventListener("input", () => {
                // Clear prerequisite error when typing
                if (_adminCurrentPasswordValid) {
                    clearPasswordFieldError("errorPasswordNew");
                }
                
                updateAdminPasswordRules(newPasswordInput.value);
                
                // Check if new password matches current password (real-time)
                if (currentPasswordInput && _adminCurrentPasswordValid) {
                    checkAdminSamePassword(currentPasswordInput.value, newPasswordInput.value);
                }
                
                // Re-validate confirm if user already typed
                if (confirmPasswordInput && confirmPasswordInput.value) {
                    validateAdminPasswordMatch();
                }
            });
        }

        // Confirm Password - show prerequisite if new password doesn't pass all rules
        if (confirmPasswordInput && newPasswordInput) {
            confirmPasswordInput.addEventListener("focus", () => {
                const t = window.translations || {};
                const rulesPass = allAdminPasswordRulesPass(newPasswordInput.value);
                const passwordsDifferent = currentPasswordInput && currentPasswordInput.value !== newPasswordInput.value;
                
                if (!_adminCurrentPasswordValid) {
                    setPasswordFieldError("errorPasswordConfirm", t.settings_password_prerequisite || "Please enter your current password first.");
                    setTimeout(() => {
                        if (currentPasswordInput) currentPasswordInput.focus();
                    }, 100);
                } else if (!rulesPass || !passwordsDifferent) {
                    setPasswordFieldError("errorPasswordConfirm", t.settings_password_prerequisite || "Please complete the new password requirements first.");
                    setTimeout(() => {
                        if (newPasswordInput) newPasswordInput.focus();
                    }, 100);
                }
            });
            
            confirmPasswordInput.addEventListener("input", () => {
                // Clear prerequisite error when typing
                const rulesPass = allAdminPasswordRulesPass(newPasswordInput.value);
                const passwordsDifferent = currentPasswordInput && currentPasswordInput.value !== newPasswordInput.value;
                if (_adminCurrentPasswordValid && rulesPass && passwordsDifferent) {
                    validateAdminPasswordMatch();
                }
            });
            
            confirmPasswordInput.addEventListener("blur", validateAdminPasswordMatch);
        }
    }
    if (reservationRulesForm) {
        reservationRulesForm.addEventListener("submit", updateReservationRules);
    }
    if (exchangeRatesForm) {
        exchangeRatesForm.addEventListener("submit", updateExchangeRates);
    }

    // Initialize password toggle functionality
    initializePasswordToggle();
    
    // Initialize form change detection for save buttons
    initializeFormChangeDetection();
}

// Initialize settings forms on page load
document.addEventListener("DOMContentLoaded", () => {
    initializeSettingsForms();
});

/* ═══════════════════════════════════════════════════════════════
   Add Flight Modal Handlers
   ═══════════════════════════════════════════════════════════════ */

let loadedAirports = null;
let loadedAircrafts = null;
let originalFlightData = null;

// Open Add Flight Modal
function openAddFlightModal() {
    const modal = document.getElementById("addFlightModal");
    if (!modal) return;

    // Clear any previous errors
    clearFlightFormError();

    // Clear edit mode
    delete modal.dataset.editMode;
    delete modal.dataset.editFlightId;

    // Reset form
    const form = document.getElementById("addFlightForm");
    if (form) form.reset();
    
    // Initialize flight number with EA prefix
    const flightNumberInput = document.getElementById("flightNumber");
    if (flightNumberInput) {
        flightNumberInput.value = "EA";
    }

    // Hide status field for create mode (always Scheduled)
    const statusGroup = document.getElementById("flightStatusGroup");
    if (statusGroup) statusGroup.style.display = "none";

    // Set default values
    const statusSelect = document.getElementById("flightStatus");
    if (statusSelect) statusSelect.value = "Scheduled";
    
    // Always set airline to Eiphorus Airlines (readonly)
    const airlineInput = document.getElementById("flightAirline");
    if (airlineInput) airlineInput.value = "Eiphorus Airlines";

    const currencySelect = document.getElementById("flightPriceCurrency");
    if (currencySelect) currencySelect.value = "USD";

    const tripTypeSelect = document.getElementById("flightTripType");
    if (tripTypeSelect) tripTypeSelect.value = "OneWay";

    // Hide return flight section initially
    const returnSection = document.getElementById("returnFlightSection");
    if (returnSection) returnSection.style.display = "none";
    
    // Reset arrival time displays
    const arrivalDateField = document.getElementById("flightArrivalDate");
    const arrivalTime = document.getElementById("flightArrivalTime");
    const returnArrivalDateField = document.getElementById("flightReturnArrivalDate");
    const returnArrivalTime = document.getElementById("flightReturnArrivalTime");
    if (arrivalDateField) arrivalDateField.value = "--/--/----";
    if (arrivalTime) arrivalTime.value = "--:--";
    if (returnArrivalDateField) returnArrivalDateField.value = "--/--/----";
    if (returnArrivalTime) returnArrivalTime.value = "--:--";
    
    // Clear capacity fields
    const totalSeatsField = document.getElementById("flightTotalSeats");
    const availableSeatsField = document.getElementById("flightAvailableSeats");
    if (totalSeatsField) {
        totalSeatsField.value = "";
        totalSeatsField.disabled = true;
    }
    if (availableSeatsField) {
        availableSeatsField.value = "";
        availableSeatsField.disabled = true;
    }
    
    // Initialize dynamic pricing fields (empty until aircraft selected)
    buildDynamicPricingFields();
    
    // Clear all validation errors
    const errorFields = [
        "flightDepartureAirport", "flightArrivalAirport", "flightDate", 
        "flightDepartureTime", "flightDuration", "flightArrivalTime", "flightArrivalDate",
        "flightReturnDepartureAirport", "flightReturnArrivalAirport", 
        "flightReturnDate", "flightReturnDepartureTime", "flightReturnArrivalTime", "flightReturnArrivalDate",
        "flightAircraft", "flightTotalSeats", "flightAvailableSeats"
    ];
    errorFields.forEach(fieldId => clearValidationError(fieldId));

    // Set modal title to "Add Flight"
    const modalTitle = modal.querySelector("h2");
    if (modalTitle) {
        modalTitle.textContent = window.translations?.flights_modal_add_title || "Add New Flight";
        modalTitle.setAttribute("data-lang", "flights_modal_add_title");
    }

    // Set button text to "Create Flight"
    const submitBtn = form?.querySelector('button[type="submit"]');
    if (submitBtn) {
        submitBtn.textContent = window.translations?.flights_modal_save || "Create Flight";
        submitBtn.setAttribute("data-lang", "flights_modal_save");
        submitBtn.disabled = true; // Start disabled until valid
        submitBtn.style.cursor = "not-allowed";
    }

    // Always reload airports with current language; aircraft model names don't change
    loadedAirports = null;

    // Load backend data then show modal
    loadFlightFormData().then(() => {
        modal.style.display = "flex";
        
        // Initial validation check
        setTimeout(() => validateFlightForm(), 100);
    });
}

// Close Add Flight Modal
function closeAddFlightModal() {
    const modal = document.getElementById("addFlightModal");
    if (modal) {
        modal.style.display = "none";
        // Clear edit mode flag
        delete modal.dataset.editMode;
        delete modal.dataset.editFlightId;
    }
    
    // Clear any errors
    clearFlightFormError();
}

// Open Edit Flight Modal
async function openEditFlightModal(flight) {
    const modal = document.getElementById("addFlightModal");
    if (!modal) return;

    // Clear any previous errors
    clearFlightFormError();

    // Set edit mode flag
    modal.dataset.editMode = "true";
    modal.dataset.editFlightId = flight.id;

    // Set modal title to "Edit Flight"
    const modalTitle = modal.querySelector("h2");
    if (modalTitle) {
        modalTitle.textContent = window.translations?.flights_modal_edit_title || "Edit Flight";
        modalTitle.setAttribute("data-lang", "flights_modal_edit_title");
    }

    // Set button text to "Update Flight"
    const form = document.getElementById("addFlightForm");
    const submitBtn = form?.querySelector('button[type="submit"]');
    if (submitBtn) {
        submitBtn.textContent = window.translations?.flights_modal_update || "Update Flight";
        submitBtn.setAttribute("data-lang", "flights_modal_update");
    }

    try {
        // Fetch full flight details from the API
        const response = await apiFetch(`/flights/${flight.id}`);
        if (!response || !response.ok) {
            console.error("Failed to load flight details:", response?.status);
            alert("Failed to load flight details.");
            return;
        }

        const result = await response.json();
        const fullFlight = result.data;

        // Load backend data first (airports, aircrafts)
        await loadFlightFormData();

        // Basic Information
        // Always set airline to Eiphorus Airlines (readonly, ignore backend value)
        document.getElementById("flightAirline").value = "Eiphorus Airlines";
        document.getElementById("flightNumber").value = fullFlight.flightNumber || "";
        document.getElementById("flightDate").value = fullFlight.flightDate || "";
        
        // Find aircraft by model name
        if (loadedAircrafts && fullFlight.aircraft) {
            const aircraft = loadedAircrafts.find(a => a.model === fullFlight.aircraft);
            document.getElementById("flightAircraft").value = aircraft ? aircraft.id : "";
        }
        
        // Trip type (determine from fullFlight.returnLeg presence)
        const tripType = fullFlight.returnLeg ? "RoundTrip" : "OneWay";
        document.getElementById("flightTripType").value = tripType;
        
        // Show and populate status field for edit mode
        const statusGroup = document.getElementById("flightStatusGroup");
        if (statusGroup) statusGroup.style.display = "block";
        document.getElementById("flightStatus").value = fullFlight.status || "Scheduled";
        
        // Outbound Flight Details
        let departureAirportId = "";
        let arrivalAirportId = "";
        
        if (loadedAirports && fullFlight.route) {
            const depAirport = loadedAirports.find(a => a.code === fullFlight.route.from);
            const arrAirport = loadedAirports.find(a => a.code === fullFlight.route.to);
            departureAirportId = depAirport ? String(depAirport.id) : "";
            arrivalAirportId = arrAirport ? String(arrAirport.id) : "";
            
            document.getElementById("flightDepartureAirport").value = departureAirportId;
            document.getElementById("flightArrivalAirport").value = arrivalAirportId;
            
            // Update airport dropdown options to disable identical selection
            updateAirportDropdownOptions();
            
            // Enable arrival airport since departure is selected
            const arrivalAirportSelect = document.getElementById("flightArrivalAirport");
            if (arrivalAirportSelect) arrivalAirportSelect.disabled = false;
        }
        
        // Set date and enable date/time/duration fields since airport is selected
        document.getElementById("flightDate").value = fullFlight.flightDate || "";
        
        if (departureAirportId) {
            const flightDateField = document.getElementById("flightDate");
            const departureTimeField = document.getElementById("flightDepartureTime");
            const durationField = document.getElementById("flightDuration");
            
            if (flightDateField) flightDateField.disabled = false;
            if (departureTimeField) departureTimeField.disabled = false;
            if (durationField) durationField.disabled = false;
        }
        
        if (fullFlight.schedule) {
            setTimeValue("flightDepartureTime", fullFlight.schedule.departureTime || "");
            document.getElementById("flightDuration").value = fullFlight.schedule.durationMinutes || "";
            
            // Calculate and display arrival time
            if (departureAirportId && arrivalAirportId) {
                calculateAndDisplayArrivalTime();
                updateDepartureTimezoneDisplay();
            }
        }
        
        document.getElementById("flightRouteFrom").value = fullFlight.route?.from || "";
        document.getElementById("flightRouteTo").value = fullFlight.route?.to || "";
        document.getElementById("flightStops").value = fullFlight.stops || 0;
        
        // Update route display
        updateRouteDisplay();
        
        // Prices - handle dynamically generated fields
        if (fullFlight.prices) {
            // Currency is always USD (readonly)
            const currencyField = document.getElementById("flightPriceCurrency");
            if (currencyField) currencyField.value = "USD";
            
            // Set prices only if fields exist (they may be dynamically generated)
            const economyField = document.getElementById("flightPriceEconomy");
            const premiumEconomyField = document.getElementById("flightPricePremiumEconomy");
            const businessField = document.getElementById("flightPriceBusiness");
            const firstField = document.getElementById("flightPriceFirst");
            
            if (economyField) economyField.value = fullFlight.prices.economy || "";
            if (premiumEconomyField) premiumEconomyField.value = fullFlight.prices.premiumEconomy || "";
            if (businessField) businessField.value = fullFlight.prices.business || "";
            if (firstField) firstField.value = fullFlight.prices.first || "";
        }
        
        // Capacity
        const totalSeatsField = document.getElementById("flightTotalSeats");
        const availableSeatsField = document.getElementById("flightAvailableSeats");
        if (totalSeatsField) totalSeatsField.value = fullFlight.totalSeats || "";
        if (availableSeatsField) availableSeatsField.value = fullFlight.availableSeats || "";
        
        // Return Flight Details (if Round Trip)
        if (fullFlight.returnLeg) {
            // For round-trip, return airports are reversed from outbound
            // Return departure = Outbound arrival, Return arrival = Outbound departure
            const returnDepartureAirportField = document.getElementById("flightReturnDepartureAirport");
            const returnArrivalAirportField = document.getElementById("flightReturnArrivalAirport");
            
            if (returnDepartureAirportField) {
                returnDepartureAirportField.value = arrivalAirportId; // Reversed
                returnDepartureAirportField.disabled = true; // Make read-only
            }
            if (returnArrivalAirportField) {
                returnArrivalAirportField.value = departureAirportId; // Reversed
                returnArrivalAirportField.disabled = true; // Make read-only
            }
            
            document.getElementById("flightReturnDate").value = fullFlight.returnLeg.flightDate || "";
            setTimeValue("flightReturnDepartureTime", fullFlight.returnLeg.departureTime || "");
            
            // Enable return date/time fields since return departure airport is set
            if (arrivalAirportId) {
                const returnDateField = document.getElementById("flightReturnDate");
                const returnDepartureTimeField = document.getElementById("flightReturnDepartureTime");
                
                if (returnDateField) returnDateField.disabled = false;
                if (returnDepartureTimeField) returnDepartureTimeField.disabled = false;
                
                // Calculate and display return arrival time (uses same duration as outbound)
                calculateAndDisplayReturnArrivalTime();
                updateReturnDepartureTimezoneDisplay();
            }
        }
        
        // Trigger trip type change to show/hide return section
        handleTripTypeChange();

        // Store original flight data for change detection
        originalFlightData = {
            airline: "Eiphorus Airlines", // Always use Eiphorus Airlines
            flightNumber: fullFlight.flightNumber || "",
            flightDate: fullFlight.flightDate || "",
            aircraftId: document.getElementById("flightAircraft").value || "",
            tripType: tripType,
            status: fullFlight.status || "Scheduled",
            departureAirportId: document.getElementById("flightDepartureAirport").value || "",
            arrivalAirportId: document.getElementById("flightArrivalAirport").value || "",
            departureTime: fullFlight.schedule?.departureTime || "",
            arrivalTime: fullFlight.schedule?.arrivalTime || "",
            duration: String(fullFlight.schedule?.durationMinutes || ""),
            routeFrom: fullFlight.route?.from || "",
            routeTo: fullFlight.route?.to || "",
            stops: String(fullFlight.stops || 0),
            priceCurrency: fullFlight.prices?.currency || "USD",
            priceEconomy: String(fullFlight.prices?.economy || ""),
            pricePremiumEconomy: String(fullFlight.prices?.premiumEconomy || ""),
            priceBusiness: String(fullFlight.prices?.business || ""),
            priceFirst: String(fullFlight.prices?.first || ""),
            totalSeats: String(fullFlight.totalSeats || ""),
            availableSeats: String(fullFlight.availableSeats || ""),
            returnDate: fullFlight.returnLeg?.flightDate || "",
            returnDepartureTime: fullFlight.returnLeg?.departureTime || "",
            returnArrivalTime: fullFlight.returnLeg?.arrivalTime || "",
            returnDuration: String(fullFlight.returnLeg?.durationMinutes || ""),
            returnDepartureAirportId: document.getElementById("flightReturnDepartureAirport")?.value || "",
            returnArrivalAirportId: document.getElementById("flightReturnArrivalAirport")?.value || ""
        };
        
        // Show modal
        modal.style.display = "flex";

        // Apply translations if needed
        if (typeof applyLanguage === "function") {
            applyLanguage();
        }

        // Run initial validation
        setTimeout(() => validateFlightForm(), 100);

        // Set up change listeners AFTER all initialization
        setupFlightFormChangeListeners(submitBtn);
        
        // Force disable button after everything is initialized (change detection will enable if needed)
        if (submitBtn) {
            submitBtn.disabled = true;
        }
        
    } catch (error) {
        console.error("Failed to load flight for editing:", error);
        alert("Failed to load flight details.");
    }
}

// Load airports and aircrafts from backend into dropdowns
async function loadFlightFormData() {
    try {
        // Airports: use the admin endpoint which already returns localized Name
        const currentLang = localStorage.getItem("lang") || "en";
        const airportsResponse = await apiFetch(`/admin/airports?language=${currentLang}`);
        if (airportsResponse && airportsResponse.ok) {
            loadedAirports = await airportsResponse.json();
            
            // Build timezone map for quick lookup
            airportTimezoneMap = {};
            loadedAirports.forEach(airport => {
                airportTimezoneMap[airport.id] = airport.timeZoneId || "UTC";
            });
        } else {
            loadedAirports = [];
            airportTimezoneMap = {};
            console.error("Failed to load airports for flight form:", airportsResponse?.status);
        }

        // Aircrafts: use the admin endpoint (returns id + model among other fields)
        if (!loadedAircrafts) {
            const aircraftsResponse = await apiFetch("/aircrafts");
            if (aircraftsResponse && aircraftsResponse.ok) {
                loadedAircrafts = await aircraftsResponse.json();
            } else {
                loadedAircrafts = [];
                console.error("Failed to load aircrafts for flight form:", aircraftsResponse?.status);
            }
        }

        // Populate dropdowns
        populateAirportDropdowns();
        populateAircraftDropdown();
        
        // Initialize airport-first field enabling logic
        initializeAirportFirstLogic();
        
        // Initialize date restrictions and validation
        initializeDateRestrictions();

    } catch (error) {
        console.error("Failed to load flight form data:", error);
    }
}

// Populate all four airport dropdowns
// The admin endpoint already returns a localized `name` field — no need for nameAz/nameEn/nameRu
function populateAirportDropdowns() {
    const airportSelectIds = [
        "flightDepartureAirport",
        "flightArrivalAirport",
        "flightReturnDepartureAirport",
        "flightReturnArrivalAirport"
    ];

    airportSelectIds.forEach(selectId => {
        const select = document.getElementById(selectId);
        if (!select) return;

        // Clear all options except the first placeholder
        while (select.options.length > 1) {
            select.remove(1);
        }

        if (!loadedAirports || loadedAirports.length === 0) return;

        loadedAirports.forEach(airport => {
            const option = document.createElement("option");
            option.value = airport.id;
            // `name` is already localized by the backend based on the lang param
            option.textContent = `${airport.code} – ${airport.name}`;
            select.appendChild(option);
        });
    });
}

// Populate aircraft dropdown
function populateAircraftDropdown() {
    const select = document.getElementById("flightAircraft");
    if (!select) return;

    // Clear all options except the first placeholder
    while (select.options.length > 1) {
        select.remove(1);
    }

    if (!loadedAircrafts || loadedAircrafts.length === 0) return;

    loadedAircrafts.forEach(aircraft => {
        const option = document.createElement("option");
        option.value = aircraft.id;
        option.textContent = aircraft.model;
        select.appendChild(option);
    });
}

/**
 * Check aircraft availability for a given time period
 * @param {number} aircraftId - Aircraft ID to check
 * @param {Date} startUTC - Start of period (UTC)
 * @param {Date} endUTC - End of period (UTC)
 * @param {number} excludeFlightId - Flight ID to exclude (when editing)
 * @returns {Promise<boolean>} True if available, false if conflicting
 */
async function checkAircraftAvailability(aircraftId, startUTC, endUTC, excludeFlightId = null) {
    if (!aircraftId || !startUTC || !endUTC) return false;
    
    try {
        // Fetch all flights for this aircraft
        const response = await apiFetch(`/flights`);
        if (!response || !response.ok) return false;
        
        const responseBody = await response.json();
        
        // Extract the actual flight array from ApiResponse<T> wrapper
        const allFlights = responseBody.data || responseBody || [];
        
        // Filter flights for this aircraft
        const aircraftFlights = allFlights.filter(flight => {
            // Skip the flight being edited
            if (excludeFlightId && flight.id === excludeFlightId) return false;
            
            // Only check active/scheduled flights
            if (flight.status === 'Cancelled' || flight.status === 'Completed') return false;
            
            // Check if flight uses this aircraft
            return flight.aircraftId === parseInt(aircraftId);
        });
        
        // Check for time conflicts
        for (const flight of aircraftFlights) {
            // Calculate flight's UTC time period
            const flightStart = new Date(flight.departureTimeUtc);
            const flightEnd = new Date(flight.arrivalTimeUtc);
            
            // Check outbound overlap
            if (flightStart < endUTC && flightEnd > startUTC) {
                return false; // Conflict found
            }
            
            // Check return leg if exists
            if (flight.returnLeg) {
                const returnStart = new Date(flight.returnLeg.departureTimeUtc);
                const returnEnd = new Date(flight.returnLeg.arrivalTimeUtc);
                
                if (returnStart < endUTC && returnEnd > startUTC) {
                    return false; // Conflict found
                }
            }
        }
        
        return true; // No conflicts
    } catch (error) {
        console.error("Error checking aircraft availability:", error);
        return false;
    }
}

/**
 * Update aircraft dropdown to disable unavailable aircraft
 */
async function updateAircraftAvailability() {
    const aircraftSelect = document.getElementById("flightAircraft");
    if (!aircraftSelect) return;
    
    // Get flight schedule details
    const departureAirportId = document.getElementById("flightDepartureAirport")?.value;
    const arrivalAirportId = document.getElementById("flightArrivalAirport")?.value;
    const flightDate = document.getElementById("flightDate")?.value;
    const departureTime = get24HourTime("flightDepartureTime");
    const duration = parseInt(document.getElementById("flightDuration")?.value);
    const tripType = document.getElementById("flightTripType")?.value;
    
    // Need minimum info to check availability
    if (!departureAirportId || !flightDate || !departureTime || !duration) {
        // Not enough info - enable all aircraft
        Array.from(aircraftSelect.options).forEach(option => {
            if (option.value !== "") option.disabled = false;
        });
        return;
    }
    
    try {
        // Calculate outbound UTC period
        const departureTimezone = getAirportTimezone(departureAirportId);
        const arrivalTimezone = arrivalAirportId ? getAirportTimezone(arrivalAirportId) : departureTimezone;
        
        const outboundStartUTC = localToUTC(flightDate, departureTime, departureTimezone);
        const outboundEndUTC = new Date(outboundStartUTC.getTime() + (duration * 60 * 1000));
        
        let returnStartUTC = null;
        let returnEndUTC = null;
        
        // Check return leg for round-trip
        if (tripType === "RoundTrip") {
            const returnDate = document.getElementById("flightReturnDate")?.value;
            const returnTime = get24HourTime("flightReturnDepartureTime");
            const returnDepartureAirportId = document.getElementById("flightReturnDepartureAirport")?.value;
            
            if (returnDate && returnTime && returnDepartureAirportId) {
                const returnDepartureTimezone = getAirportTimezone(returnDepartureAirportId);
                const returnArrivalAirportId = document.getElementById("flightReturnArrivalAirport")?.value;
                const returnArrivalTimezone = returnArrivalAirportId ? getAirportTimezone(returnArrivalAirportId) : returnDepartureTimezone;
                
                returnStartUTC = localToUTC(returnDate, returnTime, returnDepartureTimezone);
                returnEndUTC = new Date(returnStartUTC.getTime() + (duration * 60 * 1000));
            }
        }
        
        // Get current flight ID if editing
        const modal = document.getElementById("addFlightModal");
        const excludeFlightId = modal?.dataset.editFlightId ? parseInt(modal.dataset.editFlightId) : null;
        
        // Check each aircraft
        const availabilityChecks = [];
        Array.from(aircraftSelect.options).forEach(option => {
            if (option.value === "") return; // Skip placeholder
            
            const aircraftId = parseInt(option.value);
            
            // Check outbound period
            const outboundCheck = checkAircraftAvailability(aircraftId, outboundStartUTC, outboundEndUTC, excludeFlightId);
            
            // Check return period if exists
            let returnCheck = Promise.resolve(true);
            if (returnStartUTC && returnEndUTC) {
                returnCheck = checkAircraftAvailability(aircraftId, returnStartUTC, returnEndUTC, excludeFlightId);
            }
            
            availabilityChecks.push(
                Promise.all([outboundCheck, returnCheck]).then(([outAvail, retAvail]) => {
                    option.disabled = !(outAvail && retAvail);
                    
                    // Add visual indicator
                    if (option.disabled) {
                        option.textContent = option.textContent.replace(' (unavailable)', '') + ' (unavailable)';
                    } else {
                        option.textContent = option.textContent.replace(' (unavailable)', '');
                    }
                })
            );
        });
        
        await Promise.all(availabilityChecks);
        
    } catch (error) {
        console.error("Error updating aircraft availability:", error);
    }
}

/**
 * Get selected aircraft data with full cabin details
 * @param {string} aircraftId - Aircraft ID
 * @returns {Promise<object|null>} Aircraft object with full cabin config or null
 */
async function getSelectedAircraftWithDetails(aircraftId) {
    if (!aircraftId) return null;
    
    try {
        // Fetch full aircraft details including cabin configuration
        const response = await apiFetch(`/aircrafts/${aircraftId}`);
        if (response && response.ok) {
            return await response.json();
        }
        return null;
    } catch (error) {
        console.error("Error fetching aircraft details:", error);
        return null;
    }
}

/**
 * Get selected aircraft data from loaded list (basic info only)
 * @param {string} aircraftId - Aircraft ID
 * @returns {object|null} Aircraft object or null
 */
function getSelectedAircraft(aircraftId) {
    if (!aircraftId || !loadedAircrafts) return null;
    return loadedAircrafts.find(ac => ac.id === parseInt(aircraftId));
}

/**
 * Calculate total seats from aircraft cabin configuration
 * @param {object} aircraft - Aircraft object with cabins property
 * @returns {number} Total seats
 */
function calculateTotalSeats(aircraft) {
    if (!aircraft || !aircraft.cabins || !Array.isArray(aircraft.cabins)) return 0;
    
    let total = 0;
    aircraft.cabins.forEach(cabin => {
        // Total seats per cabin = rows × seat letters count
        const seatsPerRow = cabin.seatLetters ? cabin.seatLetters.length : 0;
        const rows = cabin.rows || 0;
        total += (rows * seatsPerRow);
    });
    
    return total;
}

/**
 * Get cabin classes available on selected aircraft
 * @param {object} aircraft - Aircraft object with cabins property
 * @returns {Array} Array of cabin class names (e.g., ['Economy', 'Business'])
 */
function getAircraftCabinClasses(aircraft) {
    if (!aircraft || !aircraft.cabins || !Array.isArray(aircraft.cabins)) return [];
    
    return aircraft.cabins.map(cabin => cabin.cabinClass);
}

/**
 * Update capacity fields based on selected aircraft
 */
async function updateCapacityFields() {
    const aircraftId = document.getElementById("flightAircraft")?.value;
    const totalSeatsField = document.getElementById("flightTotalSeats");
    const modal = document.getElementById("addFlightModal");
    const isEditMode = modal?.dataset.editMode === "true";
    
    if (!totalSeatsField) return;
    
    // Clear validation errors
    clearValidationError("flightAircraft");
    clearValidationError("flightTotalSeats");
    
    if (!aircraftId) {
        // No aircraft selected - clear and disable field
        totalSeatsField.value = "";
        totalSeatsField.disabled = true;
        return;
    }
    
    // Fetch detailed aircraft data
    const aircraft = await getSelectedAircraftWithDetails(aircraftId);
    
    if (!aircraft) {
        totalSeatsField.value = "";
        return;
    }
    
    // Calculate and set total seats
    const totalSeats = calculateTotalSeats(aircraft);
    totalSeatsField.value = totalSeats;
    totalSeatsField.disabled = true; // Always readonly
}

/**
 * Build dynamic pricing fields based on aircraft cabin configuration
 * Shows only cabin-based ticket prices (NOT seat-type prices)
 */
async function buildDynamicPricingFields() {
    const aircraftId = document.getElementById("flightAircraft")?.value;
    const container = document.getElementById("dynamicPricingFields");
    
    if (!container) return;
    
    // Clear existing pricing fields
    container.innerHTML = "";
    
    if (!aircraftId) {
        // No aircraft selected - show localized message
        const message = document.createElement("p");
        message.className = "pricing-disabled-message";
        message.style.color = "#e74c3c";
        message.style.fontStyle = "italic";
        message.style.padding = "10px 0";
        message.setAttribute("data-lang", "flights_pricing_select_aircraft_first");
        
        // Set initial text from translations if available
        if (window.translations && window.translations.flights_pricing_select_aircraft_first) {
            message.textContent = window.translations.flights_pricing_select_aircraft_first;
        } else {
            message.textContent = "Please select an aircraft first to configure pricing.";
        }
        
        container.appendChild(message);
        return;
    }
    
    // Fetch detailed aircraft data
    const aircraft = await getSelectedAircraftWithDetails(aircraftId);
    
    if (!aircraft || !aircraft.cabins) {
        // Show error message if aircraft details cannot be loaded
        const errorMessage = document.createElement("p");
        errorMessage.className = "pricing-error-message";
        errorMessage.style.color = "#e74c3c";
        errorMessage.style.fontStyle = "italic";
        errorMessage.style.padding = "10px 0";
        errorMessage.textContent = window.translations?.flights_error_loading_aircraft || 
                                    "Error loading aircraft details. Please try again.";
        container.appendChild(errorMessage);
        return;
    }
    
    // Cabin class to translation key and input ID mapping
    const cabinConfig = {
        'Economy': {
            id: 'flightPriceEconomy',
            labelKey: 'flights_modal_price_economy',
            nameLangKey: 'flights_cabin_economy'
        },
        'PremiumEconomy': {
            id: 'flightPricePremiumEconomy',
            labelKey: 'flights_modal_price_premium_economy',
            nameLangKey: 'flights_cabin_premium_economy'
        },
        'Business': {
            id: 'flightPriceBusiness',
            labelKey: 'flights_modal_price_business',
            nameLangKey: 'flights_cabin_business'
        },
        'First': {
            id: 'flightPriceFirst',
            labelKey: 'flights_modal_price_first',
            nameLangKey: 'flights_cabin_first'
        }
    };
    
    // Get existing cabin classes from the aircraft
    const existingCabins = aircraft.cabins.map(cabin => cabin.cabinClass);
    
    // Group fields by 2 per row
    let currentRow = null;
    let fieldCount = 0;
    
    // Create pricing fields only for cabins that exist
    existingCabins.forEach(cabinClass => {
        const config = cabinConfig[cabinClass];
        if (!config) return;
        
        // Create new row every 2 fields
        if (fieldCount % 2 === 0) {
            currentRow = document.createElement("div");
            currentRow.className = "form-row";
            container.appendChild(currentRow);
        }
        
        // Create form group
        const formGroup = document.createElement("div");
        formGroup.className = "form-group";
        
        // Create label with localization
        const label = document.createElement("label");
        label.setAttribute("for", config.id);
        label.setAttribute("data-lang", config.labelKey);
        
        // Set label text from translations
        if (window.translations && window.translations[config.labelKey]) {
            label.textContent = window.translations[config.labelKey];
        } else {
            // Fallback: use cabin name + "Price"
            const cabinName = window.translations?.[config.nameLangKey] || cabinClass;
            label.textContent = `${cabinName} ${window.translations?.flights_modal_price || 'Price'}`;
        }
        
        // Create input
        const input = document.createElement("input");
        input.type = "number";
        input.id = config.id;
        input.className = "form-input";
        input.min = "0";
        input.step = "0.01";
        input.setAttribute("data-cabin", cabinClass);
        input.setAttribute("data-lang-placeholder", "flights_modal_price_placeholder");
        input.placeholder = "e.g., 150.00";
        
        // Add real-time validation on input
        input.addEventListener("input", () => {
            const value = input.value?.trim();
            const numValue = parseFloat(value);
            
            // Validate: must have value, be a number, and be non-negative
            if (!value || isNaN(numValue) || numValue < 0) {
                input.classList.add('error');
            } else {
                input.classList.remove('error');
            }
            
            // Clear the price validation error if it exists
            const existingPriceError = document.getElementById("priceValidationError");
            if (existingPriceError) {
                existingPriceError.remove();
            }
            
            // Clear the general form error
            clearFlightFormError();
            
            // Re-run full form validation
            validateFlightForm();
        });
        
        // Create validation error div
        const errorDiv = document.createElement("div");
        errorDiv.className = "validation-error";
        errorDiv.id = config.id + "Error";
        errorDiv.style.display = "none";
        
        formGroup.appendChild(label);
        formGroup.appendChild(input);
        formGroup.appendChild(errorDiv);
        currentRow.appendChild(formGroup);
        
        fieldCount++;
    });
    
    // Apply language translations to all elements
    if (typeof applyLanguage === 'function') {
        applyLanguage();
    }
}

/**
 * Handle aircraft selection change
 */
async function handleAircraftChange() {
    // Update capacity fields (async - fetches aircraft details)
    await updateCapacityFields();
    
    // Rebuild pricing fields based on aircraft cabins (async - fetches aircraft details)
    await buildDynamicPricingFields();
    
    // Validate form
    validateFlightForm();
}

// Handle trip type change to show/hide return flight section
function handleTripTypeChange() {
    const tripType = document.getElementById("flightTripType");
    const returnSection = document.getElementById("returnFlightSection");

    console.log("[TRIP TYPE DEBUG] handleTripTypeChange called");
    console.log("[TRIP TYPE DEBUG] tripType:", tripType?.value);
    console.log("[TRIP TYPE DEBUG] returnSection:", returnSection);

    if (!tripType || !returnSection) return;

    const returnFieldIds = [
        "flightReturnDate",
        "flightReturnDepartureAirport",
        "flightReturnArrivalAirport",
        "flightReturnDepartureTime",
        "flightReturnArrivalTime"
    ];

    if (tripType.value === "RoundTrip") {
        console.log("[TRIP TYPE DEBUG] Showing return section");
        returnSection.style.display = "block";
        returnFieldIds.forEach(id => {
            const field = document.getElementById(id);
            if (field && id !== "flightReturnArrivalTime" && id !== "flightReturnDepartureAirport" && id !== "flightReturnArrivalAirport") {
                field.required = true;
            }
        });
        
        // Automatically populate return airports (reversed)
        const departureAirport = document.getElementById("flightDepartureAirport")?.value;
        const arrivalAirport = document.getElementById("flightArrivalAirport")?.value;
        
        console.log("[TRIP TYPE DEBUG] Departure:", departureAirport, "Arrival:", arrivalAirport);
        
        const returnDepartureAirportField = document.getElementById("flightReturnDepartureAirport");
        const returnArrivalAirportField = document.getElementById("flightReturnArrivalAirport");
        
        if (returnDepartureAirportField) {
            returnDepartureAirportField.value = arrivalAirport || "";
            returnDepartureAirportField.disabled = true; // Make read-only
        }
        if (returnArrivalAirportField) {
            returnArrivalAirportField.value = departureAirport || "";
            returnArrivalAirportField.disabled = true; // Make read-only
        }
        
        // Enable return date/time if return departure (outbound arrival) is set
        const returnDepartureSet = arrivalAirport && arrivalAirport !== "";
        const returnDateField = document.getElementById("flightReturnDate");
        const returnDepartureTimeField = document.getElementById("flightReturnDepartureTime");
        
        if (returnDateField) returnDateField.disabled = !returnDepartureSet;
        if (returnDepartureTimeField) returnDepartureTimeField.disabled = !returnDepartureSet;
        
    } else {
        console.log("[TRIP TYPE DEBUG] Hiding return section");
        returnSection.style.display = "none";
        
        // Clear return fields
        returnFieldIds.forEach(id => {
            const field = document.getElementById(id);
            if (field) {
                field.required = false;
                field.value = "";
                if (id === "flightReturnArrivalTime") {
                    field.value = "--:--";
                }
                // Re-enable fields for potential future use
                if (id === "flightReturnDepartureAirport" || id === "flightReturnArrivalAirport") {
                    field.disabled = false;
                }
            }
        });
        
        // Clear return validation errors
        clearValidationError("flightReturnDepartureAirport");
        clearValidationError("flightReturnArrivalAirport");
        clearValidationError("flightReturnDate");
        clearValidationError("flightReturnDepartureTime");
        
        // Re-disable return fields until airport selected again
        const returnDateField = document.getElementById("flightReturnDate");
        const returnDepartureTimeField = document.getElementById("flightReturnDepartureTime");
        const returnArrivalAirportField = document.getElementById("flightReturnArrivalAirport");
        
        if (returnDateField) returnDateField.disabled = true;
        if (returnDepartureTimeField) returnDepartureTimeField.disabled = true;
        if (returnArrivalAirportField) returnArrivalAirportField.disabled = true;
    }
    
    // Revalidate form
    validateFlightForm();
}

// Handle Add/Edit Flight form submission
async function handleAddFlightSubmit(event) {
    event.preventDefault();

    const form = event.target;
    const submitBtn = form.querySelector('button[type="submit"]');
    const modal = document.getElementById("addFlightModal");
    
    // Check if in edit mode
    const isEditMode = modal?.dataset.editMode === "true";
    const flightId = modal?.dataset.editFlightId;

    // Validate flight form before submission
    if (!validateFlightForm()) {
        return; // Validation failed, don't submit
    }

    // Disable button and show progress text
    submitBtn.disabled = true;
    if (isEditMode) {
        submitBtn.textContent = window.translations?.flights_modal_updating || "Updating...";
    } else {
        submitBtn.textContent = window.translations?.flights_modal_creating || "Creating...";
    }

    try {
        // Get basic form values
        const airline = "Eiphorus Airlines"; // Always use Eiphorus Airlines
        const flightNumber = document.getElementById("flightNumber").value.trim();
        const aircraftId = parseInt(document.getElementById("flightAircraft").value, 10);
        const tripType = document.getElementById("flightTripType").value;
        const status = isEditMode ? document.getElementById("flightStatus").value : "Scheduled";
        
        // Get outbound details
        const departureAirportId = parseInt(document.getElementById("flightDepartureAirport").value, 10);
        const arrivalAirportId = parseInt(document.getElementById("flightArrivalAirport").value, 10);
        const flightDate = document.getElementById("flightDate").value;
        const departureTime = get24HourTime("flightDepartureTime"); // Get 24-hour format
        const durationMinutes = parseInt(document.getElementById("flightDuration").value, 10);
        const stops = parseInt(document.getElementById("flightStops").value, 10); // 0 or 1 from dropdown
        
        // Get route codes
        const routeFrom = document.getElementById("flightRouteFrom").value.trim().toUpperCase();
        const routeTo = document.getElementById("flightRouteTo").value.trim().toUpperCase();
        
        // Get pricing
        const priceCurrency = document.getElementById("flightPriceCurrency")?.value || "USD";
        const priceEconomy = parseFloat(document.getElementById("flightPriceEconomy")?.value) || null;
        const pricePremiumEconomy = parseFloat(document.getElementById("flightPricePremiumEconomy")?.value) || null;
        const priceBusiness = parseFloat(document.getElementById("flightPriceBusiness")?.value) || null;
        const priceFirst = parseFloat(document.getElementById("flightPriceFirst")?.value) || null;
        
        // Get capacity
        const totalSeats = parseInt(document.getElementById("flightTotalSeats").value, 10);
        
        // Calculate arrival time based on timezone-aware calculation
        // Get airport timezones for proper conversion
        const departureTimezone = getAirportTimezone(departureAirportId);
        const arrivalTimezone = getAirportTimezone(arrivalAirportId);
        
        // Calculate arrival time with proper timezone conversion
        const arrivalTimeLocal = calculateArrivalTime(flightDate, departureTime, durationMinutes, departureTimezone, arrivalTimezone);
        
        console.log("[FLIGHT CREATION DEBUG - OUTBOUND]");
        console.log("Input Departure:", departureTime, "at", departureTimezone);
        console.log("Duration:", durationMinutes, "minutes");
        console.log("Calculated Arrival:", arrivalTimeLocal, "at", arrivalTimezone);
        console.log("Sending to backend:", departureTime, "→", arrivalTimeLocal);
        console.log("Departure Airport ID:", departureAirportId);
        console.log("Arrival Airport ID:", arrivalAirportId);
        
        // Build payload matching CreateFlightRequest/UpdateFlightRequest DTO
        const flightData = {
            airline: airline,
            flightNumber: flightNumber,
            flightDate: flightDate,
            aircraftId: aircraftId,
            tripType: tripType,
            status: status,
            
            // Route codes
            routeFrom: routeFrom,
            routeTo: routeTo,
            
            // Outbound schedule (LOCAL TIMES as entered by admin - NO UTC CONVERSION)
            departureTime: departureTime,
            arrivalTime: arrivalTimeLocal,
            durationMinutes: durationMinutes,
            stops: stops,
            
            // Outbound airports
            departureAirportId: departureAirportId,
            arrivalAirportId: arrivalAirportId,
            
            // Pricing
            priceCurrency: priceCurrency,
            priceEconomy: priceEconomy,
            pricePremiumEconomy: pricePremiumEconomy,
            priceBusiness: priceBusiness,
            priceFirst: priceFirst,
            
            // Capacity
            totalSeats: totalSeats,
            
            // Legacy compatibility fields
            operationStartDate: flightDate,
            operationEndDate: flightDate,
            daysOfWeekJson: "[]"
        };
        
        // Attach return-leg fields only for round-trip
        if (tripType === "RoundTrip") {
            const returnDepartureAirportId = parseInt(document.getElementById("flightReturnDepartureAirport").value, 10);
            const returnArrivalAirportId = parseInt(document.getElementById("flightReturnArrivalAirport").value, 10);
            const returnDate = document.getElementById("flightReturnDate").value;
            const returnDepartureTime = get24HourTime("flightReturnDepartureTime"); // Get 24-hour format
            
            // Calculate return arrival time with proper timezone conversion
            const returnDepartureTimezone = getAirportTimezone(returnDepartureAirportId);
            const returnArrivalTimezone = getAirportTimezone(returnArrivalAirportId);
            
            const returnArrivalTimeLocal = calculateArrivalTime(returnDate, returnDepartureTime, durationMinutes, returnDepartureTimezone, returnArrivalTimezone);
            
            console.log("[FLIGHT CREATION DEBUG - RETURN]");
            console.log("Input Return Departure:", returnDepartureTime, "at", returnDepartureTimezone);
            console.log("Duration:", durationMinutes, "minutes");
            console.log("Calculated Return Arrival:", returnArrivalTimeLocal, "at", returnArrivalTimezone);
            console.log("Sending to backend:", returnDepartureTime, "→", returnArrivalTimeLocal);
            
            flightData.returnFlightDate = returnDate;
            flightData.returnDepartureTime = returnDepartureTime; // Local time
            flightData.returnArrivalTime = returnArrivalTimeLocal; // Local time
            flightData.returnDurationMinutes = durationMinutes; // Same duration as outbound
            flightData.returnDepartureAirportId = returnDepartureAirportId;
            flightData.returnArrivalAirportId = returnArrivalAirportId;
        }

        console.log("[FLIGHT DEBUG] ========== CREATE PAYLOAD ==========");
        console.log(JSON.stringify(flightData, null, 2));
        console.log("[FLIGHT DEBUG] ====================================");

        let response;
        if (isEditMode) {
            // Update existing flight
            response = await apiFetch(`/flights/${flightId}`, {
                method: "PUT",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(flightData)
            });
        } else {
            // Create new flight
            response = await apiFetch("/flights", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(flightData)
            });
        }

        if (!response || !response.ok) {
            const errBody = await response.json().catch(() => ({}));
            const errorMessage = errBody.message || `HTTP ${response?.status}`;
            
            // Check if error message is a translation key
            const translatedError = window.translations?.[errorMessage] || errorMessage;
            
            throw new Error(translatedError);
        }

        const responseData = await response.json();
        
        console.log("[FLIGHT DEBUG] ========== CREATE RESPONSE ==========");
        console.log(JSON.stringify(responseData, null, 2));
        console.log("[FLIGHT DEBUG] ======================================");

        // Close modal first, then refresh table
        closeAddFlightModal();

        // Bust the flights cache so loadFlightsData re-fetches from server
        flightsData = null;
        filteredFlightsData = null;
        await loadFlightsData();

        // Show success toast notification
        const successMessage = isEditMode 
            ? (window.translations?.flights_update_success || "Flight updated successfully")
            : (window.translations?.flights_create_success || "Uçuş uğurla yaradıldı.");
        showToast(successMessage, 'success', 3000);
        
        // Keep console log for debugging
        console.log(isEditMode ? "Flight updated successfully" : "Flight created successfully");

    } catch (error) {
        console.error(`Failed to ${isEditMode ? 'update' : 'create'} flight:`, error);
        
        // Check if this is an aircraft availability error
        // Backend returns "flights_validation_aircraft_conflict" key
        const isAircraftConflict = error.message && (
            error.message === "flights_validation_aircraft_conflict" ||
            error.message.includes("təyyarə bu vaxt aralığında") ||
            error.message.includes("aircraft") && error.message.includes("time period")
        );
        
        if (isAircraftConflict) {
            // Show aircraft availability error under the aircraft field
            const errorMessage = window.translations?.flights_validation_aircraft_conflict || 
                "Seçilmiş təyyarə bu vaxt aralığında başqa uçuş üçün istifadə olunur və ya başqa hava limanı üçün nəzərdə tutulub.";
            showValidationError("flightAircraft", errorMessage);
        } else {
            // Show other errors in modal header
            showFlightFormError(error.message);
        }

        // Re-enable submit button
        submitBtn.disabled = false;
        if (isEditMode) {
            submitBtn.textContent = window.translations?.flights_modal_update || "Update Flight";
        } else {
            submitBtn.textContent = window.translations?.flights_modal_save || "Create Flight";
        }
    }
}

/**
 * Show inline error message in the flight form
 */
function showFlightFormError(message) {
    // Remove any existing error
    const existingError = document.querySelector(".flight-form-error");
    if (existingError) {
        existingError.remove();
    }
    
    // Create error message element
    const errorDiv = document.createElement("div");
    errorDiv.className = "flight-form-error";
    errorDiv.style.cssText = "color: red; padding: 10px; margin: 10px 0; background: #fee; border: 1px solid red; border-radius: 4px;";
    errorDiv.textContent = message;
    
    // Insert at the top of the form
    const form = document.getElementById("addFlightForm");
    const firstElement = form.querySelector(".modal-section");
    if (firstElement) {
        form.insertBefore(errorDiv, firstElement);
    } else {
        form.insertBefore(errorDiv, form.firstChild);
    }
    
    // Scroll to error
    errorDiv.scrollIntoView({ behavior: "smooth", block: "nearest" });
}

/**
 * Clear flight form error message
 */
function clearFlightFormError() {
    const existingError = document.querySelector(".flight-form-error");
    if (existingError) {
        existingError.remove();
    }
}

// Initialize Add Flight modal event listeners
document.addEventListener("DOMContentLoaded", () => {
    const addFlightBtn          = document.getElementById("addFlightBtn");
    const addFlightForm         = document.getElementById("addFlightForm");
    const closeAddFlightModalBtn = document.getElementById("closeAddFlightModal");
    const cancelAddFlightBtn    = document.getElementById("cancelAddFlightBtn");
    const tripTypeSelect        = document.getElementById("flightTripType");
    const addFlightModal        = document.getElementById("addFlightModal");
    const departureAirportSelect = document.getElementById("flightDepartureAirport");
    const arrivalAirportSelect = document.getElementById("flightArrivalAirport");
    const flightNumberInput = document.getElementById("flightNumber");

    if (addFlightBtn)           addFlightBtn.addEventListener("click", openAddFlightModal);
    if (addFlightForm)          addFlightForm.addEventListener("submit", handleAddFlightSubmit);
    if (closeAddFlightModalBtn) closeAddFlightModalBtn.addEventListener("click", closeAddFlightModal);
    if (cancelAddFlightBtn)     cancelAddFlightBtn.addEventListener("click", closeAddFlightModal);
    if (tripTypeSelect)         tripTypeSelect.addEventListener("change", handleTripTypeChange);

    // Add flight number validation and format enforcement
    if (flightNumberInput) {
        // Set initial value to EA
        if (!flightNumberInput.value || flightNumberInput.value === '') {
            flightNumberInput.value = 'EA';
        }
        
        // Enforce format on input
        flightNumberInput.addEventListener("input", enforceFlightNumberFormat);
        
        // Prevent removing EA prefix on keydown
        flightNumberInput.addEventListener("keydown", (e) => {
            const input = e.target;
            const cursorPos = input.selectionStart;
            const value = input.value;
            
            // Prevent backspace/delete if it would remove the EA prefix
            if ((e.key === 'Backspace' && cursorPos <= 2) || 
                (e.key === 'Delete' && cursorPos < 2)) {
                e.preventDefault();
            }
            
            // Prevent moving cursor before EA
            if ((e.key === 'ArrowLeft' && cursorPos <= 2) || 
                (e.key === 'Home')) {
                e.preventDefault();
                input.setSelectionRange(2, 2);
            }
        });
        
        // Prevent selection/deletion of EA prefix
        flightNumberInput.addEventListener("select", (e) => {
            const input = e.target;
            if (input.selectionStart < 2) {
                input.setSelectionRange(2, input.selectionEnd);
            }
        });
        
        // Enforce EA on focus
        flightNumberInput.addEventListener("focus", (e) => {
            const input = e.target;
            if (!input.value.startsWith('EA')) {
                input.value = 'EA';
            }
            // Move cursor to end
            setTimeout(() => {
                input.setSelectionRange(input.value.length, input.value.length);
            }, 0);
        });
        
        // Enforce EA on paste
        flightNumberInput.addEventListener("paste", (e) => {
            e.preventDefault();
            const pastedText = e.clipboardData.getData('text');
            const digitsOnly = pastedText.replace(/\D/g, '');
            const input = e.target;
            const currentValue = input.value;
            const cursorPos = input.selectionStart;
            
            // Insert digits only at cursor position (after EA)
            if (cursorPos >= 2) {
                const before = currentValue.substring(2, cursorPos);
                const after = currentValue.substring(input.selectionEnd);
                input.value = 'EA' + before + digitsOnly + after;
                input.setSelectionRange(cursorPos + digitsOnly.length, cursorPos + digitsOnly.length);
                
                // Trigger validation
                enforceFlightNumberFormat({ target: input });
            }
        });
    } else {
        console.error('[FLIGHT NUMBER VALIDATION] Flight number input not found in DOM!');
    }

    // When departure or arrival airport changes, update return airports if round-trip
    if (departureAirportSelect) {
        departureAirportSelect.addEventListener("change", () => {
            handleTripTypeChange(); // This will auto-populate return airports
        });
    }
    if (arrivalAirportSelect) {
        arrivalAirportSelect.addEventListener("change", () => {
            handleTripTypeChange(); // This will auto-populate return airports
        });
    }

    // Aircraft availability validation
    const aircraftSelect = document.getElementById("flightAircraft");
    const flightDateInput = document.getElementById("flightDate");
    const returnDateInput = document.getElementById("flightReturnDate");
    
    console.log('[Aircraft Availability] Setting up event listeners...');
    console.log('[Aircraft Availability]   - Aircraft select found:', !!aircraftSelect);
    console.log('[Aircraft Availability]   - Flight date input found:', !!flightDateInput);
    console.log('[Aircraft Availability]   - Return date input found:', !!returnDateInput);
    console.log('[Aircraft Availability]   - Trip type select found:', !!tripTypeSelect);
    
    if (aircraftSelect) {
        aircraftSelect.addEventListener("change", () => {
            console.log('[Aircraft Availability] Aircraft changed to:', aircraftSelect.value, aircraftSelect.options[aircraftSelect.selectedIndex]?.text);
            debounceAircraftAvailability();
        });
    }
    if (flightDateInput) {
        flightDateInput.addEventListener("change", () => {
            console.log('[Aircraft Availability] Outbound date changed to:', flightDateInput.value);
            debounceAircraftAvailability();
        });
    }
    
    // Listen to time and duration changes (required for validation)
    const flightTimeInput = document.getElementById("flightDepartureTime");
    const flightDurationInput = document.getElementById("flightDuration");
    const flightDepartureAirportSelect = document.getElementById("flightDepartureAirport");
    const flightArrivalAirportSelect = document.getElementById("flightArrivalAirport");
    
    if (flightTimeInput) {
        flightTimeInput.addEventListener("change", () => {
            console.log('[Aircraft Availability] Outbound time changed to:', flightTimeInput.value);
            debounceAircraftAvailability();
        });
    }
    if (flightDurationInput) {
        flightDurationInput.addEventListener("change", () => {
            console.log('[Aircraft Availability] Duration changed to:', flightDurationInput.value);
            debounceAircraftAvailability();
        });
    }
    if (flightDepartureAirportSelect) {
        flightDepartureAirportSelect.addEventListener("change", () => {
            console.log('[Aircraft Availability] Departure airport changed to:', flightDepartureAirportSelect.value);
            debounceAircraftAvailability();
        });
    }
    if (flightArrivalAirportSelect) {
        flightArrivalAirportSelect.addEventListener("change", () => {
            console.log('[Aircraft Availability] Arrival airport changed to:', flightArrivalAirportSelect.value);
            debounceAircraftAvailability();
        });
    }
    
    if (returnDateInput) {
        returnDateInput.addEventListener("change", () => {
            console.log('[Aircraft Availability] Return date changed to:', returnDateInput.value);
            debounceAircraftAvailability();
        });
    }
    
    // Listen to return flight time and duration changes
    const returnTimeInput = document.getElementById("flightReturnDepartureTime");
    const returnDurationInput = document.getElementById("flightReturnDuration");
    const returnDepartureAirportSelect = document.getElementById("flightReturnDepartureAirport");
    const returnArrivalAirportSelect = document.getElementById("flightReturnArrivalAirport");
    
    if (returnTimeInput) {
        returnTimeInput.addEventListener("change", () => {
            console.log('[Aircraft Availability] Return time changed to:', returnTimeInput.value);
            debounceAircraftAvailability();
        });
    }
    if (returnDurationInput) {
        returnDurationInput.addEventListener("change", () => {
            console.log('[Aircraft Availability] Return duration changed to:', returnDurationInput.value);
            debounceAircraftAvailability();
        });
    }
    if (returnDepartureAirportSelect) {
        returnDepartureAirportSelect.addEventListener("change", () => {
            console.log('[Aircraft Availability] Return departure airport changed to:', returnDepartureAirportSelect.value);
            debounceAircraftAvailability();
        });
    }
    if (returnArrivalAirportSelect) {
        returnArrivalAirportSelect.addEventListener("change", () => {
            console.log('[Aircraft Availability] Return arrival airport changed to:', returnArrivalAirportSelect.value);
            debounceAircraftAvailability();
        });
    }
    
    if (tripTypeSelect) {
        // Re-validate when trip type changes (one-way to round-trip or vice versa)
        const originalTripTypeHandler = tripTypeSelect.onchange;
        tripTypeSelect.addEventListener("change", () => {
            console.log('[Aircraft Availability] Trip type changed to:', tripTypeSelect.value);
            // Let the original handler run first
            setTimeout(() => {
                debounceAircraftAvailability();
            }, 100);
        });
    }

    // Close modal when clicking the overlay backdrop
    if (addFlightModal) {
        addFlightModal.addEventListener("click", (e) => {
            if (e.target === addFlightModal) closeAddFlightModal();
        });
    }
});

// Helper: returns the current UI language ('lang' is the key used by language.js)
function getCurrentLanguage() {
    return localStorage.getItem("lang") || "az";
}

function setupFlightFormChangeListeners(submitBtn) {
    if (!submitBtn || !originalFlightData) return;

    const fieldIds = [
        'flightAirline', 'flightNumber', 'flightDate', 'flightAircraft', 'flightTripType',
        'flightStatus', 'flightDepartureAirport', 'flightArrivalAirport', 'flightDepartureTime',
        'flightArrivalTime', 'flightDuration', 'flightRouteFrom', 'flightRouteTo', 'flightStops',
        'flightPriceCurrency', 'flightPriceEconomy', 'flightPricePremiumEconomy', 'flightPriceBusiness',
        'flightPriceFirst', 'flightTotalSeats', 'flightAvailableSeats',
        'flightReturnDate', 'flightReturnDepartureAirport', 'flightReturnArrivalAirport',
        'flightReturnDepartureTime', 'flightReturnArrivalTime', 'flightReturnDuration'
    ];

    const checkForChanges = () => {
        const hasChanges = 
            (document.getElementById('flightAirline')?.value || "") !== originalFlightData.airline ||
            (document.getElementById('flightNumber')?.value || "") !== originalFlightData.flightNumber ||
            (document.getElementById('flightDate')?.value || "") !== originalFlightData.flightDate ||
            (document.getElementById('flightAircraft')?.value || "") !== originalFlightData.aircraftId ||
            (document.getElementById('flightTripType')?.value || "") !== originalFlightData.tripType ||
            (document.getElementById('flightStatus')?.value || "") !== originalFlightData.status ||
            (document.getElementById('flightDepartureAirport')?.value || "") !== originalFlightData.departureAirportId ||
            (document.getElementById('flightArrivalAirport')?.value || "") !== originalFlightData.arrivalAirportId ||
            (document.getElementById('flightDepartureTime')?.value || "") !== originalFlightData.departureTime ||
            (document.getElementById('flightArrivalTime')?.value || "") !== originalFlightData.arrivalTime ||
            (document.getElementById('flightDuration')?.value || "") !== originalFlightData.duration ||
            (document.getElementById('flightRouteFrom')?.value || "") !== originalFlightData.routeFrom ||
            (document.getElementById('flightRouteTo')?.value || "") !== originalFlightData.routeTo ||
            (document.getElementById('flightStops')?.value || "") !== originalFlightData.stops ||
            (document.getElementById('flightPriceCurrency')?.value || "") !== originalFlightData.priceCurrency ||
            (document.getElementById('flightPriceEconomy')?.value || "") !== originalFlightData.priceEconomy ||
            (document.getElementById('flightPricePremiumEconomy')?.value || "") !== originalFlightData.pricePremiumEconomy ||
            (document.getElementById('flightPriceBusiness')?.value || "") !== originalFlightData.priceBusiness ||
            (document.getElementById('flightPriceFirst')?.value || "") !== originalFlightData.priceFirst ||
            (document.getElementById('flightTotalSeats')?.value || "") !== originalFlightData.totalSeats ||
            (document.getElementById('flightAvailableSeats')?.value || "") !== originalFlightData.availableSeats ||
            (document.getElementById('flightReturnDate')?.value || "") !== originalFlightData.returnDate ||
            (document.getElementById('flightReturnDepartureAirport')?.value || "") !== originalFlightData.returnDepartureAirportId ||
            (document.getElementById('flightReturnArrivalAirport')?.value || "") !== originalFlightData.returnArrivalAirportId ||
            (document.getElementById('flightReturnDepartureTime')?.value || "") !== originalFlightData.returnDepartureTime ||
            (document.getElementById('flightReturnArrivalTime')?.value || "") !== originalFlightData.returnArrivalTime ||
            (document.getElementById('flightReturnDuration')?.value || "") !== originalFlightData.returnDuration;

        submitBtn.disabled = !hasChanges;
    };

    // Add listeners to all fields
    fieldIds.forEach(fieldId => {
        const field = document.getElementById(fieldId);
        if (field) {
            field.addEventListener('input', checkForChanges);
            field.addEventListener('change', checkForChanges);
            field.addEventListener('keyup', checkForChanges);
        }
    });

    // Use MutationObserver to prevent external code from enabling the button
    const observer = new MutationObserver((mutations) => {
        mutations.forEach((mutation) => {
            if (mutation.type === 'attributes' && mutation.attributeName === 'disabled') {
                // Re-check if button should be disabled
                setTimeout(checkForChanges, 0);
            }
        });
    });

    observer.observe(submitBtn, {
        attributes: true,
        attributeFilter: ['disabled']
    });

    // Store observer for cleanup
    submitBtn._changeObserver = observer;

    // Initial check
    setTimeout(checkForChanges, 0);
}


/* ═══════════════════════════════════════════════════════════════
   ROUTE DISPLAY AUTO-GENERATION
   ═══════════════════════════════════════════════════════════════ */

function updateRouteDisplay() {
    const departureAirportId = document.getElementById("flightDepartureAirport")?.value;
    const arrivalAirportId = document.getElementById("flightArrivalAirport")?.value;
    const tripType = document.getElementById("flightTripType")?.value;
    const routeFromDisplay = document.getElementById("flightRouteFromDisplay");
    const routeToDisplay = document.getElementById("flightRouteToDisplay");
    const routeArrow = document.getElementById("flightRouteArrow");
    const routeFromHidden = document.getElementById("flightRouteFrom");
    const routeToHidden = document.getElementById("flightRouteTo");
    
    if (!routeFromDisplay || !routeToDisplay || !routeArrow || !routeFromHidden || !routeToHidden) return;
    
    // Always update arrow based on trip type, even if airports aren't selected
    if (tripType === "RoundTrip") {
        routeArrow.textContent = "⇄";
    } else {
        routeArrow.textContent = "→";
    }
    
    // If both airports are selected, generate route display
    if (departureAirportId && arrivalAirportId) {
        // Find airport codes from loadedAirports (using lowercase property names)
        const departureAirport = loadedAirports.find(ap => ap.id === parseInt(departureAirportId));
        const arrivalAirport = loadedAirports.find(ap => ap.id === parseInt(arrivalAirportId));
        
        if (departureAirport && arrivalAirport) {
            const departureCode = departureAirport.code.toUpperCase();
            const arrivalCode = arrivalAirport.code.toUpperCase();
            
            // Set display fields
            routeFromDisplay.value = departureCode;
            routeToDisplay.value = arrivalCode;
            
            // Set hidden fields for backend
            routeFromHidden.value = departureCode;
            routeToHidden.value = arrivalCode;
        } else {
            routeFromDisplay.value = "---";
            routeToDisplay.value = "---";
            routeFromHidden.value = "";
            routeToHidden.value = "";
        }
    } else {
        routeFromDisplay.value = "---";
        routeToDisplay.value = "---";
        routeFromHidden.value = "";
        routeToHidden.value = "";
    }
}

/* ═══════════════════════════════════════════════════════════════
   AIRPORT DROPDOWN MUTUAL EXCLUSION
   ═══════════════════════════════════════════════════════════════ */

function updateAirportDropdownOptions() {
    const departureAirportSelect = document.getElementById("flightDepartureAirport");
    const arrivalAirportSelect = document.getElementById("flightArrivalAirport");
    
    if (!departureAirportSelect || !arrivalAirportSelect) return;
    
    const departureValue = departureAirportSelect.value;
    const arrivalValue = arrivalAirportSelect.value;
    
    // Enable all options first
    Array.from(arrivalAirportSelect.options).forEach(option => {
        if (option.value !== "") {
            option.disabled = false;
        }
    });
    
    Array.from(departureAirportSelect.options).forEach(option => {
        if (option.value !== "") {
            option.disabled = false;
        }
    });
    
    // Disable selected departure airport in arrival dropdown
    if (departureValue) {
        Array.from(arrivalAirportSelect.options).forEach(option => {
            if (option.value === departureValue) {
                option.disabled = true;
            }
        });
    }
    
    // Disable selected arrival airport in departure dropdown
    if (arrivalValue) {
        Array.from(departureAirportSelect.options).forEach(option => {
            if (option.value === arrivalValue) {
                option.disabled = true;
            }
        });
    }
}

/* ═══════════════════════════════════════════════════════════════
   DATE PICKER RESTRICTIONS AND VALIDATION
   ═══════════════════════════════════════════════════════════════ */

function initializeDateRestrictions() {
    const flightDateInput = document.getElementById("flightDate");
    const returnDateInput = document.getElementById("flightReturnDate");
    
    if (!flightDateInput) return;
    
    // Set minimum date to today for outbound flight
    const today = new Date().toISOString().split('T')[0];
    flightDateInput.setAttribute('min', today);
    
    // Validate manual input for outbound date
    flightDateInput.addEventListener('change', function() {
        const selectedDate = this.value;
        if (selectedDate && selectedDate < today) {
            showValidationError("flightDate", "flights_validation_date_past");
            this.value = '';
        } else {
            clearValidationError("flightDate");
            // Update return date minimum when outbound date changes
            updateReturnDateMinimum();
            // Re-validate if needed
            validateFlightForm();
        }
    });
    
    // Validate manual input for return date
    if (returnDateInput) {
        returnDateInput.addEventListener('change', function() {
            validateReturnDateManually();
        });
    }
}

/**
 * Update return date minimum based on outbound ARRIVAL + 24 hours
 */
function updateReturnDateMinimum() {
    const flightDateInput = document.getElementById("flightDate");
    const flightTimeInput = document.getElementById("flightDepartureTime");
    const durationInput = document.getElementById("flightDuration");
    const returnDateInput = document.getElementById("flightReturnDate");
    const departureAirportId = document.getElementById("flightDepartureAirport")?.value;
    const arrivalAirportId = document.getElementById("flightArrivalAirport")?.value;
    const tripType = document.getElementById("flightTripType")?.value;
    
    if (!returnDateInput || tripType !== "RoundTrip") return;
    
    const flightDate = flightDateInput?.value;
    const flightTime = get24HourTime("flightDepartureTime");
    const duration = parseInt(durationInput?.value);
    
    if (flightDate && flightTime && departureAirportId && arrivalAirportId && duration > 0) {
        try {
            // Calculate outbound arrival UTC
            const departureTimezone = getAirportTimezone(departureAirportId);
            const arrivalTimezone = getAirportTimezone(arrivalAirportId);
            const departureUTC = localToUTC(flightDate, flightTime, departureTimezone);
            const arrivalUTC = new Date(departureUTC.getTime() + (duration * 60 * 1000));
            
            // Minimum return departure = outbound arrival + 24 hours
            const minReturnUTC = new Date(arrivalUTC.getTime() + (24 * 60 * 60 * 1000));
            
            // Convert to local date string (YYYY-MM-DD)
            const minReturnDateStr = minReturnUTC.toISOString().split('T')[0];
            returnDateInput.setAttribute('min', minReturnDateStr);
        } catch (error) {
            console.error("Error updating return date minimum:", error);
        }
    }
}

/**
 * Validate return date manually (keyboard input)
 * Must be 24h after outbound ARRIVAL, not departure
 */
function validateReturnDateManually() {
    const returnDateInput = document.getElementById("flightReturnDate");
    const flightDateInput = document.getElementById("flightDate");
    const flightTimeInput = document.getElementById("flightDepartureTime");
    const durationInput = document.getElementById("flightDuration");
    const returnTimeInput = document.getElementById("flightReturnDepartureTime");
    const departureAirportId = document.getElementById("flightDepartureAirport")?.value;
    const arrivalAirportId = document.getElementById("flightArrivalAirport")?.value;
    const returnDepartureAirportId = document.getElementById("flightReturnDepartureAirport")?.value;
    const tripType = document.getElementById("flightTripType")?.value;
    
    if (!returnDateInput || tripType !== "RoundTrip") return;
    
    const returnDate = returnDateInput.value;
    const flightDate = flightDateInput?.value;
    const flightTime = get24HourTime("flightDepartureTime");
    const duration = parseInt(durationInput?.value);
    const returnTime = get24HourTime("flightReturnDepartureTime");
    
    // Check if return date is before today
    const today = new Date().toISOString().split('T')[0];
    if (returnDate && returnDate < today) {
        showValidationError("flightReturnDate", "flights_validation_return_date_past");
        returnDateInput.value = '';
        return;
    }
    
    // Check if return is at least 24h after outbound ARRIVAL
    if (returnDate && returnTime && flightDate && flightTime && departureAirportId && arrivalAirportId && returnDepartureAirportId && duration > 0) {
        try {
            const departureTimezone = getAirportTimezone(departureAirportId);
            const arrivalTimezone = getAirportTimezone(arrivalAirportId);
            const returnTimezone = getAirportTimezone(returnDepartureAirportId);
            
            if (!isValidReturn24hAfterArrival(flightDate, flightTime, departureTimezone, duration, arrivalTimezone, returnDate, returnTime, returnTimezone)) {
                showValidationError("flightReturnDate", "flights_validation_return_24h_after_arrival");
                returnDateInput.value = '';
                return;
            }
        } catch (error) {
            console.error("Error validating return date:", error);
        }
    }
    
    clearValidationError("flightReturnDate");
    validateFlightForm();
}

/* ═══════════════════════════════════════════════════════════════
   AIRPORT-FIRST FIELD ENABLING LOGIC
   ═══════════════════════════════════════════════════════════════ */

function initializeAirportFirstLogic() {
    const departureAirportSelect = document.getElementById("flightDepartureAirport");
    const arrivalAirportSelect = document.getElementById("flightArrivalAirport");
    const flightDate = document.getElementById("flightDate");
    const departureTime = document.getElementById("flightDepartureTime");
    const duration = document.getElementById("flightDuration");
    const arrivalTime = document.getElementById("flightArrivalTime");
    
    const returnDepartureAirportSelect = document.getElementById("flightReturnDepartureAirport");
    const returnArrivalAirportSelect = document.getElementById("flightReturnArrivalAirport");
    const returnDate = document.getElementById("flightReturnDate");
    const returnDepartureTime = document.getElementById("flightReturnDepartureTime");
    const returnArrivalTime = document.getElementById("flightReturnArrivalTime");
    const tripTypeSelect = document.getElementById("flightTripType");
    
    // Function to sync return airports with outbound (reversed)
    function syncReturnAirports() {
        const tripType = tripTypeSelect?.value;
        if (tripType !== "RoundTrip") return;
        
        const outboundDeparture = departureAirportSelect?.value;
        const outboundArrival = arrivalAirportSelect?.value;
        
        // Return departure = Outbound arrival
        // Return arrival = Outbound departure
        if (returnDepartureAirportSelect) {
            returnDepartureAirportSelect.value = outboundArrival || "";
            returnDepartureAirportSelect.disabled = true; // Make read-only
        }
        if (returnArrivalAirportSelect) {
            returnArrivalAirportSelect.value = outboundDeparture || "";
            returnArrivalAirportSelect.disabled = true; // Make read-only
        }
        
        // Enable return date/time if return departure airport is set
        const returnDepartureSet = outboundArrival && outboundArrival !== "";
        if (returnDate) returnDate.disabled = !returnDepartureSet;
        if (returnDepartureTime) returnDepartureTime.disabled = !returnDepartureSet;
        
        // Recalculate return arrival time
        if (returnDepartureSet) {
            calculateAndDisplayReturnArrivalTime();
            updateReturnDepartureTimezoneDisplay();
        } else {
            if (returnArrivalTime) returnArrivalTime.value = "--:--";
        }
        
        // Trigger validation
        validateFlightForm();
    }
    
    // Outbound: Enable fields when departure airport is selected
    if (departureAirportSelect) {
        departureAirportSelect.addEventListener("change", function() {
            const selected = this.value;
            const isSelected = selected && selected !== "";
            
            // Enable date/time/duration fields
            if (flightDate) flightDate.disabled = !isSelected;
            if (departureTime) departureTime.disabled = !isSelected;
            if (duration) duration.disabled = !isSelected;
            
            // Enable arrival airport
            if (arrivalAirportSelect) arrivalAirportSelect.disabled = !isSelected;
            
            // Calculate arrival time if all fields are populated
            if (isSelected) {
                calculateAndDisplayArrivalTime();
                updateDepartureTimezoneDisplay();
                updateAircraftAvailability(); // Check aircraft availability
            } else {
                // Clear arrival time if no airport selected
                if (arrivalTime) arrivalTime.value = "--:--";
            }
            
            // Update airport dropdown options (disable identical selection)
            updateAirportDropdownOptions();
            
            // Update route display
            updateRouteDisplay();
            
            // Sync return airports for round-trip
            syncReturnAirports();
            
            // Trigger validation
            validateFlightForm();
        });
    }
    
    // Arrival airport change also triggers return airport sync
    if (arrivalAirportSelect) {
        arrivalAirportSelect.addEventListener("change", function() {
            calculateAndDisplayArrivalTime();
            updateAirportDropdownOptions();
            updateRouteDisplay();
            syncReturnAirports();
            updateReturnDateMinimum(); // Arrival airport affects return date minimum
            updateAircraftAvailability(); // Check aircraft availability
            validateFlightForm();
        });
    }
    
    // Trip type change triggers return airport sync and route display update
    if (tripTypeSelect) {
        tripTypeSelect.addEventListener("change", function() {
            updateRouteDisplay();
            syncReturnAirports();
            updateReturnDateMinimum(); // Update return date minimum when switching to round-trip
            updateAircraftAvailability(); // Check aircraft availability when trip type changes
        });
    }
    
    // Aircraft selection change triggers capacity and pricing updates
    const aircraftSelect = document.getElementById("flightAircraft");
    if (aircraftSelect) {
        aircraftSelect.addEventListener("change", handleAircraftChange);
    }
    
    // Recalculate arrival times when relevant fields change
    if (flightDate) flightDate.addEventListener("change", () => {
        calculateAndDisplayArrivalTime();
        updateDepartureTimezoneDisplay();
        updateAircraftAvailability(); // Check aircraft availability
    });
    if (departureTime) departureTime.addEventListener("change", () => {
        calculateAndDisplayArrivalTime();
        updateReturnDateMinimum(); // Update return date minimum when departure time changes
        updateAircraftAvailability(); // Check aircraft availability
    });
    if (duration) {
        duration.addEventListener("input", () => {
            calculateAndDisplayArrivalTime();
            calculateAndDisplayReturnArrivalTime();
            updateReturnDateMinimum(); // Duration affects return date minimum
            updateAircraftAvailability(); // Check aircraft availability
        });
    }
    
    if (returnDate) returnDate.addEventListener("change", () => {
        calculateAndDisplayReturnArrivalTime();
        updateReturnDepartureTimezoneDisplay();
        updateAircraftAvailability(); // Check aircraft availability
    });
    if (returnDepartureTime) returnDepartureTime.addEventListener("change", () => {
        calculateAndDisplayReturnArrivalTime();
        updateAircraftAvailability(); // Check aircraft availability
    });
    
    // Trigger validation on all relevant field changes
    const validationTriggers = [
        departureAirportSelect, arrivalAirportSelect, flightDate, departureTime, duration,
        returnDate, returnDepartureTime
    ];
    
    validationTriggers.forEach(field => {
        if (field) {
            field.addEventListener("change", validateFlightForm);
            field.addEventListener("input", validateFlightForm);
        }
    });
}

function calculateAndDisplayArrivalTime() {
    const departureAirportId = document.getElementById("flightDepartureAirport")?.value;
    const arrivalAirportId = document.getElementById("flightArrivalAirport")?.value;
    const dateValue = document.getElementById("flightDate")?.value;
    const timeValue = get24HourTime("flightDepartureTime"); // Get 24-hour format
    const durationValue = parseInt(document.getElementById("flightDuration")?.value);
    const arrivalDateField = document.getElementById("flightArrivalDate");
    const arrivalTimeField = document.getElementById("flightArrivalTime");
    
    if (!arrivalDateField || !arrivalTimeField) return;
    
    // Check if all required fields have values
    if (!departureAirportId || !arrivalAirportId || !dateValue || !timeValue || !durationValue || durationValue <= 0) {
        arrivalDateField.value = "--/--/----";
        arrivalTimeField.value = "--:--";
        return;
    }
    
    const departureTimezone = getAirportTimezone(departureAirportId);
    const arrivalTimezone = getAirportTimezone(arrivalAirportId);
    
    // Calculate arrival date and time
    const arrival = calculateArrivalDateTime(dateValue, timeValue, durationValue, departureTimezone, arrivalTimezone);
    
    // Display arrival date
    arrivalDateField.value = arrival.date;
    
    // Get UTC offset and city for arrival airport
    try {
        const utcOffset = getUTCOffsetString(arrivalTimezone, arrival.utcDate || new Date());
        const city = getAirportCity(arrivalAirportId);
        
        // Display arrival time with context: "16:00 (UTC+3, İstanbul)"
        if (city) {
            arrivalTimeField.value = `${arrival.time} (${utcOffset}, ${city})`;
        } else {
            arrivalTimeField.value = `${arrival.time} (${utcOffset})`;
        }
    } catch (error) {
        console.error("Error displaying arrival time context:", error);
        arrivalTimeField.value = arrival.time;
    }
}

function calculateAndDisplayReturnArrivalTime() {
    const returnDepartureAirportId = document.getElementById("flightReturnDepartureAirport")?.value;
    const returnArrivalAirportId = document.getElementById("flightReturnArrivalAirport")?.value;
    const returnDateValue = document.getElementById("flightReturnDate")?.value;
    const returnTimeValue = get24HourTime("flightReturnDepartureTime"); // Get 24-hour format
    const durationValue = parseInt(document.getElementById("flightDuration")?.value); // Use same duration
    const returnArrivalDateField = document.getElementById("flightReturnArrivalDate");
    const returnArrivalTimeField = document.getElementById("flightReturnArrivalTime");
    
    if (!returnArrivalDateField || !returnArrivalTimeField) return;
    
    // Check if all required fields have values
    if (!returnDepartureAirportId || !returnArrivalAirportId || !returnDateValue || !returnTimeValue || !durationValue || durationValue <= 0) {
        returnArrivalDateField.value = "--/--/----";
        returnArrivalTimeField.value = "--:--";
        return;
    }
    
    const returnDepartureTimezone = getAirportTimezone(returnDepartureAirportId);
    const returnArrivalTimezone = getAirportTimezone(returnArrivalAirportId);
    
    // Calculate return arrival date and time
    const returnArrival = calculateArrivalDateTime(returnDateValue, returnTimeValue, durationValue, returnDepartureTimezone, returnArrivalTimezone);
    
    // Display return arrival date
    returnArrivalDateField.value = returnArrival.date;
    
    // Get UTC offset and city for return arrival airport
    try {
        const utcOffset = getUTCOffsetString(returnArrivalTimezone, returnArrival.utcDate || new Date());
        const city = getAirportCity(returnArrivalAirportId);
        
        // Display return arrival time with context: "15:10 (UTC+4, Gəncə)"
        if (city) {
            returnArrivalTimeField.value = `${returnArrival.time} (${utcOffset}, ${city})`;
        } else {
            returnArrivalTimeField.value = `${returnArrival.time} (${utcOffset})`;
        }
    } catch (error) {
        console.error("Error displaying return arrival time context:", error);
        returnArrivalTimeField.value = returnArrival.time;
    }
}

/**
 * Update departure timezone display field
 * Shows format: "UTC+4, Gəncə"
 */
function updateDepartureTimezoneDisplay() {
    const departureAirportId = document.getElementById("flightDepartureAirport")?.value;
    const dateValue = document.getElementById("flightDate")?.value;
    const timezoneField = document.getElementById("flightDepartureTimezone");
    
    if (!timezoneField) return;
    
    // Clear if no airport or date selected
    if (!departureAirportId || !dateValue) {
        timezoneField.value = "---";
        return;
    }
    
    try {
        const timezone = getAirportTimezone(departureAirportId);
        const city = getAirportCity(departureAirportId);
        
        // Parse date for DST calculation
        const flightDate = new Date(dateValue + "T12:00:00");
        const utcOffset = getUTCOffsetString(timezone, flightDate);
        
        // Display: "UTC+4, Gəncə"
        if (city) {
            timezoneField.value = `${utcOffset}, ${city}`;
        } else {
            timezoneField.value = utcOffset;
        }
    } catch (error) {
        console.error("Error updating departure timezone display:", error);
        timezoneField.value = "---";
    }
}

/**
 * Update return departure timezone display field
 * Shows format: "UTC+3, İstanbul"
 */
function updateReturnDepartureTimezoneDisplay() {
    const returnDepartureAirportId = document.getElementById("flightReturnDepartureAirport")?.value;
    const returnDateValue = document.getElementById("flightReturnDate")?.value;
    const timezoneField = document.getElementById("flightReturnDepartureTimezone");
    
    if (!timezoneField) return;
    
    // Clear if no airport or date selected
    if (!returnDepartureAirportId || !returnDateValue) {
        timezoneField.value = "---";
        return;
    }
    
    try {
        const timezone = getAirportTimezone(returnDepartureAirportId);
        const city = getAirportCity(returnDepartureAirportId);
        
        // Parse date for DST calculation
        const returnDate = new Date(returnDateValue + "T12:00:00");
        const utcOffset = getUTCOffsetString(timezone, returnDate);
        
        // Display: "UTC+3, İstanbul"
        if (city) {
            timezoneField.value = `${utcOffset}, ${city}`;
        } else {
            timezoneField.value = utcOffset;
        }
    } catch (error) {
        console.error("Error updating return departure timezone display:", error);
        timezoneField.value = "---";
    }
}


/* ═══════════════════════════════════════════════════════════════
   INLINE VALIDATION WITH ERROR MESSAGES
   ═══════════════════════════════════════════════════════════════ */

/**
 * Show validation error message below a field
 * @param {string} fieldId - ID of the field
 * @param {string} messageKey - Translation key for the error message
 */
function showValidationError(fieldId, messageKey) {
    const errorDiv = document.getElementById(`${fieldId}Error`);
    const field = document.getElementById(fieldId);
    
    if (errorDiv && messageKey) {
        const message = window.translations?.[messageKey] || messageKey;
        errorDiv.textContent = message;
        errorDiv.style.display = "block";
        
        if (field) {
            field.classList.add("error");
        }
    }
}

/**
 * Clear validation error message for a field
 * @param {string} fieldId - ID of the field
 */
function clearValidationError(fieldId) {
    const errorDiv = document.getElementById(`${fieldId}Error`);
    const field = document.getElementById(fieldId);
    
    if (errorDiv) {
        errorDiv.textContent = "";
        errorDiv.style.display = "none";
    }
    
    if (field) {
        field.classList.remove("error");
    }
}

/**
 * Validate the entire flight form and show inline errors
 * @returns {boolean} true if form is valid
 */
function validateFlightForm() {
    let isValid = true;
    
    // Check flight number format and duplicate validation
    const flightNumberInput = document.getElementById("flightNumber");
    const flightNumberError = document.getElementById("flightNumberError");
    const flightNumber = flightNumberInput?.value || '';
    
    // Must be EA + at least one digit
    if (flightNumber === 'EA' || flightNumber.length <= 2 || !flightNumber.startsWith('EA')) {
        isValid = false;
    }
    
    // Check if duplicate validation error is visible
    if (flightNumberError && flightNumberError.style.display !== "none") {
        // Flight number validation error is visible - don't allow submission
        isValid = false;
    }
    
    // Check if aircraft availability error is visible
    const aircraftError = document.getElementById("flightAircraftError");
    if (aircraftError && aircraftError.style.display !== "none") {
        isValid = false;
    }
    
    // Validate cabin prices - all visible price fields must be filled with valid values
    const dynamicPricingContainer = document.getElementById("dynamicPricingFields");
    if (dynamicPricingContainer) {
        const priceInputs = dynamicPricingContainer.querySelectorAll('input[type="number"]');
        let hasEmptyPrice = false;
        
        // First, clear any existing price validation error
        const existingPriceError = document.getElementById("priceValidationError");
        if (existingPriceError) {
            existingPriceError.remove();
        }
        
        priceInputs.forEach(input => {
            const value = input.value?.trim();
            const numValue = parseFloat(value);
            
            // Check if empty, whitespace only, or invalid number
            if (!value || isNaN(numValue) || numValue < 0) {
                hasEmptyPrice = true;
                // Add error styling to the input
                input.classList.add('error');
            } else {
                // Remove error styling if valid
                input.classList.remove('error');
            }
        });
        
        if (hasEmptyPrice) {
            // Create and show error message directly below the pricing container
            const priceErrorDiv = document.createElement('div');
            priceErrorDiv.id = 'priceValidationError';
            priceErrorDiv.className = 'validation-error';
            priceErrorDiv.style.display = 'block';
            priceErrorDiv.style.marginTop = '0.5rem';
            priceErrorDiv.textContent = window.translations?.flights_validation_prices_required || "Qiymətlər tələb olunur.";
            
            // Insert after the pricing container
            dynamicPricingContainer.parentNode.insertBefore(priceErrorDiv, dynamicPricingContainer.nextSibling);
            
            isValid = false;
        }
    }
    
    // Get trip type
    const tripType = document.getElementById("flightTripType")?.value;
    const isRoundTrip = tripType === "RoundTrip";
    
    // Get field values
    const departureAirportId = document.getElementById("flightDepartureAirport")?.value;
    const arrivalAirportId = document.getElementById("flightArrivalAirport")?.value;
    const flightDate = document.getElementById("flightDate")?.value;
    const departureTime = get24HourTime("flightDepartureTime"); // Get 24-hour format
    const duration = document.getElementById("flightDuration")?.value;
    
    const returnDepartureAirportId = document.getElementById("flightReturnDepartureAirport")?.value;
    const returnArrivalAirportId = document.getElementById("flightReturnArrivalAirport")?.value;
    const returnDate = document.getElementById("flightReturnDate")?.value;
    const returnDepartureTime = get24HourTime("flightReturnDepartureTime"); // Get 24-hour format
    
    // Clear all errors first
    clearValidationError("flightDepartureAirport");
    clearValidationError("flightArrivalAirport");
    clearValidationError("flightDate");
    clearValidationError("flightDepartureTime");
    clearValidationError("flightDuration");
    clearValidationError("flightReturnDepartureAirport");
    clearValidationError("flightReturnArrivalAirport");
    clearValidationError("flightReturnDate");
    clearValidationError("flightReturnDepartureTime");
    
    // Validate departure airport
    if (!departureAirportId) {
        showValidationError("flightDepartureAirport", "flights_validation_departure_airport_required");
        isValid = false;
    }
    
    // Validate arrival airport
    if (!arrivalAirportId) {
        showValidationError("flightArrivalAirport", "flights_validation_arrival_airport_required");
        isValid = false;
    }
    
    // Note: Identical airports validation removed - now prevented by disabled options
    
    // Validate duration
    if (!duration || parseInt(duration) <= 0) {
        if (!duration) {
            showValidationError("flightDuration", "flights_validation_duration_required");
        } else {
            showValidationError("flightDuration", "flights_validation_duration_positive");
        }
        isValid = false;
    }
    
    // Validate date and time only if airport is selected
    if (departureAirportId) {
        if (!flightDate || !departureTime) {
            showValidationError("flightDate", "flights_validation_departure_date_time_required");
            isValid = false;
        } else {
            // Validate 6h in future
            const departureTimezone = getAirportTimezone(departureAirportId);
            if (!isValidDeparture6h(flightDate, departureTime, departureTimezone)) {
                showValidationError("flightDate", "flights_validation_departure_6h");
                isValid = false;
            }
        }
    } else if (flightDate || departureTime) {
        // User tried to enter date/time without selecting airport
        showValidationError("flightDate", "flights_validation_select_departure_airport_first");
        isValid = false;
    }
    
    // Round-trip validation
    if (isRoundTrip) {
        // Return airports are auto-populated from outbound (reversed), so no need to validate them
        // Just validate return date and time
        
        const returnDepartureAirportId = document.getElementById("flightReturnDepartureAirport")?.value;
        
        // Validate return date and time only if return departure airport is set (which comes from outbound arrival)
        if (returnDepartureAirportId) {
            if (!returnDate || !returnDepartureTime) {
                showValidationError("flightReturnDate", "flights_validation_return_date_time_required");
                isValid = false;
            } else if (departureAirportId && arrivalAirportId && flightDate && departureTime && duration) {
                // Validate return is 24h after outbound ARRIVAL
                const departureTimezone = getAirportTimezone(departureAirportId);
                const arrivalTimezone = getAirportTimezone(arrivalAirportId);
                const returnTimezone = getAirportTimezone(returnDepartureAirportId);
                const durationValue = parseInt(duration);
                
                if (!isValidReturn24hAfterArrival(flightDate, departureTime, departureTimezone, durationValue, arrivalTimezone, returnDate, returnDepartureTime, returnTimezone)) {
                    showValidationError("flightReturnDate", "flights_validation_return_24h_after_arrival");
                    isValid = false;
                }
            }
        } else if (returnDate || returnDepartureTime) {
            // User tried to enter return date/time but outbound arrival airport not selected
            showValidationError("flightReturnDate", "flights_validation_select_return_departure_airport_first");
            isValid = false;
        }
    }
    
    // Enable/disable submit button based on validation
    const modal = document.getElementById("addFlightModal");
    const submitBtn = modal?.querySelector('button[type="submit"]');
    
    if (submitBtn && !modal?.dataset.editMode) {
        // For create mode, disable if invalid
        submitBtn.disabled = !isValid;
        submitBtn.style.cursor = isValid ? "pointer" : "not-allowed";
    }
    // For edit mode, the change detection handles the submit button state
    
    return isValid;
}

/* ═══════════════════════════════════════════════════════════════
   SEATS PRICING SECTION
   ═══════════════════════════════════════════════════════════════ */

let seatPricingData = [];
let originalSeatsData = {}; // Store original values for change detection

async function loadSeatsSection() {
    const loadingState = document.getElementById("seatsLoadingState");
    const errorState = document.getElementById("seatsErrorState");
    const form = document.getElementById("seatsPricingForm");
    const successMessage = document.getElementById("seatsSuccessMessage");

    // Show loading
    loadingState.style.display = "flex";
    errorState.style.display = "none";
    form.style.display = "none";
    successMessage.style.display = "none";

    try {
        const token = localStorage.getItem("access_token");
        const response = await fetch(`${API_BASE}/seattypepricing`, {
            headers: {
                "Authorization": `Bearer ${token}`
            }
        });

        if (!response.ok) {
            throw new Error(`HTTP ${response.status}`);
        }

        const result = await response.json();
        
        // Extract data array from API response
        // API returns: { success: true, message: "...", data: [...] }
        seatPricingData = result.data || [];

        // Populate form
        populateSeatPricingForm();

        // Hide loading, show form
        loadingState.style.display = "none";
        form.style.display = "block";

    } catch (error) {
        console.error("[Seats] Error loading seat pricing:", error);
        loadingState.style.display = "none";
        errorState.style.display = "block";
    }
}

function populateSeatPricingForm() {
    // Map seat types to inputs
    const seatTypeMap = {
        "Window": "windowSeatPrice",
        "Middle": "middleSeatPrice",
        "Aisle": "aisleSeatPrice"
    };
    
    // Reset original data
    originalSeatsData = {};

    seatPricingData.forEach(item => {
        const inputId = seatTypeMap[item.seatType];
        if (inputId) {
            const input = document.getElementById(inputId);
            if (input) {
                // Set USD price (base price)
                input.value = item.price.toFixed(2);
                input.setAttribute("data-seat-type-id", item.id);
                
                // Store original price in USD
                originalSeatsData[item.id] = item.price;
                
                // Update converted prices
                updateSeatConvertedPrices(inputId, item.price);
            }
        }
    });

    // Attach event listeners
    attachSeatPricingEventListeners();
    
    // Check initial button state
    checkSeatsFormChanges();
}

// Helper function to update converted prices for a seat
function updateSeatConvertedPrices(inputId, usdPrice) {
    const seatType = inputId.replace('SeatPrice', '');
    const aznSpan = document.getElementById(`${inputId}AZN`);
    const eurSpan = document.getElementById(`${inputId}EUR`);
    
    if (aznSpan && eurSpan && window.CurrencyService) {
        const aznPrice = CurrencyService.convert(usdPrice, "AZN");
        const eurPrice = CurrencyService.convert(usdPrice, "EUR");
        
        // Get localized free text
        const currentLang = localStorage.getItem("language") || "en";
        const t = window.translations || {};
        const freeText = t.button_free || (currentLang === "az" ? "Pulsuz" : currentLang === "ru" ? "Бесплатно" : "Free");
        
        if (usdPrice === 0) {
            aznSpan.textContent = freeText;
            eurSpan.textContent = freeText;
            aznSpan.classList.add("free-text");
            eurSpan.classList.add("free-text");
        } else {
            aznSpan.textContent = aznPrice.toFixed(2);
            eurSpan.textContent = eurPrice.toFixed(2);
            aznSpan.classList.remove("free-text");
            eurSpan.classList.remove("free-text");
        }
    }
}

// Update all seat converted prices (call this after exchange rate changes)
function updateAllSeatConvertedPrices() {
    const seatTypeMap = {
        "Window": "windowSeatPrice",
        "Middle": "middleSeatPrice",
        "Aisle": "aisleSeatPrice"
    };
    
    seatPricingData.forEach(item => {
        const inputId = seatTypeMap[item.seatType];
        if (inputId) {
            updateSeatConvertedPrices(inputId, item.price);
        }
    });
}

function attachSeatPricingEventListeners() {
    const form = document.getElementById("seatsPricingForm");
    const freeButtons = form.querySelectorAll(".free-btn");
    const priceInputs = form.querySelectorAll(".price-input");

    // Add numeric validation to all price inputs
    priceInputs.forEach(input => {
        input.addEventListener("keydown", preventNonNumericInput);
    });

    // Free button handlers
    freeButtons.forEach(btn => {
        btn.addEventListener("click", (e) => {
            e.preventDefault();
            const targetInputId = btn.getAttribute("data-target");
            const targetInput = document.getElementById(targetInputId);
            if (targetInput) {
                targetInput.value = "0.00";
                updateSeatConvertedPrices(targetInputId, 0);
                checkSeatsFormChanges();
            }
        });
    });
    
    // Input change handlers
    priceInputs.forEach(input => {
        input.addEventListener("input", () => {
            const usdPrice = parseFloat(input.value) || 0;
            updateSeatConvertedPrices(input.id, usdPrice);
            checkSeatsFormChanges();
        });
    });

    // Form submit handler
    form.addEventListener("submit", handleSeatPricingSave);
}

function checkSeatsFormChanges() {
    const form = document.getElementById("seatsPricingForm");
    const saveButton = form.querySelector(".save-btn");
    
    const windowInput = document.getElementById("windowSeatPrice");
    const middleInput = document.getElementById("middleSeatPrice");
    const aisleInput = document.getElementById("aisleSeatPrice");
    
    let hasChanges = false;
    
    const inputs = [windowInput, middleInput, aisleInput];
    inputs.forEach(input => {
        if (input) {
            const seatTypeId = parseInt(input.getAttribute("data-seat-type-id"));
            const currentValue = parseFloat(input.value) || 0;
            const originalValue = originalSeatsData[seatTypeId] || 0;
            
            if (Math.abs(currentValue - originalValue) > 0.001) {
                hasChanges = true;
            }
        }
    });
    
    if (saveButton) {
        saveButton.disabled = !hasChanges;
        if (!hasChanges) {
            saveButton.style.cursor = "not-allowed";
        } else {
            saveButton.style.cursor = "pointer";
        }
    }
}

async function handleSeatPricingSave(e) {
    e.preventDefault();

    const successMessage = document.getElementById("seatsSuccessMessage");
    const errorState = document.getElementById("seatsErrorState");
    const errorMessage = document.getElementById("seatsErrorMessage");

    successMessage.style.display = "none";
    errorState.style.display = "none";

    const updates = [
        { id: document.getElementById("windowSeatPrice").getAttribute("data-seat-type-id"), price: parseFloat(document.getElementById("windowSeatPrice").value) },
        { id: document.getElementById("middleSeatPrice").getAttribute("data-seat-type-id"), price: parseFloat(document.getElementById("middleSeatPrice").value) },
        { id: document.getElementById("aisleSeatPrice").getAttribute("data-seat-type-id"), price: parseFloat(document.getElementById("aisleSeatPrice").value) }
    ];

    try {
        const token = localStorage.getItem("access_token");

        for (const update of updates) {
            const response = await fetch(`${API_BASE}/seattypepricing/${update.id}`, {
                method: "PUT",
                headers: {
                    "Content-Type": "application/json",
                    "Authorization": `Bearer ${token}`
                },
                body: JSON.stringify({ price: update.price })
            });

            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }
        }

        // Show success message
        successMessage.style.display = "flex";
        setTimeout(() => {
            successMessage.style.display = "none";
        }, 5000);

        // Reload data
        await loadSeatsSection();

    } catch (error) {
        console.error("[Seats] Error saving seat pricing:", error);
        errorMessage.textContent = error.message || "Error updating seat pricing";
        errorState.style.display = "block";
    }
}

/* ═══════════════════════════════════════════════════════════════
   EXTRAS PRICING SECTION
   ═══════════════════════════════════════════════════════════════ */

let extrasPricingData = [];
let originalExtrasData = {}; // Store original values for change detection

// Localization mapping for extra titles
function getLocalizedExtraTitle(title) {
    const t = window.translations || {};
    const titleMap = {
        'No extra baggage': t.extra_no_baggage || title,
        '20 kg Checked Bag': t.extra_20kg_bag || title,
        '32 kg Checked Bag': t.extra_32kg_bag || title,
        'Standard Meal': t.extra_standard_meal || title,
        'Vegetarian Meal': t.extra_vegetarian_meal || title,
        'Premium Meal': t.extra_premium_meal || title,
        'No assistance': t.extra_no_assistance || title,
        'Wheelchair Assistance': t.extra_wheelchair || title,
        'Medical Assistance': t.extra_medical || title
    };
    return titleMap[title] || title;
}

// Localization mapping for categories
function getLocalizedCategory(category) {
    const t = window.translations || {};
    const categoryMap = {
        'Baggage': t.extra_category_baggage || category,
        'Meal': t.extra_category_meal || category,
        'Assistance': t.extra_category_assistance || category
    };
    return categoryMap[category] || category;
}

async function loadExtrasSection() {
    const loadingState = document.getElementById("extrasLoadingState");
    const errorState = document.getElementById("extrasErrorState");
    const form = document.getElementById("extrasPricingForm");
    const successMessage = document.getElementById("extrasSuccessMessage");

    // Show loading
    loadingState.style.display = "flex";
    errorState.style.display = "none";
    form.style.display = "none";
    successMessage.style.display = "none";

    try {
        const token = localStorage.getItem("access_token");
        const response = await fetch(`${API_BASE}/extras`, {
            headers: {
                "Authorization": `Bearer ${token}`
            }
        });

        if (!response.ok) {
            throw new Error(`HTTP ${response.status}`);
        }

        extrasPricingData = await response.json();

        // Populate form
        populateExtrasPricingForm();

        // Hide loading, show form
        loadingState.style.display = "none";
        form.style.display = "block";

    } catch (error) {
        console.error("[Extras] Error loading extras pricing:", error);
        loadingState.style.display = "none";
        errorState.style.display = "block";
    }
}

function populateExtrasPricingForm() {
    const container = document.getElementById("extrasListContainer");
    const t = window.translations || {};
    container.innerHTML = "";
    
    // Reset original data
    originalExtrasData = {};
    
    // Define permanently free extras (these should always be 0 and read-only)
    const permanentlyFreeExtras = [
        "No Extra Baggage",        // English
        "Əlavə baqaj yoxdur",     // Azerbaijani
        "Standard Meal",           // English
        "Standart yemək",         // Azerbaijani
        "No Assistance",           // English
        "Yardım yoxdur"           // Azerbaijani
    ];

    extrasPricingData.forEach(extra => {
        // Check if this extra should be permanently free
        const isPermanentlyFree = permanentlyFreeExtras.some(freeTitle => 
            extra.title.toLowerCase().includes(freeTitle.toLowerCase()) ||
            freeTitle.toLowerCase().includes(extra.title.toLowerCase())
        );
        
        // Store original price in USD for change detection
        originalExtrasData[extra.id] = extra.price;
        
        const itemDiv = document.createElement("div");
        itemDiv.className = "extra-pricing-item";
        if (isPermanentlyFree) {
            itemDiv.classList.add("permanently-free");
        }
        itemDiv.setAttribute("data-extra-id", extra.id);
        
        const localizedTitle = getLocalizedExtraTitle(extra.title);
        const localizedCategory = getLocalizedCategory(extra.category);
        
        // Get free text based on current language
        const currentLang = localStorage.getItem("language") || "en";
        const t = window.translations || {};
        const freeText = t.button_free || (currentLang === "az" ? "Pulsuz" : currentLang === "ru" ? "Бесплатно" : "Free");
        
        // Convert prices
        const aznPrice = window.CurrencyService 
            ? CurrencyService.convert(extra.price, "AZN")
            : extra.price * 1.7;
        const eurPrice = window.CurrencyService 
            ? CurrencyService.convert(extra.price, "EUR")
            : extra.price * 0.92;

        itemDiv.innerHTML = `
            <div class="extra-item-header">
                <span class="extra-item-name">${escapeHtml(localizedTitle)}</span>
                <span class="extra-item-category">${escapeHtml(localizedCategory)}</span>
            </div>
            <div class="pricing-input-group">
                <span class="currency-symbol">$</span>
                <input 
                    type="number" 
                    class="price-input extra-price-input" 
                    min="0" 
                    step="0.01"
                    value="${isPermanentlyFree ? '0.00' : extra.price.toFixed(2)}"
                    data-extra-id="${extra.id}"
                    ${isPermanentlyFree ? 'readonly disabled' : 'required'}>
                <button type="button" class="free-btn extra-free-btn" data-extra-id="${extra.id}" ${isPermanentlyFree ? 'disabled style="opacity: 0.5; cursor: not-allowed;"' : ''}>
                    <span data-lang="button_free">${t.button_free || 'Free'}</span>
                </button>
            </div>
            <div class="extra-converted-prices">
                <div class="extra-converted-price">
                    <span class="currency-label">₼ AZN:</span>
                    <span class="converted-value ${extra.price === 0 || isPermanentlyFree ? 'free-text' : ''}" data-extra-id="${extra.id}" data-currency="AZN">
                        ${extra.price === 0 || isPermanentlyFree ? freeText : aznPrice.toFixed(2)}
                    </span>
                </div>
                <div class="extra-converted-price">
                    <span class="currency-label">€ EUR:</span>
                    <span class="converted-value ${extra.price === 0 || isPermanentlyFree ? 'free-text' : ''}" data-extra-id="${extra.id}" data-currency="EUR">
                        ${extra.price === 0 || isPermanentlyFree ? freeText : eurPrice.toFixed(2)}
                    </span>
                </div>
            </div>
        `;

        container.appendChild(itemDiv);
    });

    // Re-apply translations to dynamically added buttons
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }

    // Attach event listeners
    attachExtrasPricingEventListeners();
    
    // Check initial button state
    checkExtrasFormChanges();
}

function attachExtrasPricingEventListeners() {
    const form = document.getElementById("extrasPricingForm");
    const freeButtons = form.querySelectorAll(".extra-free-btn");
    const priceInputs = form.querySelectorAll(".extra-price-input");

    // Add numeric validation to all price inputs (except disabled/readonly ones)
    priceInputs.forEach(input => {
        if (!input.disabled && !input.readOnly) {
            input.addEventListener("keydown", preventNonNumericInput);
        }
    });

    // Free button handlers
    freeButtons.forEach(btn => {
        btn.addEventListener("click", (e) => {
            e.preventDefault();
            
            // Skip if button is disabled (permanently free extras)
            if (btn.disabled) return;
            
            const extraId = btn.getAttribute("data-extra-id");
            const targetInput = form.querySelector(`.extra-price-input[data-extra-id="${extraId}"]`);
            if (targetInput && !targetInput.disabled) {
                targetInput.value = "0.00";
                updateExtraConvertedPrices(extraId, 0);
                checkExtrasFormChanges();
            }
        });
    });
    
    // Input change handlers
    priceInputs.forEach(input => {
        // Skip permanently free extras (readonly/disabled)
        if (input.disabled || input.readOnly) return;
        
        input.addEventListener("input", () => {
            const extraId = input.getAttribute("data-extra-id");
            const usdPrice = parseFloat(input.value) || 0;
            updateExtraConvertedPrices(extraId, usdPrice);
            checkExtrasFormChanges();
        });
    });

    // Form submit handler
    form.addEventListener("submit", handleExtrasPricingSave);
}

// Helper function to update converted prices for an extra
function updateExtraConvertedPrices(extraId, usdPrice) {
    const aznSpan = document.querySelector(`.converted-value[data-extra-id="${extraId}"][data-currency="AZN"]`);
    const eurSpan = document.querySelector(`.converted-value[data-extra-id="${extraId}"][data-currency="EUR"]`);
    
    if (aznSpan && eurSpan && window.CurrencyService) {
        const currentLang = localStorage.getItem("language") || "en";
        const t = window.translations || {};
        const freeText = t.button_free || (currentLang === "az" ? "Pulsuz" : currentLang === "ru" ? "Бесплатно" : "Free");
        
        if (usdPrice === 0) {
            aznSpan.textContent = freeText;
            eurSpan.textContent = freeText;
            aznSpan.classList.add("free-text");
            eurSpan.classList.add("free-text");
        } else {
            const aznPrice = CurrencyService.convert(usdPrice, "AZN");
            const eurPrice = CurrencyService.convert(usdPrice, "EUR");
            
            aznSpan.textContent = aznPrice.toFixed(2);
            eurSpan.textContent = eurPrice.toFixed(2);
            aznSpan.classList.remove("free-text");
            eurSpan.classList.remove("free-text");
        }
    }
}

// Update all extras converted prices (call this after exchange rate changes)
function updateAllExtrasConvertedPrices() {
    const priceInputs = document.querySelectorAll(".extra-price-input");
    priceInputs.forEach(input => {
        const extraId = input.getAttribute("data-extra-id");
        const usdPrice = parseFloat(input.value) || 0;
        updateExtraConvertedPrices(extraId, usdPrice);
    });
}

function checkExtrasFormChanges() {
    const form = document.getElementById("extrasPricingForm");
    const saveButton = form.querySelector(".save-btn");
    const priceInputs = form.querySelectorAll(".extra-price-input");
    
    let hasChanges = false;
    
    priceInputs.forEach(input => {
        const extraId = parseInt(input.getAttribute("data-extra-id"));
        const currentValue = parseFloat(input.value) || 0;
        const originalValue = originalExtrasData[extraId] || 0;
        
        if (Math.abs(currentValue - originalValue) > 0.001) {
            hasChanges = true;
        }
    });
    
    if (saveButton) {
        saveButton.disabled = !hasChanges;
        if (!hasChanges) {
            saveButton.style.cursor = "not-allowed";
        } else {
            saveButton.style.cursor = "pointer";
        }
    }
}

async function handleExtrasPricingSave(e) {
    e.preventDefault();

    const successMessage = document.getElementById("extrasSuccessMessage");
    const errorState = document.getElementById("extrasErrorState");
    const errorMessage = document.getElementById("extrasErrorMessage");

    successMessage.style.display = "none";
    errorState.style.display = "none";

    const inputs = document.querySelectorAll(".extra-price-input");
    const updates = [];

    inputs.forEach(input => {
        updates.push({
            id: parseInt(input.getAttribute("data-extra-id")),
            price: parseFloat(input.value)
        });
    });

    try {
        const token = localStorage.getItem("access_token");

        for (const update of updates) {
            const response = await fetch(`${API_BASE}/extras/${update.id}`, {
                method: "PUT",
                headers: {
                    "Content-Type": "application/json",
                    "Authorization": `Bearer ${token}`
                },
                body: JSON.stringify({ price: update.price })
            });

            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }
        }

        // Show success message
        successMessage.style.display = "flex";
        setTimeout(() => {
            successMessage.style.display = "none";
        }, 5000);

        // Reload data
        await loadExtrasSection();

    } catch (error) {
        console.error("[Extras] Error saving extras pricing:", error);
        errorMessage.textContent = error.message || "Error updating extras pricing";
        errorState.style.display = "block";
    }
}

function escapeHtml(text) {
    if (!text) return '';
    const map = {
        '&': '&amp;',
        '<': '&lt;',
        '>': '&gt;',
        '"': '&quot;',
        "'": '&#039;'
    };
    return String(text).replace(/[&<>"']/g, m => map[m]);
}


/* ═══════════════════════════════════════════════════════════════
   ADMIN PROFILE NAME UPDATE
   ═══════════════════════════════════════════════════════════════ */

// Update admin profile name in dropdown
function updateAdminProfileName(firstName, lastName) {
    const adminProfileName = document.getElementById("adminProfileName");
    if (adminProfileName && firstName && lastName) {
        adminProfileName.textContent = `${firstName} ${lastName}`;
    }
}

/* ═══════════════════════════════════════════════════════════════
   PASSWORD TOGGLE FUNCTIONALITY
   ═══════════════════════════════════════════════════════════════ */

function initializePasswordToggle() {
    const toggleButtons = document.querySelectorAll(".password-toggle-btn");
    
    toggleButtons.forEach(button => {
        button.addEventListener("click", (e) => {
            e.preventDefault(); // Prevent form submission
            const targetId = button.getAttribute("data-target");
            const input = document.getElementById(targetId);
            const icon = button.querySelector(".eye-icon");
            
            if (input && icon) {
                if (input.type === "password") {
                    input.type = "text";
                    icon.src = "../../assets/images/icons/eye.svg";
                } else {
                    input.type = "password";
                    icon.src = "../../assets/images/icons/eye-closed.svg";
                }
            }
        });
    });
}

/* ═══════════════════════════════════════════════════════════════
   FORM CHANGE DETECTION FOR SAVE BUTTONS
   ═══════════════════════════════════════════════════════════════ */

let originalReservationRulesData = null;
let originalExchangeRatesData = null;

function initializeFormChangeDetection() {
    // Reservation Rules Form
    const reservationForm = document.getElementById("reservationRulesForm");
    const reservationSaveBtn = reservationForm?.querySelector("button[type='submit']");
    
    if (reservationForm && reservationSaveBtn) {
        // Disable button by default
        reservationSaveBtn.disabled = true;
        reservationSaveBtn.style.cursor = "not-allowed";
        
        // Store original values when form is loaded
        const refundOver7d = document.getElementById("refund-over7d");
        const refund24h7d = document.getElementById("refund-24h7d");
        const refund3h24h = document.getElementById("refund-3h24h");
        // NOTE: Cancellation checkbox elements removed - now using fixed rules
        
        function captureReservationOriginalValues() {
            originalReservationRulesData = {
                refundOver7d: refundOver7d?.value || "",
                refund24h7d: refund24h7d?.value || "",
                refund3h24h: refund3h24h?.value || ""
                // NOTE: Cancellation settings removed - now using fixed rules
            };
        }
        
        function checkReservationChanges() {
            if (!originalReservationRulesData) return;
            
            const hasChanges = 
                refundOver7d.value !== originalReservationRulesData.refundOver7d ||
                refund24h7d.value !== originalReservationRulesData.refund24h7d ||
                refund3h24h.value !== originalReservationRulesData.refund3h24h;
                // NOTE: Cancellation settings removed - now using fixed rules
            
            reservationSaveBtn.disabled = !hasChanges;
            reservationSaveBtn.style.cursor = hasChanges ? "pointer" : "not-allowed";
        }
        
        // Capture initial values
        setTimeout(captureReservationOriginalValues, 100);
        
        // Listen for changes
        [refundOver7d, refund24h7d, refund3h24h].forEach(field => {
            if (field) {
                field.addEventListener("input", checkReservationChanges);
                field.addEventListener("change", checkReservationChanges);
            }
        });
    }
    
    // Exchange Rates Form
    const exchangeRatesForm = document.getElementById("exchangeRatesForm");
    const exchangeRatesSaveBtn = exchangeRatesForm?.querySelector("button[type='submit']");
    
    if (exchangeRatesForm && exchangeRatesSaveBtn) {
        // Disable button by default
        exchangeRatesSaveBtn.disabled = true;
        exchangeRatesSaveBtn.style.cursor = "not-allowed";
        
        const exchangeRateAZN = document.getElementById("exchangeRateAZN");
        const exchangeRateEUR = document.getElementById("exchangeRateEUR");
        
        // Add numeric validation to exchange rate inputs
        [exchangeRateAZN, exchangeRateEUR].forEach(field => {
            if (field) {
                field.addEventListener("keydown", preventNonNumericInput);
            }
        });
        
        function captureExchangeOriginalValues() {
            originalExchangeRatesData = {
                azn: exchangeRateAZN?.value || "",
                eur: exchangeRateEUR?.value || ""
            };
        }
        
        function checkExchangeChanges() {
            if (!originalExchangeRatesData) return;
            
            const hasChanges = 
                exchangeRateAZN.value !== originalExchangeRatesData.azn ||
                exchangeRateEUR.value !== originalExchangeRatesData.eur;
            
            exchangeRatesSaveBtn.disabled = !hasChanges;
            exchangeRatesSaveBtn.style.cursor = hasChanges ? "pointer" : "not-allowed";
        }
        
        // Capture initial values
        setTimeout(captureExchangeOriginalValues, 100);
        
        // Listen for changes
        [exchangeRateAZN, exchangeRateEUR].forEach(field => {
            if (field) {
                field.addEventListener("input", checkExchangeChanges);
            }
        });
    }
}

// Update the original values after successful save
function updateOriginalReservationRulesData() {
    const refundOver7d = document.getElementById("refund-over7d");
    const refund24h7d = document.getElementById("refund-24h7d");
    const refund3h24h = document.getElementById("refund-3h24h");
    const allowCancelUnder3h = document.getElementById("allow-cancel-under3h");
    const allowCancelCheckin = document.getElementById("allow-cancel-checkin");
    
    originalReservationRulesData = {
        refundOver7d: refundOver7d?.value || "",
        refund24h7d: refund24h7d?.value || "",
        refund3h24h: refund3h24h?.value || "",
        allowCancelUnder3h: allowCancelUnder3h?.checked || false,
        allowCancelCheckin: allowCancelCheckin?.checked || false
    };
}

function updateOriginalExchangeRatesData() {
    const exchangeRateAZN = document.getElementById("exchangeRateAZN");
    const exchangeRateEUR = document.getElementById("exchangeRateEUR");
    
    originalExchangeRatesData = {
        azn: exchangeRateAZN?.value || "",
        eur: exchangeRateEUR?.value || ""
    };
}

