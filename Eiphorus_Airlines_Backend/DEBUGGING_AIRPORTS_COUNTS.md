# Debugging Airport Flight Counts

## Issue
Airports page shows Planned=0 and In-progress=0 for both GNU and IST, but EA105 is visibly "Planlaşdırılıb" (Scheduled).

## FlightStatus Enum Values
```csharp
Scheduled = 0   // "Planned" in UI
Boarding = 1
Departed = 2    // "In-progress" in UI
Completed = 3
Cancelled = 4
Delayed = 5
```

## Added Debug Logging

The following console output will appear when the `/airports` API is called:

1. **AirportService - Status Update Phase:**
```
[AIRPORT SERVICE] UpdateFlightStatusesForAirportsAsync called with X flights
[AIRPORT SERVICE] Current UTC time: <timestamp>
[AIRPORT SERVICE] Flight EA105 status unchanged: Scheduled
[AIRPORT SERVICE] Flight EA103 status unchanged: Completed
```

2. **MappingProfile - Count Calculation Phase:**
```
[AIRPORT DEBUG] Airport: GNU (ID: X)
[AIRPORT DEBUG] Associated flights count: 2
[AIRPORT DEBUG]   - Flight EA105 (ID: X), Status: Scheduled, Departure: X, Arrival: X
[AIRPORT DEBUG]   - Flight EA103 (ID: X), Status: Completed, Departure: X, Arrival: X
[AIRPORT DEBUG] GNU -> Total: 2, Planned: 1, In-Progress: 0
[AIRPORT DEBUG] GNU -> Status breakdown:
[AIRPORT DEBUG]   EA105: Status=Scheduled (enum value=0)
[AIRPORT DEBUG]   EA103: Status=Completed (enum value=3)
```

## Steps to Debug

### 1. Restart the Backend
```powershell
cd Eiphorus_Airlines_Backend
dotnet run
```

### 2. Call the Airports API
Open browser dev tools (F12) and navigate to Admin Panel → Airports page, or call:
```
GET https://localhost:7259/airports?language=az
```

### 3. Check Console Output
Look at the terminal where `dotnet run` is executing. You should see the debug logs.

### 4. Check API Response
In browser dev tools → Network tab, find the `/airports` request and examine the response JSON:

**Expected for GNU:**
```json
{
  "id": X,
  "code": "GNU",
  "name": "...",
  "flightCount": 2,
  "plannedFlightCount": 1,
  "inProgressFlightCount": 0,
  "isActive": true
}
```

**Expected for IST:**
```json
{
  "id": X,
  "code": "IST",
  "name": "...",
  "flightCount": 2,
  "plannedFlightCount": 1,
  "inProgressFlightCount": 0,
  "isActive": true
}
```

### 5. Check What's Wrong

**If logs show:**
```
[AIRPORT DEBUG] GNU -> Total: 2, Planned: 0, In-Progress: 0
[AIRPORT DEBUG]   EA105: Status=Completed (enum value=3)
```

**Then:** EA105's status in the database is wrong. The status update logic isn't changing it to Scheduled.

**Possible causes:**
- Navigation properties (DepartureAirport, ArrivalAirport) are null
- Timezone conversion is throwing an exception (caught silently)
- The date/time comparison logic is incorrect
- EA105's FlightDate or times are stored incorrectly in the database

**If logs show:**
```
[AIRPORT DEBUG] GNU -> Total: 2, Planned: 1, In-Progress: 0
[AIRPORT DEBUG]   EA105: Status=Scheduled (enum value=0)
```

**But API response has `plannedFlightCount: 0`:**

Then there's a serialization issue or the DTO isn't being populated correctly.

**If no logs appear at all:**

Then the AirportService changes aren't being used, or the server hasn't been restarted.

## Expected Complete Flow

1. Frontend calls `GET /airports?language=az`
2. AdminController calls `AirportService.GetAllAirportsAsync()`
3. AirportService fetches all flights from repository (with navigation properties)
4. AirportService calls `UpdateFlightStatusesForAirportsAsync(flights)`
5. For each flight, calculate status based on UTC time:
   - EA105: departure 18:00 UTC, arrival 21:00 UTC
   - Current time < 18:00 UTC → Status = Scheduled
   - Save to database if changed
6. MappingProfile.ToResponse() counts flights:
   - associatedFlights = flights where airport.Id matches
   - plannedFlightCount = count where Status == Scheduled
   - EA105 has Status = Scheduled → count = 1
7. Return AirportResponse with plannedFlightCount = 1
8. Frontend displays "Planlaşdırılmış Uçuşlar: 1"

## Quick SQL Check

To verify EA105's current status in the database:

```sql
SELECT FlightNumber, FlightDate, DepartureTime, ArrivalTime, Status, DepartureAirportId, ArrivalAirportId
FROM Flights
WHERE FlightNumber = 'EA105';
```

Status values:
- 0 = Scheduled (expected)
- 1 = Boarding
- 2 = Departed  
- 3 = Completed
- 4 = Cancelled
- 5 = Delayed

If Status = 3 (Completed), then the status update logic isn't working.

## Fix Actions Based on Findings

1. **If Status=Completed in DB and not changing:**
   - Check UpdateFlightStatusesForAirportsAsync logic
   - Verify timezone conversion isn't throwing
   - Verify navigation properties are loaded

2. **If Status=Scheduled in logs but count=0:**
   - Check MappingProfile counting logic
   - Verify enum comparison

3. **If API returns correct counts but frontend shows 0:**
   - Check frontend property names (camelCase vs PascalCase)
   - Check if frontend is using cached data
