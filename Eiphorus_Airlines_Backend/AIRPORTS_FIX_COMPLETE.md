# Airports Flight Counts - FINAL FIX COMPLETE

## Root Cause Found
The Airports page calls `AdminService.GetAllAirportsAsync()`, NOT `AirportService.GetAllAirportsAsync()`.

The AdminService method was using the OLD logic that didn't:
1. Update flight statuses before counting
2. Calculate `plannedFlightCount` or `inProgressFlightCount`
3. Return these properties in the response

## Changes Made

### 1. AdminAirportListItemResponse.cs ✓
Added two properties:
```csharp
public int PlannedFlightCount { get; set; }
public int InProgressFlightCount { get; set; }
```

Updated `IsActive` logic comment to reflect new behavior:
```csharp
/// <summary>Airport active status (true if has planned or in-progress flights)</summary>
public bool IsActive { get; set; }
```

### 2. AdminService.cs - GetAllAirportsAsync() ✓
Complete rewrite with proper status handling:

**Old logic:**
```csharp
var allFlights = await _flightRepository.GetAllAsync(cancellationToken);
int flightCount = allFlights.Count(f => 
    f.DepartureAirportId == airport.Id || 
    f.ArrivalAirportId == airport.Id);
bool isActive = flightCount > 0;
```

**New logic:**
```csharp
// Get flights with navigation properties
var allFlights = (await _flightRepository.GetAllAsync(cancellationToken)).ToList();

// Update statuses FIRST using proper timezone conversion
await UpdateFlightStatusesAsync(allFlights, cancellationToken);

// Find associated flights (handles round-trip properly)
var associatedFlights = allFlights
    .Where(f => 
        f.DepartureAirportId == airport.Id ||
        f.ArrivalAirportId == airport.Id ||
        f.ReturnDepartureAirportId == airport.Id ||
        f.ReturnArrivalAirportId == airport.Id)
    .Distinct()
    .ToList();

// Count by status
int flightCount = associatedFlights.Count(f => f.Status != FlightStatus.Cancelled);
int plannedFlightCount = associatedFlights.Count(f => f.Status == FlightStatus.Scheduled);
int inProgressFlightCount = associatedFlights.Count(f => f.Status == FlightStatus.Departed);
bool isActive = plannedFlightCount > 0 || inProgressFlightCount > 0;
```

### 3. AdminService.cs - UpdateFlightStatusesAsync() ✓
Added private method with identical logic to FlightService:
- Proper timezone conversion using `TimeZoneInfo.ConvertTimeToUtc()`
- Midnight-crossing detection for one-way flights
- Round-trip handling
- Saves status changes to database

### 4. Edit/Delete Restrictions ✓
Already implemented in previous changes:
- AdminService.UpdateAirportAsync checks both counts
- AdminService.DeleteAirportAsync checks both counts
- Frontend shows combined error message
- Returns HTTP 409 when blocked

## FlightStatus Enum Values
```csharp
Scheduled = 0  // "Planned" in UI
Boarding = 1
Departed = 2   // "In-progress" in UI
Completed = 3
Cancelled = 4
Delayed = 5
```

## Expected API Response

When calling `GET /admin/airports?language=az`:

### GNU Airport
```json
{
  "id": 6,
  "code": "GNU",
  "name": "Nukus Havalimanı",
  "city": "Nukus",
  "country": "Özbəkistan",
  "timeZoneId": "Asia/Samarkand",
  "flightCount": 2,
  "plannedFlightCount": 1,
  "inProgressFlightCount": 0,
  "isActive": true
}
```

### IST Airport
```json
{
  "id": 2,
  "code": "IST",
  "name": "İstanbul Hava Limanı",
  "city": "İstanbul",
  "country": "Türkiyə",
  "timeZoneId": "Europe/Istanbul",
  "flightCount": 2,
  "plannedFlightCount": 1,
  "inProgressFlightCount": 0,
  "isActive": true
}
```

## Frontend Already Configured
The frontend was already updated to:
1. Display "İcrada olan Uçuşlar" column
2. Read `plannedFlightCount` and `inProgressFlightCount` from API
3. Block Edit when `plannedFlightCount > 0 OR inProgressFlightCount > 0`
4. Block Delete when `plannedFlightCount > 0 OR inProgressFlightCount > 0`
5. Show localized error messages

## How to Verify

### 1. Restart Backend
```powershell
cd Eiphorus_Airlines_Backend
dotnet run
```

### 2. Check Browser Dev Tools
- Open Admin Panel → Airports
- F12 → Network tab
- Find the `/admin/airports` request
- Check Response JSON for:
  - `plannedFlightCount: 1` for both GNU and IST
  - `inProgressFlightCount: 0` for both

### 3. Verify Frontend Display
Airports table should show:
```
GNU: Total Flights = 2 | Planlaşdırılmış Uçuşlar = 1 | İcrada olan Uçuşlar = 0 | Aktiv
IST: Total Flights = 2 | Planlaşdırılmış Uçuşlar = 1 | İcrada olan Uçuşlar = 0 | Aktiv
```

### 4. Test Edit/Delete Restrictions
- Click Edit on GNU → Toast: "Planlaşdırılmış və ya icrada olan uçuşu olan hava limanını redaktə və ya silmək mümkün deyil."
- Click Delete on GNU → Toast: "Planlaşdırılmış və ya icrada olan uçuşu olan hava limanını silmək mümkün deyil."
- Modal should NOT open

### 5. Test Status Transition
When EA105 departs (after 2026-08-14 18:00 UTC), refresh page:
```
GNU: Total = 2 | Planned = 0 | In-progress = 1 | Aktiv
IST: Total = 2 | Planned = 0 | In-progress = 1 | Aktiv
```

When EA105 completes (after 2026-08-14 21:00 UTC), refresh page:
```
GNU: Total = 2 | Planned = 0 | In-progress = 0 | Qeyri-aktiv
IST: Total = 2 | Planned = 0 | In-progress = 0 | Qeyri-aktiv
```

## What Was NOT Changed
- Flight generation logic
- Flight scheduling
- Flight creation/edit
- Flight status rules (reused exactly)
- Database schema
- FlightStatus enum values
- Other admin functionality

## Summary
The fix ensures that:
1. Flight statuses are updated BEFORE counting (using proper timezone conversion)
2. EA105 status is correctly calculated as Scheduled (not stale DB value)
3. Both GNU and IST count EA105 once in their planned flights
4. The correct counts are returned in the API response
5. Frontend displays the correct values from the API
6. Edit/Delete restrictions work based on real counts
