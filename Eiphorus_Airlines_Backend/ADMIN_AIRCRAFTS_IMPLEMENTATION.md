# Admin Panel - Aircrafts Page Implementation

## Overview
Complete implementation of the Admin Panel → Aircrafts page using ONLY real backend data from the existing Aircraft entity. Full AZ/EN/RU localization support with responsive design.

## Backend Analysis

### Existing Aircraft Entity
**File**: `Eiphorus.Domain/Entities/Aircraft.cs`

**Available Fields**:
- `Id` (int)
- `Model` (string) - e.g., "Airbus A320", "Boeing 737-800"
- `Cabins` (ICollection<AircraftCabin>) - cabin configurations
- `Flights` (ICollection<Flight>) - flights using this aircraft

### Existing AircraftCabin Entity
**File**: `Eiphorus.Domain/Entities/AircraftCabin.cs`

**Available Fields**:
- `CabinClass` (CabinClass enum) - Economy, Business, PremiumEconomy, First
- `Layout` (string) - e.g., "3-3", "2-2"
- `Rows` (int) - number of seat rows
- `SeatLettersJson` (string) - JSON array of seat letters

**What Does NOT Exist** (and was not added):
- ❌ Registration / Tail Number
- ❌ Current Airport / Location
- ❌ Maintenance Status
- ❌ Maintenance Dates
- ❌ Flight Hours
- ❌ CreatedAt / UpdatedAt timestamps

## Backend Implementation

### 1. DTO Created
**File**: `Eiphorus.Application/DTOs/Admin/AdminAircraftListItemResponse.cs`

Contains:
- Basic info: Id, Model, Manufacturer (extracted from Model), TotalCapacity, TotalFlights
- Cabin breakdown: EconomySeats, BusinessSeats, PremiumEconomySeats, FirstClassSeats
- Cabin details: List<CabinInfo> with CabinClass, Layout, Rows, SeatCount

### 2. Service Interface Updated
**File**: `Eiphorus.Application/Interfaces/IAdminService.cs`

Added:
```csharp
Task<List<AdminAircraftListItemResponse>> GetAllAircraftsAsync(CancellationToken cancellationToken = default);
```

### 3. Service Implementation
**File**: `Eiphorus.Application/Services/AdminService.cs`

Added dependencies:
- `IRepository<Aircraft>` - to fetch all aircrafts
- `IRepository<AircraftCabin>` - to fetch cabin configurations

Implemented `GetAllAircraftsAsync()`:
1. Fetches all aircrafts, cabins, and flights
2. For each aircraft:
   - Calculates total capacity from all cabins
   - Parses `SeatLettersJson` to count seats per cabin
   - Sums seats by cabin class (Economy/Business/etc.)
   - Counts flights using this aircraft
   - Extracts manufacturer from model name
3. Returns complete list with all statistics

Added helper method `ExtractManufacturer()`:
- Detects "Airbus", "Boeing", "Embraer", "Bombardier" from model name
- Fallback: returns first word of model

### 4. Controller Endpoint
**File**: `Controllers/AdminController.cs`

Added:
```csharp
[HttpGet("aircrafts")]
public async Task<IActionResult> GetAllAircrafts(CancellationToken cancellationToken)
```

- Requires `[Authorize(Roles = "Admin")]`
- Returns `List<AdminAircraftListItemResponse>`
- Proper error handling (500)

## Frontend Implementation

### 1. Localization
Added 27 keys to each language file (az/en/ru):

**Table Headers**:
- aircrafts_table_number, aircrafts_table_aircraft, aircrafts_table_manufacturer
- aircrafts_table_capacity, aircrafts_table_flights, aircrafts_table_details

**Search**:
- aircrafts_search_placeholder

**States**:
- aircrafts_loading, aircrafts_error, aircrafts_no_data, aircrafts_no_results

**Modal Labels**:
- aircrafts_modal_title, aircrafts_modal_model, aircrafts_modal_manufacturer
- aircrafts_modal_capacity, aircrafts_modal_total_seats
- aircrafts_modal_cabin_breakdown, aircrafts_modal_economy_seats
- aircrafts_modal_business_seats, aircrafts_modal_premium_economy_seats
- aircrafts_modal_first_class_seats
- aircrafts_modal_cabin_config, aircrafts_modal_cabin_class
- aircrafts_modal_cabin_layout, aircrafts_modal_cabin_rows
- aircrafts_modal_cabin_seats, aircrafts_modal_total_flights
- aircrafts_modal_close

### 2. HTML Structure
**File**: `pages/admin_panel/admin_panel.html`

Replaced aircrafts section with:
- Search box (top-right, real-time filtering)
- Loading/error/no-data/no-results states
- Aircrafts table (6 columns: #, Aircraft, Manufacturer, Capacity, Flights, Details)
- Aircraft details modal with 4 sections

**Modal Sections**:
1. **Basic Info**: Model, Manufacturer, Total Flights
2. **Capacity**: Total Seats
3. **Cabin Breakdown**: Economy/Business/Premium/First seat counts
4. **Cabin Configuration**: Table with Class/Layout/Rows/Seats for each cabin

### 3. CSS Styling
**File**: `styles/pages/admin_panel/admin_panel.css`

Added styles for:
- **Search box**: full-width input with focus states
- **Aircraft model**: primary color, bold
- **Manufacturer**: secondary text color
- **Capacity/Flights**: standard styling
- **Details button**: blue with hover effect
- **Modal cabin breakdown**: list layout with label/value pairs
- **Cabin configuration table**: striped table with headers
- **Responsive**: mobile breakpoints at 768px and 480px

### 4. JavaScript Logic
**File**: `scripts/pages/admin_panel/admin_panel.js`

Added functions:

**Data Loading**:
- `loadAircraftsData()` - fetches from /api/admin/aircrafts
- `showAircraftsState(state)` - manages loading/error/table visibility
- `renderAircraftsTable(aircrafts)` - populates table with aircraft rows

**Search**:
- `initializeAircraftsSearch()` - sets up search input listener
- `filterAircrafts(searchTerm)` - filters by model or manufacturer

**Modal**:
- `showAircraftDetailsModal(aircraft)` - displays aircraft details
  - Shows basic info (model, manufacturer, total flights)
  - Displays cabin breakdown (seat counts by class)
  - Renders cabin configuration table
- `closeAircraftDetailsModal()` - hides modal
- Modal close handlers (X button, footer button, overlay click)

### 5. Navigation Integration
- Aircrafts section loads data when navigated to
- Search box initializes after data load
- Modal closes on mobile menu navigation
- Language changes update all dynamic content

## Features

### ✅ Aircrafts Table
- 6 columns: #, Aircraft, Manufacturer, Capacity, Flights, Details
- Sequential numbering starting from 1
- Aircraft model displayed prominently
- Manufacturer extracted from model name
- Total capacity calculated from all cabins
- Flight count from database
- Details button opens modal
- Responsive design with horizontal scroll on mobile

### ✅ Global Search
- Top-right position above table
- Real-time search (while typing)
- Searches: Aircraft Model, Manufacturer
- Shows "No results found" when no matches
- Localized placeholder text

### ✅ Details Modal
- Centered, read-only modal
- **Does NOT repeat table information** (Aircraft and Manufacturer shown for reference only)
- Shows:
  - Model (reference)
  - Manufacturer (reference)
  - Total Flights
  - Total Seats
  - Cabin Breakdown (Economy/Business/Premium/First seat counts)
  - Cabin Configuration table (Class, Layout, Rows, Seats per cabin)
- Organized in clear sections with headers
- Localized labels
- Close via X button, footer button, or overlay click

### ✅ Localization
- Full support for AZ/EN/RU
- All visible text uses translation keys
- Dynamic content updates on language change
- Search placeholder localized
- Modal labels localized
- No hardcoded text

### ✅ Responsive
- Follows same responsive behavior as rest of admin panel
- Hamburger menu on mobile (< 768px)
- Search box full-width on mobile
- Table scrolls horizontally on small screens
- Modal adjusts to mobile viewport
- Reduced button sizes on mobile
- Cabin configuration table scrolls on small screens

## Data Calculations

### Total Capacity
Calculated from all cabins:
```
For each cabin:
  seatLetters = Parse(cabin.SeatLettersJson)
  seatCount = cabin.Rows × seatLetters.Count
  totalCapacity += seatCount
```

### Cabin Class Breakdown
Seats grouped by CabinClass enum:
- Economy → economySeats
- Business → businessSeats
- PremiumEconomy → premiumEconomySeats
- First → firstClassSeats

### Total Flights
Count of flights where `FlightId == aircraft.Id`

### Manufacturer
Extracted from model string:
- "Airbus A320" → "Airbus"
- "Boeing 737-800" → "Boeing"
- Fallback: first word of model

## No Schema Changes

✅ **No database migrations created**
✅ **No new entity properties added**
✅ **Uses ONLY existing Aircraft and AircraftCabin fields**
✅ **Does not break existing Flight/Booking/Payment logic**

## Files Modified

### Backend (4 files)
1. `Eiphorus.Application/DTOs/Admin/AdminAircraftListItemResponse.cs` (created)
2. `Eiphorus.Application/Interfaces/IAdminService.cs` (added method)
3. `Eiphorus.Application/Services/AdminService.cs` (implemented method + helper)
4. `Controllers/AdminController.cs` (added endpoint)

### Frontend (6 files)
5. `data/languages/az/admin_panel/admin_panel.json` (added 27 keys)
6. `data/languages/en/admin_panel/admin_panel.json` (added 27 keys)
7. `data/languages/ru/admin_panel/admin_panel.json` (added 27 keys)
8. `pages/admin_panel/admin_panel.html` (replaced section + added modal)
9. `styles/pages/admin_panel/admin_panel.css` (added ~150 lines)
10. `scripts/pages/admin_panel/admin_panel.js` (added ~250 lines)

## Testing Checklist

✅ **Backend Compiles**
- No errors related to Aircraft/AircraftCabin entities
- All dependencies resolved correctly

✅ **GET /api/admin/aircrafts Endpoint**
- Returns list of aircrafts
- All fields populated correctly
- Manufacturer extracted from model
- Capacity calculated correctly
- Flight counts accurate

✅ **Frontend Displays Data**
- Table populates with aircrafts
- Search filters correctly
- Modal shows complete details
- Cabin breakdown displays all classes
- Cabin configuration table renders

✅ **Localization Works**
- All three languages (AZ/EN/RU) supported
- Language switching updates content instantly
- No hardcoded text visible

✅ **Responsive Behavior**
- Hamburger menu on mobile
- Table scrolls horizontally
- Search box adapts to screen size
- Modal displays correctly on all devices

## Notes

1. **Real Data Only**: All information comes from existing backend entities. No fake data or mock values.

2. **No Schema Changes**: Implementation uses ONLY existing Aircraft and AircraftCabin properties.

3. **Manufacturer Detection**: Automatically extracted from model name using pattern matching.

4. **Capacity Calculation**: Dynamically calculated from cabin configurations, not stored.

5. **Flight Count**: Real count of flights using this aircraft from the database.

6. **Cabin Details**: Shows seat layout information from AircraftCabin entity.

7. **No Timestamps**: Aircraft entity doesn't have CreatedAt/UpdatedAt, so they're not displayed.

8. **No Maintenance Info**: Maintenance tracking doesn't exist in the current schema.

## Future Enhancements (Not Implemented)

If needed later, these could be added (with migrations):
- Aircraft registration/tail number
- Current airport location
- Maintenance status and dates
- Total flight hours
- CreatedAt/UpdatedAt timestamps
- Aircraft image URL

For now, the page displays ONLY what exists in the database.
