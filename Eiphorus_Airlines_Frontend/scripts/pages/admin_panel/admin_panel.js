/* ═══════════════════════════════════════════════════════════════
   ADMIN PANEL
   ═══════════════════════════════════════════════════════════════ */

const API_BASE = "http://localhost:5123/api";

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
        // Not an admin - show access denied and redirect
        alert(window.translations?.access_denied_message || 
              "You do not have administrator permissions to access this page.");
        window.location.href = "../home/home.html";
        return false;
    }

    return true;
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
    loadDashboardStats();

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
    });
});

/* ═══════════════════════════════════════════════════════════════
   ACCOUNT INFO
   ═══════════════════════════════════════════════════════════════ */

function initializeAccountInfo() {
    const currentUser = JSON.parse(localStorage.getItem("current_user") || "{}");
    
    const accountFullName = document.getElementById("accountFullName");
    const accountParticipantNumber = document.getElementById("accountParticipantNumber");
    
    if (accountFullName && currentUser.fullName) {
        accountFullName.textContent = currentUser.fullName;
    }
    
    if (accountParticipantNumber && currentUser.participantNumber) {
        accountParticipantNumber.textContent = currentUser.participantNumber;
    }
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

    // Close dropdown when a language is selected (global language.js handles the actual switching)
    languageMenu.addEventListener("click", (e) => {
        if (e.target.closest("[data-lang-btn]")) {
            languageMenu.classList.remove("active");
        }
    });
}

/* ═══════════════════════════════════════════════════════════════
   ACCOUNT DROPDOWN
   ═══════════════════════════════════════════════════════════════ */

function initializeAccountDropdown() {
    const accountToggle = document.getElementById("accountToggle");
    const accountMenu = document.getElementById("accountMenu");
    const logoutBtn = document.getElementById("logoutBtn");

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
   NAVIGATION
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

            // Close mobile menu after selection
            closeMobileMenu();

            // Re-apply translations to newly displayed section
            if (typeof applyLanguage === "function") {
                applyLanguage();
            }
        });
    });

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
   RESPONSIVE MOBILE MENU
   ═══════════════════════════════════════════════════════════════ */

function initializeResponsiveMenu() {
    const hamburgerMenu = document.getElementById("hamburgerMenu");
    const sidebar = document.getElementById("adminSidebar");
    const overlay = document.getElementById("sidebarOverlay");

    if (!hamburgerMenu || !sidebar || !overlay) return;

    // Toggle menu
    hamburgerMenu.addEventListener("click", () => {
        hamburgerMenu.classList.toggle("active");
        sidebar.classList.toggle("active");
        overlay.classList.toggle("active");
    });

    // Close menu when clicking overlay
    overlay.addEventListener("click", () => {
        closeMobileMenu();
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
    const totalBookings = document.getElementById("totalBookings");
    const totalRevenue = document.getElementById("totalRevenue");
    
    const errorText = (window.translations && window.translations.error) || "Error";
    
    if (totalUsers && totalUsers.textContent === "Error") {
        totalUsers.textContent = errorText;
    }
    if (totalFlights && totalFlights.textContent === "Error") {
        totalFlights.textContent = errorText;
    }
    if (totalBookings && totalBookings.textContent === "Error") {
        totalBookings.textContent = errorText;
    }
    if (totalRevenue && totalRevenue.textContent === "Error") {
        totalRevenue.textContent = errorText;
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

async function loadDashboardStats() {
    try {
        // Fetch dashboard stats from backend using apiFetch
        const response = await apiFetch("/admin/dashboard/stats");
        
        if (!response || !response.ok) {
            console.error("Failed to load dashboard stats:", response?.status);
            const errorText = (window.translations && window.translations.error) || "Error";
            document.getElementById("totalUsers").textContent = errorText;
            document.getElementById("totalFlights").textContent = errorText;
            document.getElementById("totalBookings").textContent = errorText;
            document.getElementById("totalRevenue").textContent = errorText;
            return;
        }

        const stats = await response.json();
        
        // Update stats display
        document.getElementById("totalUsers").textContent = stats.totalUsers.toLocaleString();
        document.getElementById("totalFlights").textContent = stats.totalFlights.toLocaleString();
        document.getElementById("totalBookings").textContent = stats.totalBookings.toLocaleString();
        
        // Format revenue with currency symbol
        const formattedRevenue = new Intl.NumberFormat('en-US', {
            style: 'currency',
            currency: 'USD',
            minimumFractionDigits: 0,
            maximumFractionDigits: 0
        }).format(stats.totalRevenue);
        
        document.getElementById("totalRevenue").textContent = formattedRevenue;
        
    } catch (error) {
        console.error("Failed to load dashboard stats:", error);
        const errorText = (window.translations && window.translations.error) || "Error";
        document.getElementById("totalUsers").textContent = errorText;
        document.getElementById("totalFlights").textContent = errorText;
        document.getElementById("totalBookings").textContent = errorText;
        document.getElementById("totalRevenue").textContent = errorText;
    }
}

/* ═══════════════════════════════════════════════════════════════
   BOOKINGS DATA
   ═══════════════════════════════════════════════════════════════ */

let bookingsData = null;

async function loadBookingsData() {
    // If already loaded, just render
    if (bookingsData) {
        renderBookingsTable(bookingsData);
        return;
    }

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

        renderBookingsTable(bookingsData);
        
    } catch (error) {
        console.error("Failed to load bookings:", error);
        showBookingsState("error");
    }
}

function showBookingsState(state) {
    const loading = document.getElementById("bookingsLoading");
    const error = document.getElementById("bookingsError");
    const noData = document.getElementById("bookingsNoData");
    const table = document.getElementById("bookingsTableContainer");

    // Hide all
    if (loading) loading.style.display = "none";
    if (error) error.style.display = "none";
    if (noData) noData.style.display = "none";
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
        case "table":
            if (table) table.style.display = "block";
            break;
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

        // Status
        const statusCell = document.createElement("td");
        const statusSpan = document.createElement("span");
        statusSpan.className = "booking-status";
        
        // Get localized status text - use global translations from language.js
        const statusKey = `bookings_status_${booking.status.toLowerCase()}`;
        const statusText = (window.translations && window.translations[statusKey]) || booking.status;
        statusSpan.textContent = statusText;
        
        // Add status-specific class
        statusSpan.classList.add(`status-${booking.status.toLowerCase()}`);
        
        statusCell.appendChild(statusSpan);
        row.appendChild(statusCell);

        // Details button
        const detailsCell = document.createElement("td");
        const detailsBtn = document.createElement("button");
        detailsBtn.className = "booking-details-btn";
        detailsBtn.setAttribute("data-lang", "bookings_table_details");
        const detailsText = (window.translations && window.translations.bookings_table_details) || "Details";
        detailsBtn.textContent = detailsText;
        detailsBtn.disabled = true; // Placeholder - not functional yet
        detailsCell.appendChild(detailsBtn);
        row.appendChild(detailsCell);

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
        // Get the status class to determine the booking status
        const classList = Array.from(statusElement.classList);
        const statusClass = classList.find(cls => cls.startsWith("status-"));
        
        if (statusClass) {
            // Extract status value (e.g., "status-confirmed" -> "confirmed")
            const status = statusClass.replace("status-", "");
            
            // Get localized text from translations
            const statusKey = `bookings_status_${status}`;
            if (window.translations && window.translations[statusKey]) {
                statusElement.textContent = window.translations[statusKey];
            }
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
        detailsBtn.className = "user-details-btn";
        detailsBtn.setAttribute("data-lang", "users_table_details");
        const detailsText = (window.translations && window.translations.users_table_details) || "Details";
        detailsBtn.textContent = detailsText;
        detailsBtn.addEventListener("click", () => showUserDetailsModal(user));
        detailsCell.appendChild(detailsBtn);
        row.appendChild(detailsCell);

        // Delete button
        const deleteCell = document.createElement("td");
        const deleteBtn = document.createElement("button");
        deleteBtn.className = "user-delete-btn";
        deleteBtn.setAttribute("data-lang", "users_table_delete");
        const deleteText = (window.translations && window.translations.users_table_delete) || "Delete Account";
        deleteBtn.textContent = deleteText;
        deleteBtn.addEventListener("click", () => deleteUserAccount(user.id, user.fullName));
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
    if (!searchInput) return;

    searchInput.addEventListener("input", (e) => {
        filterUsers(e.target.value);
    });
}

function filterUsers(searchTerm) {
    if (!usersData) return;

    const term = searchTerm.toLowerCase().trim();

    if (!term) {
        // No search term - show all users
        filteredUsersData = usersData;
        renderUsersTable(usersData);
        return;
    }

    // Filter users by: Full Name, Participant Code, Email, Phone
    filteredUsersData = usersData.filter(user => {
        return (
            user.fullName.toLowerCase().includes(term) ||
            user.participantNumber.toLowerCase().includes(term) ||
            (user.email && user.email.toLowerCase().includes(term)) ||
            (user.phoneNumber && user.phoneNumber.toLowerCase().includes(term))
        );
    });

    renderUsersTable(filteredUsersData);
}

/* ═══════════════════════════════════════════════════════════════
   USER DETAILS MODAL
   ═══════════════════════════════════════════════════════════════ */

function showUserDetailsModal(user) {
    const modal = document.getElementById("userDetailsModal");
    if (!modal) return;

    // Populate modal fields
    document.getElementById("modalUserEmail").textContent = user.email || "-";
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
   DELETE USER ACCOUNT
   ═══════════════════════════════════════════════════════════════ */

async function deleteUserAccount(userId, userFullName) {
    // Confirmation
    const confirmMessage = window.translations?.users_delete_confirm || 
        "Are you sure you want to delete this user account? This action cannot be undone.";
    
    if (!confirm(confirmMessage)) {
        return;
    }

    try {
        // Use the admin-specific delete endpoint
        const response = await apiFetch(`/admin/users/${userId}`, {
            method: "DELETE"
        });

        if (!response || !response.ok) {
            const errorMessage = window.translations?.users_delete_error || 
                "Error deleting user account.";
            alert(errorMessage);
            return;
        }

        // Success
        const successMessage = window.translations?.users_delete_success || 
            "User account deleted successfully.";
        alert(successMessage);

        // Remove user from local data
        usersData = usersData.filter(u => u.id !== userId);
        filteredUsersData = filteredUsersData.filter(u => u.id !== userId);

        // Re-render table
        renderUsersTable(filteredUsersData);

        // Reload dashboard stats
        loadDashboardStats();

    } catch (error) {
        console.error("Failed to delete user account:", error);
        const errorMessage = window.translations?.users_delete_error || 
            "Error deleting user account.";
        alert(errorMessage);
    }
}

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

async function loadFlightsData() {
    // If already loaded, just render
    if (flightsData) {
        renderFlightsTable(flightsData);
        return;
    }

    // Show loading state
    showFlightsState("loading");

    try {
        const response = await apiFetch("/admin/flights");
        
        if (!response || !response.ok) {
            console.error("Failed to load flights:", response?.status);
            showFlightsState("error");
            return;
        }

        flightsData = await response.json();
        filteredFlightsData = flightsData;
        
        if (!flightsData || flightsData.length === 0) {
            showFlightsState("no-data");
            return;
        }

        renderFlightsTable(flightsData);
        initializeFlightsSearch();
        
    } catch (error) {
        console.error("Failed to load flights:", error);
        showFlightsState("error");
    }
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

    if (!flights || flights.length === 0) {
        showFlightsState("no-results");
        return;
    }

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
        routeSpan.textContent = `${flight.routeFrom} → ${flight.routeTo}`;
        routeCell.appendChild(routeSpan);
        row.appendChild(routeCell);

        // Type
        const typeCell = document.createElement("td");
        const typeSpan = document.createElement("span");
        typeSpan.className = "flight-type";
        
        // Get localized type text
        const typeKey = `flights_type_${flight.tripType.toLowerCase()}`;
        const typeText = (window.translations && window.translations[typeKey]) || flight.tripType;
        typeSpan.textContent = typeText;
        typeSpan.setAttribute("data-original-type", flight.tripType);
        
        typeCell.appendChild(typeSpan);
        row.appendChild(typeCell);

        // Aircraft
        const aircraftCell = document.createElement("td");
        const aircraftSpan = document.createElement("span");
        aircraftSpan.className = "flight-aircraft";
        aircraftSpan.textContent = flight.aircraftModel;
        aircraftCell.appendChild(aircraftSpan);
        row.appendChild(aircraftCell);

        // Departure Date
        const depDateCell = document.createElement("td");
        depDateCell.textContent = formatDisplayDate(flight.departureDate);
        row.appendChild(depDateCell);

        // Departure Time
        const depTimeCell = document.createElement("td");
        const depTimeDiv = document.createElement("div");
        depTimeDiv.className = "flight-time-info";
        depTimeDiv.textContent = flight.departureTime;
        
        const depDetails = document.createElement("span");
        depDetails.className = "flight-time-details";
        depDetails.textContent = `(${flight.departureUtcOffset} • ${flight.departureCity})`;
        
        depTimeDiv.appendChild(depDetails);
        depTimeCell.appendChild(depTimeDiv);
        row.appendChild(depTimeCell);

        // Arrival Date
        const arrDateCell = document.createElement("td");
        arrDateCell.textContent = formatDisplayDate(flight.arrivalDate);
        row.appendChild(arrDateCell);

        // Arrival Time
        const arrTimeCell = document.createElement("td");
        const arrTimeDiv = document.createElement("div");
        arrTimeDiv.className = "flight-time-info";
        arrTimeDiv.textContent = flight.arrivalTime;
        
        const arrDetails = document.createElement("span");
        arrDetails.className = "flight-time-details";
        arrDetails.textContent = `(${flight.arrivalUtcOffset} • ${flight.arrivalCity})`;
        
        arrTimeDiv.appendChild(arrDetails);
        arrTimeCell.appendChild(arrTimeDiv);
        row.appendChild(arrTimeCell);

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
        filterFlights(e.target.value);
    });
}

function filterFlights(searchTerm) {
    if (!flightsData) return;

    const term = searchTerm.toLowerCase().trim();

    if (!term) {
        // No search term - show all flights
        filteredFlightsData = flightsData;
        renderFlightsTable(flightsData);
        return;
    }

    // Filter flights by: Flight, Route, Aircraft
    filteredFlightsData = flightsData.filter(flight => {
        const route = `${flight.routeFrom} ${flight.routeTo}`.toLowerCase();
        return (
            flight.flightNumber.toLowerCase().includes(term) ||
            route.includes(term) ||
            flight.aircraftModel.toLowerCase().includes(term)
        );
    });

    renderFlightsTable(filteredFlightsData);
}

/* ═══════════════════════════════════════════════════════════════
   FLIGHT DETAILS MODAL
   ═══════════════════════════════════════════════════════════════ */

function showFlightDetailsModal(flight) {
    const modal = document.getElementById("flightDetailsModal");
    if (!modal) return;

    // Format duration
    const hours = Math.floor(flight.durationMinutes / 60);
    const minutes = flight.durationMinutes % 60;
    const minutesLabel = window.translations?.flights_modal_minutes || "minutes";
    const durationText = hours > 0 
        ? `${hours}h ${minutes}${minutesLabel}` 
        : `${minutes} ${minutesLabel}`;
    
    document.getElementById("modalFlightDuration").textContent = durationText;

    // Populate capacity fields
    document.getElementById("modalTotalSeats").textContent = flight.totalSeats;
    document.getElementById("modalAvailableSeats").textContent = flight.availableSeats;
    document.getElementById("modalReservedSeats").textContent = flight.reservedSeats;
    document.getElementById("modalCheckedInPassengers").textContent = flight.checkedInPassengers;

    // Populate booking statistics
    document.getElementById("modalTotalBookings").textContent = flight.totalBookings;
    document.getElementById("modalConfirmedBookings").textContent = flight.confirmedBookings;
    document.getElementById("modalCheckedInBookings").textContent = flight.checkedInBookings;
    document.getElementById("modalCancelledBookings").textContent = flight.cancelledBookings;

    // Show modal
    modal.style.display = "flex";

    // Apply translations to modal
    if (typeof applyLanguage === "function") {
        applyLanguage();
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
    const closeBtn = document.getElementById("closeFlightModal");
    const closeFooterBtn = document.getElementById("closeFlightModalBtn");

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
        const response = await apiFetch("/admin/aircrafts");
        
        if (!response || !response.ok) {
            console.error("Failed to load aircrafts:", response?.status);
            showAircraftsState("error");
            return;
        }

        aircraftsData = await response.json();
        filteredAircraftsData = aircraftsData;
        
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

        // Manufacturer
        const manufacturerCell = document.createElement("td");
        const manufacturerSpan = document.createElement("span");
        manufacturerSpan.className = "aircraft-manufacturer";
        manufacturerSpan.textContent = aircraft.manufacturer;
        manufacturerCell.appendChild(manufacturerSpan);
        row.appendChild(manufacturerCell);

        // Capacity
        const capacityCell = document.createElement("td");
        const capacitySpan = document.createElement("span");
        capacitySpan.className = "aircraft-capacity";
        capacitySpan.textContent = aircraft.totalCapacity;
        capacityCell.appendChild(capacitySpan);
        row.appendChild(capacityCell);

        // Flights count
        const flightsCell = document.createElement("td");
        const flightsSpan = document.createElement("span");
        flightsSpan.className = "aircraft-flights-count";
        flightsSpan.textContent = aircraft.totalFlights;
        flightsCell.appendChild(flightsSpan);
        row.appendChild(flightsCell);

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
    if (!searchInput) return;

    searchInput.addEventListener("input", (e) => {
        filterAircrafts(e.target.value);
    });
}

function filterAircrafts(searchTerm) {
    if (!aircraftsData) return;

    const term = searchTerm.toLowerCase().trim();

    if (!term) {
        // No search term - show all aircrafts
        filteredAircraftsData = aircraftsData;
        renderAircraftsTable(aircraftsData);
        return;
    }

    // Filter aircrafts by: Model, Manufacturer
    filteredAircraftsData = aircraftsData.filter(aircraft => {
        return (
            aircraft.model.toLowerCase().includes(term) ||
            aircraft.manufacturer.toLowerCase().includes(term)
        );
    });

    renderAircraftsTable(filteredAircraftsData);
}

/* ═══════════════════════════════════════════════════════════════
   AIRCRAFT DETAILS MODAL
   ═══════════════════════════════════════════════════════════════ */

function showAircraftDetailsModal(aircraft) {
    const modal = document.getElementById("aircraftDetailsModal");
    if (!modal) return;

    // Populate basic information
    document.getElementById("modalAircraftModel").textContent = aircraft.model;
    document.getElementById("modalAircraftManufacturer").textContent = aircraft.manufacturer;
    document.getElementById("modalAircraftTotalFlights").textContent = aircraft.totalFlights;
    document.getElementById("modalAircraftTotalSeats").textContent = aircraft.totalCapacity;

    // Populate cabin breakdown
    const breakdownContainer = document.getElementById("modalAircraftCabinBreakdown");
    breakdownContainer.innerHTML = "";

    const t = window.translations || {};

    if (aircraft.economySeats > 0) {
        const item = document.createElement("div");
        item.className = "aircraft-cabin-breakdown-item";
        item.innerHTML = `
            <span class="aircraft-cabin-breakdown-label" data-lang="aircrafts_modal_economy_seats">${t.aircrafts_modal_economy_seats || "Economy Seats"}</span>
            <span class="aircraft-cabin-breakdown-value">${aircraft.economySeats}</span>
        `;
        breakdownContainer.appendChild(item);
    }

    if (aircraft.premiumEconomySeats > 0) {
        const item = document.createElement("div");
        item.className = "aircraft-cabin-breakdown-item";
        item.innerHTML = `
            <span class="aircraft-cabin-breakdown-label" data-lang="aircrafts_modal_premium_economy_seats">${t.aircrafts_modal_premium_economy_seats || "Premium Economy Seats"}</span>
            <span class="aircraft-cabin-breakdown-value">${aircraft.premiumEconomySeats}</span>
        `;
        breakdownContainer.appendChild(item);
    }

    if (aircraft.businessSeats > 0) {
        const item = document.createElement("div");
        item.className = "aircraft-cabin-breakdown-item";
        item.innerHTML = `
            <span class="aircraft-cabin-breakdown-label" data-lang="aircrafts_modal_business_seats">${t.aircrafts_modal_business_seats || "Business Seats"}</span>
            <span class="aircraft-cabin-breakdown-value">${aircraft.businessSeats}</span>
        `;
        breakdownContainer.appendChild(item);
    }

    if (aircraft.firstClassSeats > 0) {
        const item = document.createElement("div");
        item.className = "aircraft-cabin-breakdown-item";
        item.innerHTML = `
            <span class="aircraft-cabin-breakdown-label" data-lang="aircrafts_modal_first_class_seats">${t.aircrafts_modal_first_class_seats || "First Class Seats"}</span>
            <span class="aircraft-cabin-breakdown-value">${aircraft.firstClassSeats}</span>
        `;
        breakdownContainer.appendChild(item);
    }

    // Populate cabin configuration table
    const cabinConfigTbody = document.getElementById("modalAircraftCabinConfig");
    cabinConfigTbody.innerHTML = "";

    if (aircraft.cabins && aircraft.cabins.length > 0) {
        aircraft.cabins.forEach(cabin => {
            const row = document.createElement("tr");
            row.innerHTML = `
                <td>${cabin.cabinClass}</td>
                <td>${cabin.layout}</td>
                <td>${cabin.rows}</td>
                <td>${cabin.seatCount}</td>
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

        // Flights count
        const flightsCell = document.createElement("td");
        const flightsSpan = document.createElement("span");
        flightsSpan.className = "airport-flights-count";
        flightsSpan.textContent = airport.flightCount;
        flightsCell.appendChild(flightsSpan);
        row.appendChild(flightsCell);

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

        // Delete button
        const deleteCell = document.createElement("td");
        const deleteBtn = document.createElement("button");
        deleteBtn.className = "airport-delete-btn";
        deleteBtn.setAttribute("data-lang", "airports_table_delete");
        const deleteText = (window.translations && window.translations.airports_table_delete) || "Delete";
        deleteBtn.textContent = deleteText;
        deleteBtn.addEventListener("click", () => showDeleteAirportModal(airport));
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
    if (!searchInput) return;

    searchInput.addEventListener("input", (e) => {
        filterAirports(e.target.value);
    });
}

function filterAirports(searchTerm) {
    if (!airportsData) return;

    const term = searchTerm.toLowerCase().trim();

    if (!term) {
        // No search term - show all airports
        filteredAirportsData = airportsData;
        renderAirportsTable(airportsData);
        return;
    }

    // Filter airports by: Name, IATA, Country, City
    filteredAirportsData = airportsData.filter(airport => {
        return (
            airport.name.toLowerCase().includes(term) ||
            airport.code.toLowerCase().includes(term) ||
            airport.country.toLowerCase().includes(term) ||
            airport.city.toLowerCase().includes(term)
        );
    });

    renderAirportsTable(filteredAirportsData);
}

/* ═══════════════════════════════════════════════════════════════
   ADD/EDIT AIRPORT MODAL
   ═══════════════════════════════════════════════════════════════ */

let currentEditingAirportId = null;

function showAddAirportModal() {
    currentEditingAirportId = null;
    const modal = document.getElementById("addEditAirportModal");
    const titleElement = document.getElementById("addEditAirportModalTitle");
    
    if (!modal) return;

    // Set title to "Add New Airport"
    titleElement.setAttribute("data-lang", "airports_modal_add_title");
    const addTitle = window.translations?.airports_modal_add_title || "Add New Airport";
    titleElement.textContent = addTitle;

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

function showEditAirportModal(airport) {
    currentEditingAirportId = airport.id;
    const modal = document.getElementById("addEditAirportModal");
    const titleElement = document.getElementById("addEditAirportModalTitle");
    
    if (!modal) return;

    // Set title to "Edit Airport"
    titleElement.setAttribute("data-lang", "airports_modal_edit_title");
    const editTitle = window.translations?.airports_modal_edit_title || "Edit Airport";
    titleElement.textContent = editTitle;

    // Populate form with airport data (we need to fetch full airport with all multilingual fields)
    // For now, we'll use the data we have and note that IATA code is read-only
    document.getElementById("airportFormId").value = airport.id;
    document.getElementById("airportFormCode").value = airport.code;
    
    // Note: We don't have multilingual fields in the list response
    // In a real implementation, we'd fetch full airport details first
    // For now, populate what we have
    clearAirportFormErrors();

    // Show modal
    modal.style.display = "flex";

    // Apply translations
    if (typeof applyLanguage === "function") {
        applyLanguage();
    }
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
            alert(errorData.message || (currentEditingAirportId ? 
                (window.translations?.airports_update_error || "Error updating airport.") :
                (window.translations?.airports_add_error || "Error creating airport.")));
            return;
        }

        // Success
        const successMessage = currentEditingAirportId ?
            (window.translations?.airports_update_success || "Airport updated successfully.") :
            (window.translations?.airports_add_success || "Airport created successfully.");
        alert(successMessage);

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
        alert(errorMessage);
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
                alert(warningMessage);
            } else {
                const errorMessage = errorData.message || 
                     (window.translations?.airports_delete_error || "Error deleting airport.");
                alert(errorMessage);
            }
            return;
        }

        // Success
        const successMessage = window.translations?.airports_delete_success || "Airport deleted successfully.";
        alert(successMessage);

        // Close modal
        closeDeleteAirportModal();

        // Reload airports data
        airportsData = null;
        await loadAirportsData();

    } catch (error) {
        console.error("Failed to delete airport:", error);
        const errorMessage = window.translations?.airports_delete_error || "Error deleting airport.";
        alert(errorMessage);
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
    const totalBookings = document.getElementById("totalBookings");
    const totalRevenue = document.getElementById("totalRevenue");
    
    const errorText = (window.translations && window.translations.error) || "Error";
    
    if (totalUsers && totalUsers.textContent === "Error") {
        totalUsers.textContent = errorText;
    }
    if (totalFlights && totalFlights.textContent === "Error") {
        totalFlights.textContent = errorText;
    }
    if (totalBookings && totalBookings.textContent === "Error") {
        totalBookings.textContent = errorText;
    }
    if (totalRevenue && totalRevenue.textContent === "Error") {
        totalRevenue.textContent = errorText;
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
        
        // Update last updated timestamp
        const lastUpdated = document.getElementById("reportsLastUpdated");
        const timestamp = new Date(reportsData.generatedAt).toLocaleString();
        lastUpdated.textContent = `${window.translations?.reports_last_updated || "Last updated"}: ${timestamp}`;
        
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
    document.getElementById("reportBookingConfirmed").textContent = data.bookingReport.confirmedBookings.toLocaleString();
    document.getElementById("reportBookingCheckedIn").textContent = data.bookingReport.checkedInBookings.toLocaleString();
    document.getElementById("reportBookingCancelled").textContent = data.bookingReport.cancelledBookings.toLocaleString();
    document.getElementById("reportBookingPending").textContent = data.bookingReport.pendingBookings.toLocaleString();
    
    // Revenue Report
    const formatCurrency = (amount) => new Intl.NumberFormat('en-US', {
        style: 'currency',
        currency: 'USD',
        minimumFractionDigits: 0,
        maximumFractionDigits: 0
    }).format(amount);
    
    document.getElementById("reportRevenueIncome").textContent = formatCurrency(data.revenueReport.totalIncome);
    document.getElementById("reportRevenueRefunds").textContent = formatCurrency(data.revenueReport.totalRefunds);
    document.getElementById("reportRevenueBalance").textContent = formatCurrency(data.revenueReport.currentBalance);
    
    // Flight Report
    document.getElementById("reportFlightTotal").textContent = data.flightReport.totalFlights.toLocaleString();
    document.getElementById("reportFlightScheduled").textContent = data.flightReport.scheduledFlights.toLocaleString();
    document.getElementById("reportFlightCompleted").textContent = data.flightReport.completedFlights.toLocaleString();
    document.getElementById("reportFlightCancelled").textContent = data.flightReport.cancelledFlights.toLocaleString();
    document.getElementById("reportFlightDelayed").textContent = data.flightReport.delayedFlights.toLocaleString();
    
    // Passenger Report
    document.getElementById("reportPassengerTotal").textContent = data.passengerReport.totalPassengers.toLocaleString();
    document.getElementById("reportPassengerCheckedIn").textContent = data.passengerReport.checkedInPassengers.toLocaleString();
    document.getElementById("reportPassengerPending").textContent = data.passengerReport.pendingPassengers.toLocaleString();
    
    // Airport Report
    document.getElementById("reportAirportTotal").textContent = data.airportReport.totalAirports.toLocaleString();
    document.getElementById("reportAirportActive").textContent = data.airportReport.activeAirports.toLocaleString();
    
    // Aircraft Report
    document.getElementById("reportAircraftTotal").textContent = data.aircraftReport.totalAircraft.toLocaleString();
    document.getElementById("reportAircraftActive").textContent = data.aircraftReport.activeAircraft.toLocaleString();
    
    // Render Charts
    renderRevenueChart(data.revenueByMonth);
    renderStatusChart(data.bookingsByStatus);
    
    // Render Tables
    renderTopFlightsTable(data.topFlights);
    renderTopAirportsTable(data.topAirports);
}

function renderRevenueChart(monthlyData) {
    const canvas = document.getElementById("revenueByMonthChart");
    const ctx = canvas.getContext("2d");
    
    // Destroy existing chart
    if (revenueChart) {
        revenueChart.destroy();
    }
    
    revenueChart = new Chart(ctx, {
        type: 'line',
        data: {
            labels: monthlyData.map(m => m.monthName),
            datasets: [{
                label: window.translations?.reports_chart_revenue_month || 'Revenue',
                data: monthlyData.map(m => m.revenue),
                borderColor: '#1a73e8',
                backgroundColor: 'rgba(26, 115, 232, 0.1)',
                tension: 0.4,
                fill: true
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: true,
            plugins: {
                legend: {
                    display: false
                }
            },
            scales: {
                y: {
                    beginAtZero: true,
                    ticks: {
                        callback: function(value) {
                            return '$' + value.toLocaleString();
                        }
                    }
                }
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
    
    const colors = {
        'Confirmed': '#34a853',
        'CheckedIn': '#1a73e8',
        'Cancelled': '#ea4335',
        'Pending': '#fbbc04'
    };
    
    statusChart = new Chart(ctx, {
        type: 'doughnut',
        data: {
            labels: statusData.map(s => s.status),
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

function renderTopFlightsTable(flights) {
    const tbody = document.getElementById("topFlightsTableBody");
    tbody.innerHTML = "";
    
    if (!flights || flights.length === 0) {
        const row = document.createElement("tr");
        row.innerHTML = '<td colspan="5" style="text-align: center; color: var(--text-secondary);">No data available</td>';
        tbody.appendChild(row);
        return;
    }
    
    const formatCurrency = (amount) => new Intl.NumberFormat('en-US', {
        style: 'currency',
        currency: 'USD',
        minimumFractionDigits: 0,
        maximumFractionDigits: 0
    }).format(amount);
    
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

function renderTopAirportsTable(airports) {
    const tbody = document.getElementById("topAirportsTableBody");
    tbody.innerHTML = "";
    
    if (!airports || airports.length === 0) {
        const row = document.createElement("tr");
        row.innerHTML = '<td colspan="5" style="text-align: center; color: var(--text-secondary);">No data available</td>';
        tbody.appendChild(row);
        return;
    }
    
    const formatCurrency = (amount) => new Intl.NumberFormat('en-US', {
        style: 'currency',
        currency: 'USD',
        minimumFractionDigits: 0,
        maximumFractionDigits: 0
    }).format(amount);
    
    airports.forEach((airport, index) => {
        const row = document.createElement("tr");
        row.innerHTML = `
            <td style="text-align: center; color: var(--text-secondary);">${index + 1}</td>
            <td><strong>${airport.airportCode}</strong> - ${airport.airportName}</td>
            <td style="text-align: center;">${airport.flightCount}</td>
            <td style="text-align: center;">${airport.passengerCount.toLocaleString()}</td>
            <td style="text-align: right;"><strong style="color: var(--secondary-color);">${formatCurrency(airport.revenue)}</strong></td>
        `;
        tbody.appendChild(row);
    });
}

// Initialize Reports section
function initializeReports() {
    // Set default date range (last 12 months)
    const today = new Date();
    const oneYearAgo = new Date();
    oneYearAgo.setFullYear(today.getFullYear() - 1);
    
    const dateFromInput = document.getElementById("reportsDateFrom");
    const dateToInput = document.getElementById("reportsDateTo");
    
    if (dateFromInput) {
        dateFromInput.value = oneYearAgo.toISOString().split('T')[0];
        // Auto-refresh on date change
        dateFromInput.addEventListener("change", loadReports);
    }
    if (dateToInput) {
        dateToInput.value = today.toISOString().split('T')[0];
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
            alert(errorMessage);
            return;
        }

        settingsData = await response.json();
        populateSettingsForms(settingsData);
        
    } catch (error) {
        console.error("Failed to load settings:", error);
        const errorMessage = window.translations?.settings_error || "Error loading settings.";
        alert(errorMessage);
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

    // Set Save Profile button to disabled initially
    toggleProfileSaveButton();

    // System Settings
    document.getElementById("system-language").value = data.system.defaultLanguage || "en";
    document.getElementById("system-currency").value = data.system.defaultCurrency || "USD";
    document.getElementById("system-timezone").value = data.system.defaultTimezone || "UTC";

    // Reservation Rules
    document.getElementById("refund-over7d").value = data.reservationRules.refundOver7Days || 100;
    document.getElementById("refund-24h7d").value = data.reservationRules.refund24hTo7d || 80;
    document.getElementById("refund-3h24h").value = data.reservationRules.refund3hTo24h || 50;
    document.getElementById("allow-cancel-under3h").checked = data.reservationRules.allowCancellationUnder3h || false;
    document.getElementById("allow-cancel-checkin").checked = data.reservationRules.allowCancellationAfterCheckin || false;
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
    saveButton.disabled = !hasChanges;
}

// Profile Form Submit
async function updateProfile(event) {
    event.preventDefault();

    const formData = {
        firstName: document.getElementById("profile-firstname").value.trim(),
        lastName: document.getElementById("profile-lastname").value.trim(),
        email: document.getElementById("profile-email").value.trim(),
        phone: document.getElementById("profile-phone").value.trim()
    };

    try {
        const response = await apiFetch("/admin/settings/profile", {
            method: "PUT",
            body: JSON.stringify(formData)
        });

        if (!response || !response.ok) {
            const errorData = await response?.json().catch(() => ({ message: "Unknown error" }));
            const errorMessage = errorData.message || window.translations?.settings_update_error || "Error updating settings.";
            alert(errorMessage);
            return;
        }

        // Success
        const successMessage = window.translations?.settings_profile_updated || "Profile updated successfully.";
        alert(successMessage);

        // Update settingsData cache
        if (settingsData) {
            settingsData.profile = formData;
        }

        // Update original profile data after successful save
        originalProfileData = { ...formData };

        // Update current user info in header
        const currentUser = JSON.parse(localStorage.getItem("current_user") || "{}");
        currentUser.fullName = `${formData.firstName} ${formData.lastName}`;
        localStorage.setItem("current_user", JSON.stringify(currentUser));
        initializeAccountInfo();

        // Disable save button now that changes are saved
        toggleProfileSaveButton();

    } catch (error) {
        console.error("Failed to update profile:", error);
        const errorMessage = window.translations?.settings_update_error || "Error updating settings.";
        alert(errorMessage);
    }
}

// Password Form Submit
async function changePassword(event) {
    event.preventDefault();

    const currentPassword = document.getElementById("password-current").value;
    const newPassword = document.getElementById("password-new").value;
    const confirmPassword = document.getElementById("password-confirm").value;

    // Validate passwords match
    if (newPassword !== confirmPassword) {
        alert(window.translations?.password_mismatch || "New passwords do not match.");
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
            const errorMessage = errorData.message || window.translations?.settings_update_error || "Error updating settings.";
            alert(errorMessage);
            return;
        }

        // Success
        const successMessage = window.translations?.settings_password_changed || "Password changed successfully.";
        alert(successMessage);

        // Clear password fields
        document.getElementById("passwordForm").reset();

    } catch (error) {
        console.error("Failed to change password:", error);
        const errorMessage = window.translations?.settings_update_error || "Error updating settings.";
        alert(errorMessage);
    }
}

// System Settings Form Submit
async function updateSystemSettings(event) {
    event.preventDefault();

    const formData = {
        defaultLanguage: document.getElementById("system-language").value,
        defaultCurrency: document.getElementById("system-currency").value,
        defaultTimezone: document.getElementById("system-timezone").value
    };

    try {
        const response = await apiFetch("/admin/settings/system", {
            method: "PUT",
            body: JSON.stringify(formData)
        });

        if (!response || !response.ok) {
            const errorMessage = window.translations?.settings_update_error || "Error updating settings.";
            alert(errorMessage);
            return;
        }

        // Success
        const successMessage = window.translations?.settings_system_updated || "System settings updated successfully.";
        alert(successMessage);

        // Update settingsData cache
        if (settingsData) {
            settingsData.system = formData;
        }

    } catch (error) {
        console.error("Failed to update system settings:", error);
        const errorMessage = window.translations?.settings_update_error || "Error updating settings.";
        alert(errorMessage);
    }
}

// Reservation Rules Form Submit
async function updateReservationRules(event) {
    event.preventDefault();

    const formData = {
        refundOver7Days: parseInt(document.getElementById("refund-over7d").value, 10),
        refund24hTo7d: parseInt(document.getElementById("refund-24h7d").value, 10),
        refund3hTo24h: parseInt(document.getElementById("refund-3h24h").value, 10),
        allowCancellationUnder3h: document.getElementById("allow-cancel-under3h").checked,
        allowCancellationAfterCheckin: document.getElementById("allow-cancel-checkin").checked
    };

    try {
        const response = await apiFetch("/admin/settings/reservation-rules", {
            method: "PUT",
            body: JSON.stringify(formData)
        });

        if (!response || !response.ok) {
            const errorMessage = window.translations?.settings_update_error || "Error updating settings.";
            alert(errorMessage);
            return;
        }

        // Success
        const successMessage = window.translations?.settings_rules_updated || "Reservation rules updated successfully.";
        alert(successMessage);

        // Update settingsData cache
        if (settingsData) {
            settingsData.reservationRules = formData;
        }

    } catch (error) {
        console.error("Failed to update reservation rules:", error);
        const errorMessage = window.translations?.settings_update_error || "Error updating settings.";
        alert(errorMessage);
    }
}

// Initialize Settings Forms
function initializeSettingsForms() {
    const profileForm = document.getElementById("profileForm");
    const passwordForm = document.getElementById("passwordForm");
    const systemSettingsForm = document.getElementById("systemSettingsForm");
    const reservationRulesForm = document.getElementById("reservationRulesForm");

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
    }

    if (passwordForm) {
        passwordForm.addEventListener("submit", changePassword);
    }
    if (systemSettingsForm) {
        systemSettingsForm.addEventListener("submit", updateSystemSettings);
    }
    if (reservationRulesForm) {
        reservationRulesForm.addEventListener("submit", updateReservationRules);
    }
}

// Initialize settings forms on page load
document.addEventListener("DOMContentLoaded", () => {
    initializeSettingsForms();
});
