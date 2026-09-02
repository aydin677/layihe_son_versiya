# Airports Flight Counts Fix

## Overview
Fixed the Airports page to correctly display flight counts based on the actual backend Flight status.

## Problem
The Airports table was showing incorrect counts:
- GNU: Total Flights 2, Planned Flights 0
- IST: Total Flights 2, Planned Flights 0

But EA105 (GNU → IST) is Planned, so both airports should show Planned Flights = 1.

## Root Cause
Flight status was not being updated before calculating airport statistics. The counts were based on stale database values instead of the dynamically calculated status.

## Solution

### 1. Backend Changes

#### AirportResponse DTO
**File:** `Eiphorus.Application/DTOs/Airports/AirportResponse.cs`

Added new property:
```csharp
public int InProgressFlightCount { get; set; }
```

Updated `IsActive` logic to consider both planned AND in-progress flights:
```csharp
IsActive = plannedFlightCount > 0 || inProgressFlightCount > 0
```

#### AirportService
**File:** `Eiphorus.Application/Services/AirportService.cs`

- Injected `IFlightService` dependency
- Called `GetAllFlightsAsync()` before calculating airport statistics
- This ensures flight statuses are updated using the proper timezone-aware logic

#### MappingProfile
**File:** `Eiphorus.Application/Mapping/MappingProfile.cs`

Added calculation for in-progress flights:
```csharp
int inProgressFlightCount = associatedFlights.Count(f => f.Status == FlightStatus.Departed);
```

Updated `IsActive` calculation:
```csharp
IsActive = plannedFlightCount > 0 || inProgressFlightCount > 0
```

#### AdminService
**File:** `Eiphorus.Application/Services/AdminService.cs`

Added validation in `UpdateAirportAsync` to block editing when airport has in-progress flights:
```csharp
var inProgressFlightCount = allFlights.Count(f => 
    f.Status == FlightStatus.Departed &&
    (f.DepartureAirportId == id || 
     f.ArrivalAirportId == id ||
     f.ReturnDepartureAirportId == id ||
     f.ReturnArrivalAirportId == id));

if (inProgressFlightCount > 0)
{
    throw new InvalidOperationException(...);
}
```

### 2. Frontend Changes

#### HTML
**File:** `pages/admin_panel/admin_panel.html`

Added new column header:
```html
<th data-lang="airports_table_inprogress_flights">In-progress Flights</th>
```

Column order:
`# | Airport | IATA | Country | City | Timezone | Total Flights | Planned Flights | In-progress Flights | Status | Edit | Delete`

#### JavaScript
**File:** `scripts/pages/admin_panel/admin_panel.js`

1. **Added In-progress Flights column**
```javascript
const inProgressFlightsCell = document.createElement("td");
const inProgressFlightsSpan = document.createElement("span");
inProgressFlightsSpan.className = "airport-inprogress-flights-count";
inProgressFlightsSpan.textContent = airport.inProgressFlightCount || 0;
```

2. **Updated Edit button logic**
```javascript
if (airport.plannedFlightCount && airport.plannedFlightCount > 0) {
    showToast(translations.airport_edit_blocked_planned, "error");
} else if (airport.inProgressFlightCount && airport.inProgressFlightCount > 0) {
    showToast(translations.airport_edit_blocked_inprogress, "error");
} else {
    openEditAirportModal(airport);
}
```

### 3. Localization
**Files:** All three `admin_panel.json` files (az/en/ru)

Added keys:
- `airports_table_inprogress_flights`
  - AZ: "İcrada olan Uçuşlar"
  - EN: "In-progress Flights"
  - RU: "Выполняющиеся рейсы"

- `airport_edit_blocked_planned`
  - AZ: "Planlaşdırılmış uçuşu olan hava limanını redaktə etmək mümkün deyil."
  - EN: "This airport cannot be edited because it has a planned flight."
  - RU: "Невозможно редактировать этот аэропорт, поскольку у него есть запланированный рейс."

- `airport_edit_blocked_inprogress`
  - AZ: "İcrada olan uçuşu olan hava limanını redaktə etmək mümkün deyil."
  - EN: "This airport cannot be edited because it has an in-progress flight."
  - RU: "Невозможно редактировать этот аэропорт, поскольку у него есть выполняющийся рейс."

## Expected Results

### Current State (EA105 is Planned)
```
GNU: Total Flights = 2, Planned Flights = 1, In-progress Flights = 0, Status = Active
IST: Total Flights = 2, Planned Flights = 1, In-progress Flights = 0, Status = Active
```

### When EA105 Becomes In-progress
```
GNU: Total Flights = 2, Planned Flights = 0, In-progress Flights = 1, Status = Active
IST: Total Flights = 2, Planned Flights = 0, In-progress Flights = 1, Status = Active
```

### When EA105 Completes
```
GNU: Total Flights = 2, Planned Flights = 0, In-progress Flights = 0, Status = Inactive
IST: Total Flights = 2, Planned Flights = 0, In-progress Flights = 0, Status = Inactive
```

## Edit Restrictions

Airports can only be edited when:
- `plannedFlightCount == 0` AND
- `inProgressFlightCount == 0`

Both frontend and backend enforce this restriction.

## Status Calculation Flow

1. Admin panel loads Airports page
2. Frontend calls `/airports` API
3. AirportService calls `FlightService.GetAllFlightsAsync()`
4. FlightService calls `UpdateFlightStatusesAsync()`
5. Flight statuses updated based on current UTC time and timezone conversion
6. Airport statistics calculated from updated flight statuses
7. Frontend displays correct counts

## Testing

1. Verify EA105 shows as Planned in Flights table
2. Check GNU and IST in Airports table show Planned Flights = 1
3. Try to edit GNU or IST → Toast message appears, modal does NOT open
4. Wait for EA105 to depart (or manually change flight time for testing)
5. Refresh Airports page
6. Check counts moved from Planned to In-progress
7. Try to edit → Different toast message appears
