# Airports Status-Based Flight Counts - Final Fix

## Problem
Airports table was showing:
```
GNU: Total Flights = 2, Planned = 0, In-progress = 0
IST: Total Flights = 2, Planned = 0, In-progress = 0
```

But EA105 (GNU → IST) is Planned, so both should show Planned = 1.

## Root Cause
The AirportService was calling `FlightService.GetAllFlightsAsync()` to trigger status updates, then fetching flights again from the repository. However, there was a timing/caching issue where the updated statuses weren't being reflected in the second query.

## Solution
Refactored `AirportService` to:
1. Fetch flights once with all navigation properties
2. Update statuses in-place
3. Use the same flight list for calculating airport statistics

### Key Changes

#### AirportService.cs - Complete Rewrite
**Before:** 
- Injected `IFlightService` (circular dependency risk)
- Called `GetAllFlightsAsync()` separately
- Fetched flights twice

**After:**
- Injected `IFlightRepository` and `IUnitOfWork` directly
- Implemented own `UpdateFlightStatusesForAirportsAsync()` method (copy of FlightService logic)
- Single fetch → update → calculate flow

```csharp
public async Task<IEnumerable<AirportResponse>> GetAllAirportsAsync(...)
{
    var airports = await _airportRepository.GetAllAsync(cancellationToken);
    
    // Get all flights with navigation properties loaded
    var allFlights = (await _flightRepository.GetAllAsync(cancellationToken)).ToList();
    
    // Update flight statuses based on current time before calculating counts
    await UpdateFlightStatusesForAirportsAsync(allFlights, cancellationToken);
    
    // Now use the SAME updated flight list for calculating counts
    return airports.Select(a => a.ToResponse(language, allFlights));
}
```

#### UpdateFlightStatusesForAirportsAsync Method
This is an exact copy of `FlightService.UpdateFlightStatusesAsync` including:
- Midnight-crossing detection for one-way flights
- Proper timezone conversion using IANA timezone IDs
- Round-trip handling
- Cancelled flight protection
- Database persistence of status changes

```csharp
// For one-way flights
var departureLocal = flight.FlightDate.ToDateTime(flight.DepartureTime);
var departureTimeZone = TimeZoneInfo.FindSystemTimeZoneById(flight.DepartureAirport.TimeZoneId);
var departureUtc = TimeZoneInfo.ConvertTimeToUtc(departureLocal, departureTimeZone);

// Arrival date: handles midnight crossings
var arrivalDate = flight.ArrivalTime < flight.DepartureTime
    ? flight.FlightDate.AddDays(1)
    : flight.FlightDate;

var arrivalLocal = arrivalDate.ToDateTime(flight.ArrivalTime);
var arrivalTimeZone = TimeZoneInfo.FindSystemTimeZoneById(flight.ArrivalAirport.TimeZoneId);
var arrivalUtc = TimeZoneInfo.ConvertTimeToUtc(arrivalLocal, arrivalTimeZone);

if (arrivalUtc <= now)
    newStatus = FlightStatus.Completed;
else if (departureUtc <= now)
    newStatus = FlightStatus.Departed;
else
    newStatus = FlightStatus.Scheduled;
```

### Data Flow (Fixed)

```
1. Admin Panel → GET /airports API
2. AirportService.GetAllAirportsAsync()
3. Fetch all flights (with navigation properties)
4. UpdateFlightStatusesForAirportsAsync(flights)
   - EA105: 14/08/2026 22:00 UTC+4 → 18:00 UTC (departure)
   - EA105: 15/08/2026 00:00 UTC+3 → 21:00 UTC (arrival)
   - Current time < 18:00 UTC → Status = Scheduled
   - Save to database
5. Calculate airport counts using UPDATED flight list:
   - associatedFlights = flights where airport is departure OR arrival
   - totalFlightCount = count(status != Cancelled)
   - plannedFlightCount = count(status == Scheduled)
   - inProgressFlightCount = count(status == Departed)
6. Return AirportResponse with correct counts
7. Frontend renders values from API response
```

### Expected Results

#### Current (EA105 is Scheduled)
```
GNU: 
  Total Flights = 2
  Planned Flights = 1 (EA105)
  In-progress Flights = 0
  Status = Active

IST: 
  Total Flights = 2
  Planned Flights = 1 (EA105)
  In-progress Flights = 0
  Status = Active
```

#### After EA105 Departs (Status → Departed)
```
GNU:
  Total Flights = 2
  Planned Flights = 0
  In-progress Flights = 1 (EA105)
  Status = Active

IST:
  Total Flights = 2
  Planned Flights = 0
  In-progress Flights = 1 (EA105)
  Status = Active
```

#### After EA105 Completes
```
GNU:
  Total Flights = 2
  Planned Flights = 0
  In-progress Flights = 0
  Status = Inactive

IST:
  Total Flights = 2
  Planned Flights = 0
  In-progress Flights = 0
  Status = Inactive
```

### Frontend Already Configured

The frontend (`admin_panel.js` and `admin_panel.html`) was already updated to:
1. Display the new "İcrada olan Uçuşlar" column
2. Use `airport.plannedFlightCount` and `airport.inProgressFlightCount` from API
3. Block editing when either count > 0
4. Show appropriate localized messages

### Backend Edit Protection

`AdminService.UpdateAirportAsync` already checks for both:
```csharp
var plannedFlightCount = allFlights.Count(f => 
    f.Status == FlightStatus.Scheduled && ...);

var inProgressFlightCount = allFlights.Count(f => 
    f.Status == FlightStatus.Departed && ...);

if (plannedFlightCount > 0)
    throw new InvalidOperationException(...);

if (inProgressFlightCount > 0)
    throw new InvalidOperationException(...);
```

## Why This Fix Works

1. **Single Source of Truth**: Flight statuses are updated ONCE and the same list is used for all calculations
2. **No Timing Issues**: No gap between status update and count calculation
3. **Proper Timezone Handling**: Uses the same logic as FlightService (midnight-crossing aware)
4. **Database Persistence**: Status changes are saved immediately
5. **Navigation Properties Loaded**: FlightRepository.GetAllAsync() includes all required airports

## Testing

1. **Restart backend** to apply changes
2. Navigate to Admin Panel → Airports
3. Verify GNU and IST show Planned Flights = 1
4. Verify both show In-progress Flights = 0
5. Verify both show Status = Active
6. Try to edit GNU → Toast appears: "Planlaşdırılmış uçuşu olan hava limanını redaktə etmək mümkün deyil."
7. Wait for EA105 to depart (or change flight date for testing)
8. Refresh page
9. Verify counts moved from Planned to In-progress
10. Verify Status still Active
11. Try to edit → Different message appears

## No Changes Made To
- Flight generation logic
- Flight scheduling
- Flight creation/edit
- Flight status calculation rules (reused exactly)
- Frontend display logic (already correct)
- Database schema
