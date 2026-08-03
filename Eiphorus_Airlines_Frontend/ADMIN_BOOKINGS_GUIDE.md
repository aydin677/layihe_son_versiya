# Admin Panel Bookings - User Guide

## Accessing the Bookings Page

1. **Login as Admin**
   - Navigate to login page
   - Use admin credentials (EP-11111111)
   - You'll be automatically redirected to Admin Panel

2. **Navigate to Bookings**
   - Click "Bookings" in the sidebar
   - Or access directly: `/pages/admin_panel/admin_panel.html#bookings`

## Table Columns

The bookings table displays 7 columns:

| Column | Description | Example |
|--------|-------------|---------|
| **#** | Sequential row number | 1, 2, 3... |
| **Booking** | Booking reference | BK-202623840 |
| **Owner** | Owner full name | John Doe |
| **Passengers** | Total passenger count | 2 |
| **Flight** | Flight number | EA101 |
| **Status** | Booking status badge | Confirmed |
| **Details** | Action button | Details |

## Status Badges

Bookings display color-coded status badges:

### 🟠 Pending
- Color: Orange
- Meaning: Booking created but payment not confirmed

### 🟢 Confirmed
- Color: Green
- Meaning: Payment confirmed, booking active

### 🔵 Checked In
- Color: Blue
- Meaning: Passenger checked in for flight

### 🔴 Cancelled
- Color: Red
- Meaning: Booking cancelled (by user or admin)

## Responsive Behavior

### Desktop View (> 768px)
- Sidebar always visible on left
- Full table width
- All columns visible
- No hamburger menu

### Tablet/Mobile View (≤ 768px)
- **Hamburger Menu** (☰) appears in top-left
- Sidebar hidden by default
- **To open**: Click hamburger menu
- **To close**: 
  - Click hamburger menu again
  - Click outside sidebar (on overlay)
  - Select a navigation item

### Mobile View (≤ 480px)
- Admin title hidden to save space
- Smaller fonts
- Compact table spacing
- Horizontal scroll for table

## Localization

The bookings page supports 3 languages:

### Azerbaijani (AZ)
- Rezervasiya (Booking)
- Sahib (Owner)
- Sərnişinlər (Passengers)
- Uçuş (Flight)
- Status (Status)
- Ətraflı (Details)

**Status Labels**:
- Gözləyir (Pending)
- Təsdiqlənib (Confirmed)
- Qeydiyyatdan keçib (Checked In)
- Ləğv edilib (Cancelled)

### English (EN)
- Booking
- Owner
- Passengers
- Flight
- Status
- Details

**Status Labels**:
- Pending
- Confirmed
- Checked In
- Cancelled

### Russian (RU)
- Бронирование (Booking)
- Владелец (Owner)
- Пассажиры (Passengers)
- Рейс (Flight)
- Статус (Status)
- Подробнее (Details)

**Status Labels**:
- Ожидание (Pending)
- Подтверждено (Confirmed)
- Регистрация пройдена (Checked In)
- Отменено (Cancelled)

## Data Sorting

Bookings are automatically sorted by:
- **Primary**: Created date (newest first)
- **Row numbers**: Start from 1 and increment sequentially

## Special Cases

### Deleted User Accounts
When a user deletes their account:
- Booking history is preserved
- Owner name shown from booking data
- If no name stored: displays "-"

### Empty State
If no bookings exist:
- Message displayed: "No bookings found."
- Localized in selected language

### Loading State
While fetching data:
- Message displayed: "Loading bookings..."
- Prevents user interaction during load

### Error State
If API request fails:
- Error message displayed
- User can refresh page to retry

## Details Button

The "Details" button in each row is currently a placeholder:
- **Status**: Disabled
- **Purpose**: Reserved for future Booking Details page
- **Appearance**: Blue button with text

## Keyboard Navigation

- **Tab**: Navigate through interactive elements
- **Enter**: Activate selected element
- **Escape**: Close mobile sidebar (when open)

## Browser Compatibility

Tested and working on:
- ✅ Chrome/Edge (latest)
- ✅ Firefox (latest)
- ✅ Safari (latest)
- ✅ Mobile browsers (iOS Safari, Chrome Mobile)

## Performance

- **Data Caching**: Bookings cached after first load
- **Reload Trigger**: Refresh page to fetch latest data
- **Load Time**: < 1 second for typical datasets
- **Large Datasets**: May take longer if 100+ bookings

## Troubleshooting

### Table Not Loading
1. Check internet connection
2. Verify you're logged in as Admin
3. Check browser console for errors
4. Refresh page

### Sidebar Not Opening
1. Check screen width (must be ≤ 768px)
2. Verify hamburger menu is visible
3. Check for JavaScript errors
4. Clear browser cache

### Wrong Language
1. Click language dropdown (globe icon)
2. Select desired language
3. Page will reload with new language

### Status Not Displayed
1. Verify localization files loaded
2. Check browser console for errors
3. Refresh page

## Admin Access

Only users with **Admin role** can access:
- If non-admin tries to access: Redirected to home page
- If not logged in: Redirected to login page
- Admin role assigned to: `EP-11111111`

## Security Notes

- All API calls require valid JWT token
- Token validated on every request
- Admin role checked before data access
- No sensitive data (passwords, cards) displayed
- Owner names from authenticated user records

## Quick Actions

| Action | Steps |
|--------|-------|
| View bookings | Sidebar → Bookings |
| Change language | Globe icon → Select language |
| Open mobile menu | Click ☰ |
| Close mobile menu | Click outside or select item |
| Return to dashboard | Sidebar → Dashboard |
| Logout | Account icon → Logout |

## Upcoming Features

🔜 **Coming Soon**:
- Booking details modal
- Search by booking reference
- Filter by status/date
- Export to CSV/Excel
- Bulk actions
- Pagination for large datasets

---

**For Technical Support**: Contact system administrator
**For Feature Requests**: Submit through admin panel feedback
