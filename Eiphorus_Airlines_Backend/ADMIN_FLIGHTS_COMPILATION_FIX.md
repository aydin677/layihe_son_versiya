# Admin Flights Page - Compilation Errors Fixed

## Errors Fixed

### Error 1: IBookingRepository.GetByFlightIdAsync() does not exist ✅ FIXED

**Issue**: `AdminService.GetAllFlightsAsync()` was calling `_bookingRepository.GetByFlightIdAsync()` which didn't exist.

**Solution**: Added the method to both interface and implementation.

#### Changes:

**File**: `Eiphorus.Domain/Interfaces/IBookingRepository.cs`
```csharp
/// <summary>
/// Gets all bookings for a specific flight.
/// </summary>
Task<IEnumerable<Booking>> GetByFlightIdAsync(int flightId, CancellationToken cancellationToken = default);
```

**File**: `Eiphorus.Infrastructure/Repositories/BookingRepository.cs`
```csharp
public async Task<IEnumerable<Booking>> GetByFlightIdAsync(
    int flightId,
    CancellationToken cancellationToken = default)
    => await _dbSet
        .Where(b => b.FlightId == flightId)
        .ToListAsync(cancellationToken);
```

### Error 2: Airport.City and Airport.UtcOffset properties don't exist ✅ FIXED

**Issue**: `AdminService.GetAllFlightsAsync()` was trying to access:
- `flight.DepartureAirport?.City`
- `flight.DepartureAirport?.UtcOffset`
- `flight.ArrivalAirport?.City`
- `flight.ArrivalAirport?.UtcOffset`

These properties don't exist in the Airport entity.

**Actual Airport Properties**:
- `CityAz`, `CityEn`, `CityRu` (multilingual city names)
- `TimeZoneId` (IANA timezone identifier like "Asia/Baku")

**Solution**: 
1. Use `CityEn` for English city names
2. Compute UTC offset dynamically from `TimeZoneId` using .NET `TimeZoneInfo`

#### Changes:

**File**: `Eiphorus.Application/Services/AdminService.cs`

Added helper method:
```csharp
/// <summary>
/// Computes UTC offset string from IANA TimeZoneId.
/// </summary>
private string ComputeUtcOffset(string? timeZoneId, DateTime dateTime)
{
    if (string.IsNullOrEmpty(timeZoneId))
        return "UTC+0";

    try
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var offset = timeZone.GetUtcOffset(dateTime);
        var hours = offset.Hours;
        var sign = hours >= 0 ? "+" : "";
        return $"UTC{sign}{hours}";
    }
    catch
    {
        return "UTC+0";
    }
}
```

Updated GetAllFlightsAsync():
```csharp
// Compute UTC offset from TimeZoneId
string departureUtcOffset = ComputeUtcOffset(flight.DepartureAirport?.TimeZoneId, departureDateTime);
string arrivalUtcOffset = ComputeUtcOffset(flight.ArrivalAirport?.TimeZoneId, arrivalDateTime);

// Use English city names
string departureCity = flight.DepartureAirport?.CityEn ?? "-";
string arrivalCity = flight.ArrivalAirport?.CityEn ?? "-";
```

### Error 3: IEnumerable.Count property used instead of Count() method ✅ FIXED

**Issue**: Code was using `.Count` (property) on `IEnumerable<Booking>` instead of `.Count()` (LINQ method).

**Solution**: Convert to list first, then use `.Count` property:
```csharp
var bookingsList = flightBookings.ToList();
int totalBookings = bookingsList.Count;
int confirmedBookings = bookingsList.Count(b => b.Status == BookingStatus.Confirmed);
```

## Files Modified

### Domain Layer
1. **Eiphorus.Domain/Interfaces/IBookingRepository.cs**
   - Added `GetByFlightIdAsync()` method signature

### Infrastructure Layer
2. **Eiphorus.Infrastructure/Repositories/BookingRepository.cs**
   - Implemented `GetByFlightIdAsync()` method

### Application Layer
3. **Eiphorus.Application/Services/AdminService.cs**
   - Fixed property access: `City` → `CityEn`
   - Fixed property access: `UtcOffset` → computed from `TimeZoneId`
   - Added `ComputeUtcOffset()` helper method
   - Fixed `.Count` → `.Count` with `.ToList()` conversion

4. **Eiphorus.Application/Interfaces/IAdminService.cs**
   - Already contains `GetAllFlightsAsync()` - no changes needed

## Architecture Decisions

### Why Use CityEn Instead of Multi-language?

**Current Implementation**: Using `CityEn` for all admin panel displays.

**Reason**: Admin panel is internal tool. Using English consistently simplifies the implementation.

**Future Enhancement**: If multi-language admin panel is needed, the frontend can pass a language parameter and the backend can select the appropriate city field (`CityAz`/`CityEn`/`CityRu`).

### Why Compute UTC Offset Instead of Storing It?

**Reason**: 
- UTC offsets change with Daylight Saving Time (DST)
- Storing a static offset would be incorrect during DST transitions
- Computing from `TimeZoneId` ensures accuracy for any date/time

**Example**:
- Baku (TimeZoneId: "Asia/Baku") has UTC+4 year-round (no DST)
- Istanbul (TimeZoneId: "Europe/Istanbul") has UTC+3 normally, but could change if Turkey reintroduces DST

The `ComputeUtcOffset()` method handles this automatically.

### Why Not Eager Load All SeatReservations?

**Current Implementation**: Loading all seat reservations in the loop.

**Issue**: This could be optimized by eager loading SeatReservations grouped by FlightId.

**Decision**: Kept simple implementation for now. If performance becomes an issue:
```csharp
// Optimized version (future enhancement):
var allFlightIds = flights.Select(f => f.Id).ToList();
var allSeatReservations = await _seatReservationRepository.GetAllAsync(cancellationToken);
var reservationsByFlight = allSeatReservations
    .Where(sr => allFlightIds.Contains(sr.FlightId))
    .GroupBy(sr => sr.FlightId)
    .ToDictionary(g => g.Key, g => g.ToList());

// Then use: reservationsByFlight[flight.Id].Count(sr => sr.IsCheckedIn)
```

## Testing Checklist

After these fixes, verify:

✅ **Project Compiles**
- No CS1061 errors for missing properties
- No CS0103 errors for missing methods
- Build succeeds without warnings

✅ **GET /api/admin/flights Endpoint Works**
- Returns list of flights
- All fields populated correctly
- City names display in English
- UTC offsets computed correctly (e.g., "UTC+4", "UTC+3", "UTC-5")

✅ **Booking Statistics Accurate**
- Total bookings count matches database
- Confirmed/CheckedIn/Cancelled breakdowns correct
- Checked-in passengers count accurate

✅ **Frontend Displays Data**
- Flights table populates
- City names shown correctly
- Time with UTC offset displays: "09:00 (UTC+4 • Baku)"
- Modal shows accurate statistics

## Notes

1. **No Entity Changes Required**: All fixes use existing Airport properties (`CityEn`, `TimeZoneId`).

2. **No Database Migration Needed**: No schema changes were made.

3. **Backward Compatibility**: Existing booking/payment logic untouched.

4. **TimeZone Accuracy**: UTC offset computation respects DST rules automatically.

5. **Language Support**: Currently English-only. Multi-language support can be added by:
   - Adding language parameter to API endpoint
   - Selecting appropriate city field based on language
   - Example: `language == "az" ? CityAz : language == "ru" ? CityRu : CityEn`

## Expected Result

Admin Flights page now:
- ✅ Compiles successfully
- ✅ Uses correct Airport properties
- ✅ Computes UTC offsets dynamically
- ✅ Displays English city names
- ✅ Provides accurate booking statistics
- ✅ No architectural changes or breaking changes
