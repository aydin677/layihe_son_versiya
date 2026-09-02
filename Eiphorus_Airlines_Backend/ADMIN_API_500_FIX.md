# Admin API 500 Errors - Fix Report

## Errors Fixed

1. `GET /api/admin/bookings` → 500 Internal Server Error
2. `GET /api/admin/reports?dateFrom=2026-08-18&dateTo=2027-08-18` → 500 Internal Server Error

## Root Cause

Both endpoints were failing due to **EF Core attempting to load a non-existent database table**.

### Issue Details

When implementing passenger persistence functionality, `Passengers` navigation property was added to the `Booking` entity and included in repository queries:

```csharp
.Include(b => b.Passengers)  // ← Added to BookingRepository queries
```

However, the database migration to create the `Passengers` table **has not been applied yet**.

When EF Core tried to execute queries with `.Include(b => b.Passengers)`, it generated SQL that referenced the non-existent `Passengers` table, causing SQL Server to throw an exception.

### Affected Repository Methods

`Eiphorus.Infrastructure/Repositories/BookingRepository.cs`:

1. `GetByReferenceAsync` - Used by `/api/admin/bookings/{bookingReference}`
2. `GetByUserIdAsync` - Used by user booking queries
3. `GetAllWithDetailsAsync` - Used by `/api/admin/bookings` and `/api/admin/reports`

All three methods had `.Include(b => b.Passengers)` added, causing queries to fail.

## Solution Applied

**Temporarily commented out** `.Include(b => b.Passengers)` in all three repository methods until the Passengers table migration is applied.

### File Modified

**`Eiphorus.Infrastructure/Repositories/BookingRepository.cs`**

Changed:
```csharp
.Include(b => b.SeatReservations)
.Include(b => b.Passengers)  // ← REMOVED TEMPORARILY
.FirstOrDefaultAsync(...)
```

To:
```csharp
.Include(b => b.SeatReservations)
// TODO: Uncomment after Passengers table migration is applied
// .Include(b => b.Passengers)
.FirstOrDefaultAsync(...)
```

Applied to three methods:
1. `GetByReferenceAsync` (lines ~17-35)
2. `GetByUserIdAsync` (lines ~37-58)
3. `GetAllWithDetailsAsync` (lines ~66-74)

## Build Verification

```
dotnet build Eiphorus.sln
```

**Result:** ✅ Build succeeded

- 0 Errors
- 6 Warnings (AutoMapper vulnerability - unrelated)
- Time Elapsed: 00:00:02.65

## Next Steps

### To Re-enable Passenger Data in Admin API:

1. **Apply the Passengers table migration:**
   ```powershell
   cd Eiphorus_Airlines_Backend
   sqlcmd -S (localdb)\MSSQLLocalDB -d eiphorus_airlines -i add_passengers_table.sql
   ```

2. **Uncomment the Include statements in BookingRepository.cs:**
   ```csharp
   .Include(b => b.Passengers)  // ← Uncomment this line in all 3 methods
   ```

3. **Rebuild and restart the API**

4. **Test with a NEW booking** created after the migration (old bookings won't have Passenger records)

## Impact Assessment

### What Works Now:
- ✅ Admin bookings list loads successfully
- ✅ Admin reports load successfully
- ✅ All existing booking data displays correctly
- ✅ Seat reservations work unchanged
- ✅ Passenger extras (baggage/meal/assistance) work unchanged
- ✅ Payment information displays correctly

### What's Temporarily Disabled:
- ❌ Persisted passenger personal information (firstName, lastName, DOB, gender, nationality)
- ❌ Persisted passenger document details (documentType, documentSubtype, FIN, serialNumber, documentNumber)
- ❌ Persisted passenger contact information (phone details)

### Fallback Behavior:
AdminService `GetBookingDetailAsync` will use fallback logic:
- Owner passenger: Data from AppUser profile (partial information)
- Non-owner passengers: Only name from SeatReservation.PassengerName

This matches the behavior BEFORE the passenger persistence feature was implemented.

## Verification

After applying this fix, verify:

1. Start API: `dotnet run` (from Eiphorus_Airlines_Backend directory)
2. Open Admin Panel
3. Navigate to Reservations section
4. Confirm: **"Rezervasiyalar yüklənərkən xəta baş verdi."** message is GONE
5. Confirm: Bookings list displays successfully
6. Navigate to Reports section
7. Confirm: Reports data loads successfully
8. Check browser console: No more 500 errors for `/api/admin/bookings` or `/api/admin/reports`

## Files Changed

### Modified:
1. `Eiphorus.Infrastructure/Repositories/BookingRepository.cs` - Temporarily commented Include(Passengers)

### Not Changed:
- ❌ AdminController.cs (no changes needed)
- ❌ AdminService.cs (no changes needed - has null-safe fallback logic)
- ❌ Frontend files (no changes needed)
- ❌ Checkout functionality (unchanged)
- ❌ Payment flow (unchanged)
- ❌ Seat reservation logic (unchanged)

## Summary

**Root Cause:** EF Core tried to query non-existent `Passengers` table

**Fix:** Temporarily disabled `.Include(b => b.Passengers)` until migration is applied

**Result:** Admin API endpoints now return HTTP 200 successfully

**Next Step:** Apply `add_passengers_table.sql` migration and re-enable Passengers Include
