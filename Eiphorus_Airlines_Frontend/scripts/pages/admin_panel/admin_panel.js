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
   DASHBOARD STATS
   ═══════════════════════════════════════════════════════════════ */

async function loadDashboardStats() {
    const token = localStorage.getItem("access_token");
    
    if (!token) return;

    try {
        const headers = {
            "Authorization": `Bearer ${token}`,
            "Content-Type": "application/json"
        };

        // Fetch dashboard stats from backend
        const response = await fetch(`${API_BASE}/admin/dashboard/stats`, { headers });
        
        if (!response.ok) {
            console.error("Failed to load dashboard stats:", response.status);
            document.getElementById("totalUsers").textContent = "Error";
            document.getElementById("totalFlights").textContent = "Error";
            document.getElementById("totalBookings").textContent = "Error";
            document.getElementById("totalRevenue").textContent = "Error";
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
        document.getElementById("totalUsers").textContent = "Error";
        document.getElementById("totalFlights").textContent = "Error";
        document.getElementById("totalBookings").textContent = "Error";
        document.getElementById("totalRevenue").textContent = "Error";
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

    const token = localStorage.getItem("access_token");
    if (!token) return;

    // Show loading state
    showBookingsState("loading");

    try {
        const headers = {
            "Authorization": `Bearer ${token}`,
            "Content-Type": "application/json"
        };

        const response = await fetch(`${API_BASE}/admin/bookings`, { headers });
        
        if (!response.ok) {
            console.error("Failed to load bookings:", response.status);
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

    const token = localStorage.getItem("access_token");
    if (!token) return;

    // Show loading state
    showUsersState("loading");

    try {
        const headers = {
            "Authorization": `Bearer ${token}`,
            "Content-Type": "application/json"
        };

        const response = await fetch(`${API_BASE}/admin/users`, { headers });
        
        if (!response.ok) {
            console.error("Failed to load users:", response.status);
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

    // Update placeholder on language change
    document.addEventListener("languageChanged", () => {
        const placeholder = window.translations?.users_search_placeholder || 
                          "Search by name, code, email or phone...";
        searchInput.placeholder = placeholder;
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

    const token = localStorage.getItem("access_token");
    if (!token) return;

    try {
        const headers = {
            "Authorization": `Bearer ${token}`,
            "Content-Type": "application/json"
        };

        // Use the admin-specific delete endpoint
        const response = await fetch(`${API_BASE}/admin/users/${userId}`, {
            method: "DELETE",
            headers: headers
        });

        if (!response.ok) {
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

    const token = localStorage.getItem("access_token");
    if (!token) return;

    // Show loading state
    showFlightsState("loading");

    try {
        const headers = {
            "Authorization": `Bearer ${token}`,
            "Content-Type": "application/json"
        };

        const response = await fetch(`${API_BASE}/admin/flights`, { headers });
        
        if (!response.ok) {
            console.error("Failed to load flights:", response.status);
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

    // Update placeholder on language change
    document.addEventListener("languageChanged", () => {
        const placeholder = window.translations?.flights_search_placeholder || 
                          "Search by flight, route or aircraft...";
        searchInput.placeholder = placeholder;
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
