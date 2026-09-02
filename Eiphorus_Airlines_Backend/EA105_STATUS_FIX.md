# EA105 Flight Status Fix

## Problem
EA105 was incorrectly showing as "Tamamlanıb" (Completed) when it should show "Planlaşdırılıb" (Scheduled).

## Root Cause
The `UpdateFlightStatusesAsync` method in `FlightService.cs` was not handling **midnight-crossing flights** correctly.

For EA105:
- Departure: 14/08/2026 22:00 at GNU (UTC+4)
- Arrival: 15/08/2026 00:00 at IST (UTC+3)

The old code used `flight.FlightDate` (14/08) for both departure and arrival, resulting in:
- Arrival: 14/08/2026 00:00 UTC+3 = 13/08/2026 21:00 UTC ❌

This made it appear that the flight had already arrived (in the past), marking it as Completed.

## Solution
Added midnight-crossing detection logic (already used in `MappingProfile.cs`):

```csharp
// Arrival date: same as departure unless the flight crosses midnight
// (ArrivalTime < DepartureTime means we ticked past 00:00)
var arrivalDate = flight.ArrivalTime < flight.DepartureTime
    ? flight.FlightDate.AddDays(1)
    : flight.FlightDate;

// Convert arrival (local time at arrival airport) to UTC
var arrivalLocal = arrivalDate.ToDateTime(flight.ArrivalTime);
var arrivalTimeZone = TimeZoneInfo.FindSystemTimeZoneById(flight.ArrivalAirport.TimeZoneId);
var arrivalUtc = TimeZoneInfo.ConvertTimeToUtc(arrivalLocal, arrivalTimeZone);
```

Now for EA105:
- Since 00:00 < 22:00, arrival date becomes 15/08/2026
- Arrival: 15/08/2026 00:00 UTC+3 = 14/08/2026 21:00 UTC ✓

## Correct Status Calculation
With proper UTC conversion:
- Departure: 14/08/2026 22:00 UTC+4 = **14/08/2026 18:00 UTC**
- Arrival: 15/08/2026 00:00 UTC+3 = **14/08/2026 21:00 UTC**

Status logic (current date is 24/07/2026):
- Before 18:00 UTC → **Scheduled** ✓
- 18:00 UTC - 21:00 UTC → **Departed** (InProgress)
- After 21:00 UTC → **Completed**

## Files Modified
- `Eiphorus_Airlines_Backend/Eiphorus.Application/Services/FlightService.cs`
  - Updated `UpdateFlightStatusesAsync` method
  - Added midnight-crossing logic for both one-way and round-trip flights

## Testing
1. Build the solution: `dotnet build Eiphorus.sln`
2. Start the backend: `dotnet run`
3. Navigate to the Flights page
4. Verify EA105 shows "Planlaşdırılıb" (Scheduled)
5. Check browser console API response: `status: "Scheduled"`

## Impact
- Fixes all midnight-crossing flights (not just EA105)
- Works automatically based on current UTC time
- No database changes required - status is calculated dynamically
- Applies to both one-way and round-trip flights
