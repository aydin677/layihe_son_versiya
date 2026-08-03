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
    loadDashboardStats();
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
   LANGUAGE DROPDOWN
   ═══════════════════════════════════════════════════════════════ */

function initializeLanguageDropdown() {
    const langToggle = document.getElementById("langToggle");
    const languageMenu = document.getElementById("languageMenu");
    const currentLanguage = document.getElementById("currentLanguage");

    if (!langToggle || !languageMenu) return;

    // Update current language display
    const savedLang = localStorage.getItem("selectedLanguage") || "en";
    if (currentLanguage) {
        currentLanguage.textContent = savedLang.toUpperCase();
    }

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

    // Language selection buttons
    const langButtons = languageMenu.querySelectorAll("[data-lang-btn]");
    langButtons.forEach(btn => {
        btn.addEventListener("click", (e) => {
            e.stopPropagation();
            const lang = btn.getAttribute("data-lang-btn");
            
            // Save language and reload
            localStorage.setItem("selectedLanguage", lang);
            window.location.reload();
        });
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

            // Update URL hash without scrolling
            history.pushState(null, null, `#${targetSection}`);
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
