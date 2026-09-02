# CS1061 Seat Repository Method Name Fix

## Problem
Compilation error CS1061 in `AdminService.cs` around line 911:

```
'ISeatRepository' does not contain a definition for 'GetSeatsByFlightIdAsync'
```

The code was calling a non-existent method `GetSeatsByFlightIdAsync()`.

## Root Cause
Method name mismatch between what was called and what actually exists in the repository:

- **Called:** `GetSeatsByFlightIdAsync(flightId, cancellationToken)` ❌
- **Actual:** `GetSeatsByFlightAsync(flightId, cancellationToken)` ✅

The actual method name does NOT include "Id" - it's `GetSeatsByFlightAsync`, not `GetSeatsByFlightIdAsync`.

## Solution

### Fixed Method Call in AdminService.cs

**Before:**
```csharp
// 3. Delete all Seats for this flight
var seats = await _seatRepository.GetSeatsByFlightIdAsync(flightId, cancellationToken);  // ❌ WRONG

foreach (var seat in seats)
{
    _seatRepository.Remove(seat);
}
```

**After:**
```csharp
// 3. Delete all Seats for this flight
var seats = await _seatRepository.GetSeatsByFlightAsync(flightId, cancellationToken);  // ✅ CORRECT

foreach (var seat in seats)
{
    _seatRepository.Remove(seat);
}
```

### Repository Architecture Verified

#### ISeatRepository Interface (`Eiphorus.Domain/Interfaces/ISeatRepository.cs`)

```csharp
public interface ISeatRepository : IRepository<Seat>
{
    Task<IEnumerable<Seat>> GetSeatsByFlightAndCabinAsync(
        int flightId,
        CabinClass cabinClass,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all seats for a specific flight.
    /// </summary>
    Task<IEnumerable<Seat>> GetSeatsByFlightAsync(  // ✅ Correct name
        int flightId,
        CancellationToken cancellationToken = default);

    Task<Seat?> GetSeatByCodeAsync(
        int flightId,
        string seatCode,
        CancellationToken cancellationToken = default);

    Task<Seat?> GetSeatByCodeAsync(
        int flightId,
        CabinClass cabinClass,
        string seatCode,
        CancellationToken cancellationToken = default);
}
```

#### SeatRepository Implementation (`Eiphorus.Infrastructure/Repositories/SeatRepository.cs`)

```csharp
public async Task<IEnumerable<Seat>> GetSeatsByFlightAsync(
    int flightId,
    CancellationToken cancellationToken = default)
    => await _dbSet
        .Where(s => s.FlightId == flightId)  // ✅ Uses Seat.FlightId property
        .OrderBy(s => s.CabinClass)
        .ThenBy(s => s.Row)
        .ThenBy(s => s.Letter)
        .ToListAsync(cancellationToken);
```

#### Seat Entity Verified (`Eiphorus.Domain/Entities/Seat.cs`)

```csharp
public class Seat
{
    public int Id { get; set; }

    public int FlightId { get; set; }  // ✅ Property exists
    public Flight Flight { get; set; } = null!;

    public int Row { get; set; }
    public string Letter { get; set; } = string.Empty;
    public string SeatCode => $"{Row}{Letter}";

    public CabinClass CabinClass { get; set; }
    public SeatType   SeatType   { get; set; }
    public SeatStatus Status     { get; set; } = SeatStatus.Available;
    public decimal ExtraPrice { get; set; } = 0;

    public ICollection<SeatReservation> Reservations { get; set; } = new List<SeatReservation>();
}
```

## Verification

### ✅ Correct Method Exists
- Interface defines `GetSeatsByFlightAsync()` 
- Implementation exists in `SeatRepository`
- Method queries `Seat.FlightId` property correctly

### ✅ Property Names Match
- `Seat` entity has `FlightId` property (int)
- Repository query uses `s.FlightId == flightId`
- EF Core mapping is correct

### ✅ Consistent with Architecture
- Follows existing repository pattern
- No new methods needed to be created
- Simple typo fix in method name

## Files Modified

### Backend
- **`Eiphorus.Application/Services/AdminService.cs`**
  - Line ~911: Changed `GetSeatsByFlightIdAsync` → `GetSeatsByFlightAsync`

## Result

**Before:**
```
CS1061: 'ISeatRepository' does not contain a definition for 'GetSeatsByFlightIdAsync'
Build failed ❌
```

**After:**
```
Method call matches interface definition
Calls existing GetSeatsByFlightAsync() method
Build succeeds ✅
```

### Complete Flight Deletion Flow (Fixed)

```
DeleteFlightAsync(int flightId)
│
├─ 1. Handle Bookings (with refund logic)
│  ├─ Cancelled → Delete directly
│  ├─ Pending/Confirmed → Current policy + delete
│  └─ Checked-in → Snapshot policy + delete
│  └─ SaveChanges()
│
├─ 2. Delete CabinPassengerReservations
│  ├─ Find all where FlightId = flightId
│  └─ Remove each one
│
├─ 3. Delete SeatReservations
│  ├─ Find all where FlightId = flightId
│  └─ Remove each one
│
├─ 4. Delete Seats ✅ FIXED
│  ├─ GetSeatsByFlightAsync(flightId) ← Correct method name
│  └─ Remove each seat
│  └─ SaveChanges()
│
└─ 5. Delete Flight
   ├─ Remove flight entity
   └─ SaveChanges()
```

## Summary

Simple method name typo fix:
- Called: `GetSeatsByFlightIdAsync` ❌
- Should be: `GetSeatsByFlightAsync` ✅

No new repository methods needed. The correct method already existed and was fully implemented. The compilation error is now resolved.

---

**Date:** January 26, 2025  
**Status:** ✅ Complete
**Related:** FLIGHT_DELETION_FK_CONSTRAINT_FIX.md
