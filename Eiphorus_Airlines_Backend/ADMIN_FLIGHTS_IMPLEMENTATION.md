# Admin Panel - Flights Page Implementation

## Overview
Complete implementation of the Admin Panel → Flights page with real backend data, full AZ/EN/RU localization, search functionality, and details modal showing capacity and booking statistics.

## Backend Implementation

### 1. DTO Created
**File**: `Eiphorus.Application/DTOs/Admin/AdminFlightListItemResponse.cs`
- Contains all flight data for table display and modal
- Table fields: Id, FlightNumber, RouteFrom, RouteTo, TripType, AircraftModel
- Time fields: DepartureDate, DepartureTime, DepartureCity, DepartureUtcOffset
- Arrival fields: ArrivalDate, ArrivalTime, ArrivalCity, ArrivalUtcOffset
- Status: Status
- Modal fields: DurationMinutes, capacity stats, booking stats

### 2. Service Interface Updated
**File**: `Eiphorus.Application/Interfaces/IAdminService.cs`
- Added `GetAllFlightsAsync()` - retrieves all flights with complete details

### 3. Service Implementation
**File**: `Eiphorus.Application/Services/AdminService.cs`
- Added `IRepository<SeatReservation>` dependency for checked-in passenger count
- `GetAllFlightsAsync()`:
  - Fetches all flights with related entities (Aircraft, Airports)
  - Calculates reserved seats (TotalSeats - AvailableSeats)
  - Retrieves booking statistics per flight
  - Counts checked-in passengers from SeatReservations
  - Handles cross-day arrivals (calculates arrival date from departure + duration)
  - Formats dates as "yyyy-MM-dd" and times as "HH:mm"
  - Returns complete flight list with all statistics

### 4. Controller Endpoints
**File**: `Controllers/AdminController.cs`
- `GET /api/admin/flights` - returns all flights with complete details
- Requires `[Authorize(Roles = "Admin")]`
- Proper error handling (500)

### 5. Dependency Injection
- AdminService already registered in `ApplicationServiceRegistration.cs`
- New `IRepository<SeatReservation>` dependency automatically resolved

## Frontend Implementation

### 1. Localization Files
Added keys to all three languages (az/en/ru):

**Table Headers**:
- flights_table_number, flights_table_flight, flights_table_route
- flights_table_type, flights_table_aircraft
- flights_table_departure_date, flights_table_departure_time
- flights_table_arrival_date, flights_table_arrival_time
- flights_table_status, flights_table_details

**Search**:
- flights_search_placeholder

**States**:
- flights_loading, flights_error, flights_no_data, flights_no_results

**Trip Types**:
- flights_type_oneway (Tək istiqamət / One Way / В одну сторону)
- flights_type_roundtrip (Gediş-dönüş / Round Trip / Туда и обратно)

**Status Labels**:
- flights_status_scheduled, flights_status_boarding, flights_status_departed
- flights_status_completed, flights_status_cancelled, flights_status_delayed

**Modal Labels**:
- flights_modal_title, flights_modal_duration, flights_modal_capacity
- flights_modal_total_seats, flights_modal_available_seats
- flights_modal_reserved_seats, flights_modal_checkedin_passengers
- flights_modal_booking_stats
- flights_modal_total_bookings, flights_modal_confirmed_bookings
- flights_modal_checkedin_bookings, flights_modal_cancelled_bookings
- flights_modal_close, flights_modal_minutes

### 2. HTML Structure
**File**: `pages/admin_panel/admin_panel.html`

Replaced flights section with:
- Search box (top-right, live filtering)
- Loading/error/no-data/no-results states
- Flights table (11 columns: #, Flight, Route, Type, Aircraft, Departure Date, Departure Time, Arrival Date, Arrival Time, Status, Details)
- Flight details modal (centered, read-only with 3 sections)

Modal sections:
1. **Flight Duration**: Shows duration in hours and minutes
2. **Capacity**: Total/Available/Reserved seats, Checked-in passengers
3. **Booking Statistics**: Total/Confirmed/Checked-In/Cancelled bookings

### 3. CSS Styling
**File**: `styles/pages/admin_panel/admin_panel.css`

Added styles for:
- **Search box**: full-width input with focus states
- **Flight code**: primary color, bold
- **Flight route**: medium weight
- **Trip type badge**: gray background
- **Aircraft**: standard text
- **Time info**: primary text with smaller secondary details (UTC offset + city)
- **Status badges**: 6 colors for different statuses:
  - Scheduled (blue)
  - Boarding (orange)
  - Departed (purple)
  - Completed (green)
  - Cancelled (red)
  - Delayed (yellow)
- **Details button**: blue with hover effect
- **Modal sections**: sectioned layout with h4 headers and dividers
- **Responsive**: mobile breakpoints at 768px and 480px

### 4. JavaScript Logic
**File**: `scripts/pages/admin_panel/admin_panel.js`

Added functions:

**Data Loading**:
- `loadFlightsData()` - fetches from /api/admin/flights
- `showFlightsState(state)` - manages loading/error/table visibility
- `renderFlightsTable(flights)` - populates table with flight rows
  - Formats route as "GYD → IST"
  - Displays time with UTC offset and city: "09:00 (UTC+4 • Bakı)"
  - Localizes trip type and status

**Search**:
- `initializeFlightsSearch()` - sets up search input listener
- `filterFlights(searchTerm)` - filters by flight number, route, aircraft

**Modal**:
- `showFlightDetailsModal(flight)` - displays flight details
  - Formats duration as "1h 30minutes" or "45 minutes"
  - Shows capacity and booking statistics
- `closeFlightDetailsModal()` - hides modal
- Modal close handlers (X button, footer button, overlay click)

**Localization Updates**:
- `updateFlightTypeTranslations()` - updates type badges on language change
- `updateFlightStatusTranslations()` - updates status badges on language change

**Helper Functions**:
- `formatDisplayDate(dateString)` - converts "yyyy-MM-dd" to "DD/MM/YYYY"

### 5. Navigation Integration
- Flights section loads data when navigated to
- Search box initializes after data load
- Modal closes on mobile menu navigation
- Language changes update all dynamic content (type and status labels)

## Features

### ✅ Flights Table
- 11 columns in exact order as specified
- Sequential numbering starting from 1
- Flight code displayed prominently
- Route formatted as "FROM → TO"
- Trip type localized (One Way / Round Trip)
- Aircraft model from database
- Separate columns for departure/arrival date and time
- Time shown with UTC offset and city: "09:00 (UTC+4 • Bakı)"
- Status color-coded with 6 different states
- Details button opens modal
- Responsive design with horizontal scroll on mobile

### ✅ Global Search
- Top-right position above table
- Live search (while typing)
- Searches: Flight Number, Route (both cities), Aircraft Model
- Shows "No results found" when no matches
- Localized placeholder text

### ✅ Details Modal
- Centered, read-only modal
- Does NOT repeat table information
- Shows ONLY:
  - **Flight Duration**: formatted with hours and minutes
  - **Capacity**: Total/Available/Reserved seats + Checked-in passengers
  - **Booking Statistics**: Total/Confirmed/Checked-In/Cancelled bookings
- Organized in 3 clear sections with headers
- Localized labels
- Close via X button, footer button, or overlay click

### ✅ Localization
- Full support for AZ/EN/RU
- All visible text uses translation keys
- Dynamic content updates on language change:
  - Trip type badges (One Way vs Round Trip)
  - Status badges (Scheduled, Boarding, etc.)
  - Modal duration label ("minutes")
  - Search placeholder
- No hardcoded text

### ✅ Responsive
- Follows same responsive behavior as rest of admin panel
- Hamburger menu on mobile (< 768px)
- Search box full-width on mobile
- Table scrolls horizontally on small screens
- Modal adjusts to mobile viewport
- Reduced button and badge sizes on mobile
- Smaller font for time details on mobile

## Data Flow
1. User navigates to Flights section
2. Frontend fetches from /api/admin/flights with JWT
3. Backend:
   - Queries all flights with related entities
   - Calculates booking statistics per flight
   - Counts checked-in passengers from reservations
   - Handles cross-day arrival calculations
4. Frontend renders table with localized content
5. Search filters local data (no API call)
6. Details button opens modal with capacity and booking stats

## Technical Details

### Time Zone Handling
- Departure and arrival times displayed with UTC offset
- City name shown alongside time
- Example: "09:00 (UTC+4 • Bakı)"
- UTC offset retrieved from Airport entity

### Cross-Day Flight Handling
- Arrival date calculated from departure date + duration
- Handles flights that arrive the next day
- Example: Departure 23:30, Duration 120 min → Arrival next day 01:30

### Booking Statistics
- Counts bookings per flight using `GetByFlightIdAsync()`
- Filters by BookingStatus enum:
  - Confirmed
  - CheckedIn
  - Cancelled
- Total bookings includes all statuses

### Capacity Tracking
- Total seats from Flight.TotalSeats
- Available seats from Flight.AvailableSeats (real-time)
- Reserved seats calculated: TotalSeats - AvailableSeats
- Checked-in passengers counted from SeatReservation.IsCheckedIn

## Files Modified

### Backend
1. `Eiphorus.Application/DTOs/Admin/AdminFlightListItemResponse.cs` (created)
2. `Eiphorus.Application/Interfaces/IAdminService.cs` (added method)
3. `Eiphorus.Application/Services/AdminService.cs` (implemented method + added dependency)
4. `Controllers/AdminController.cs` (added endpoint)

### Frontend
5. `data/languages/az/admin_panel/admin_panel.json` (added 35+ keys)
6. `data/languages/en/admin_panel/admin_panel.json` (added 35+ keys)
7. `data/languages/ru/admin_panel/admin_panel.json` (added 35+ keys)
8. `pages/admin_panel/admin_panel.html` (replaced flights section + added modal)
9. `styles/pages/admin_panel/admin_panel.css` (added ~200 lines)
10. `scripts/pages/admin_panel/admin_panel.js` (added ~300 lines)

## Notes
- Flight data includes both one-way and round-trip flights
- Return leg data stored in same Flight entity but not displayed in admin table
- Status is real FlightStatus enum (Scheduled/Boarding/Departed/Completed/Cancelled/Delayed)
- Aircraft model comes from Aircraft entity via foreign key
- Airport cities and UTC offsets from Airport entity
- Search is client-side for performance (no server round-trip)
- Date formats: YYYY-MM-DD in API, DD/MM/YYYY in display
- Duration displayed in hours + minutes when >= 1 hour, otherwise just minutes

## Future Enhancements (Not Implemented)
- Filter by flight status
- Filter by date range
- Export flights list to CSV/Excel
- Inline editing of flight status
- Flight schedule management (separate page)
- Seat map visualization in modal
