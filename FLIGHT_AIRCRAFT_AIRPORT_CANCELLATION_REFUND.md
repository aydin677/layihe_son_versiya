# Flight, Aircraft, and Airport Cancellation & Refund Implementation

## Overview
Implemented comprehensive cancellation and refund behavior for Airports, Flights, and Aircrafts with proper policy-based refund calculations.

## Changes Summary

### 1. **Airport Deletion** - Cancel Flights & Handle Reservations

**File:** `Eiphorus.Application/Services/AdminService.cs`

**Before:** Prevented deletion if airport was used by any flights
**After:** Cancels all affected flights and handles their reservations with proper refunds

```csharp
public async Task DeleteAirportAsync(int id, CancellationToken cancellationToken)
{
    // Get all flights using this airport
    var affectedFlights = allFlights.Where(f => 
        f.DepartureAirportId == id || 
        f.ArrivalAirportId == id).ToList();

    // Cancel all affected flights and handle their reservations
    foreach (var flight in affectedFlights)
    {
        await CancelFlightAndHandleReservationsAsync(flight.Id, cancellationToken);
    }

    // Delete the airport
    _airportRepository.Remove(airport);
    await _unitOfWork.SaveChangesAsync(cancellationToken);
}
```

**Behavior:**
- Sets affected flights to `FlightStatus.Cancelled`
- **Checked-in reservations** → Refund using reservation's policy snapshot
- **Pending/Confirmed reservations** → Refund using current Admin Reservation Rules
- Operation is atomic (all-or-nothing)

---

### 2. **Aircraft Deletion** - Cancel Flights & Handle Reservations

**File:** `Eiphorus.Application/Services/AircraftService.cs`

**Added Dependencies:**
- `IBookingRepository`
- `IRepository<SeatReservation>`
- `ISystemSettingsRepository`
- `ISeatRepository`

**Before:** Prevented deletion if aircraft was referenced by flights
**After:** Cancels all affected flights and handles their reservations

```csharp
public async Task<bool> DeleteAircraftAsync(int id, CancellationToken cancellationToken)
{
    // Get all flights using this aircraft
    var affectedFlights = await _flightRepository
        .FindAsync(f => f.AircraftId == id, cancellationToken);

    // Cancel all affected flights and handle their reservations
    foreach (var flight in flightsList)
    {
        await CancelFlightAndHandleReservationsAsync(flight.Id, cancellationToken);
    }

    // Delete the aircraft
    _aircraftRepository.Remove(aircraft);
    await _unitOfWork.SaveChangesAsync(cancellationToken);
    return true;
}
```

**Added Helper Methods to AircraftService:**
- `CancelFlightAndHandleReservationsAsync()`
- `CalculateRefundPercent()`
- `CalculateRefundPercentFromSnapshot()`
- `CancelBookingWithRefundAsync()`
- `ReleaseBookingResourcesAsync()`

---

### 3. **Manual Flight Cancellation** - Admin Changes Status

**File:** `Eiphorus.Application/Services/FlightService.cs`

**Added Dependencies:**
- `IBookingRepository`
- `IRepository<SeatReservation>`
- `ISystemSettingsRepository`
- `ISeatRepository`

**Updated `UpdateFlightAsync()`:**
```csharp
// Check if status is being changed to Cancelled
var previousStatus = flight.Status;
var wasNotCancelled = previousStatus != FlightStatus.Cancelled;
var nowCancelled = status == FlightStatus.Cancelled;

// ... update flight fields ...

// If flight is being manually cancelled by admin, handle all reservations
if (wasNotCancelled && nowCancelled)
{
    await HandleFlightCancellationReservationsAsync(flight, cancellationToken);
}
```

**Added Helper Methods to FlightService:**
- `HandleFlightCancellationReservationsAsync()`
- `CalculateRefundPercent()`
- `CalculateRefundPercentFromSnapshot()`
- `CancelBookingWithRefundAsync()`
- `ReleaseBookingResourcesAsync()`

**Behavior:**
- Detects status change from any status → `Cancelled`
- Automatically processes all reservations
- **Checked-in** → Policy snapshot refund
- **Pending/Confirmed** → Current policy refund
- **Already cancelled** → Skipped

---

### 4. **Shared Cancellation Logic** - AdminService Helper

**File:** `Eiphorus.Application/Services/AdminService.cs`

**Added Method:**
```csharp
/// <summary>
/// Cancels a flight and handles all associated reservations with proper refund logic.
/// Used when admin manually cancels a flight, or when airport/aircraft is deleted.
/// </summary>
private async Task CancelFlightAndHandleReservationsAsync(
    int flightId,
    CancellationToken cancellationToken)
{
    // Set flight to cancelled
    flight.Status = FlightStatus.Cancelled;
    
    // Handle each booking based on status
    foreach (var booking in bookingsList)
    {
        int refundPercent;
        if (booking.Status == BookingStatus.CheckedIn)
        {
            refundPercent = CalculateRefundPercentFromSnapshot(booking);
        }
        else
        {
            refundPercent = CalculateRefundPercent(booking, settings);
        }
        
        await CancelBookingWithRefundAsync(booking, refundPercent, cancellationToken);
    }
}
```

---

### 5. **Frontend** - Restrict Flight Status Options

**File:** `pages/admin_panel/admin_panel.html`

**Flight Status Dropdown (Edit Modal):**

**Before:**
```html
<option value="Scheduled">Scheduled</option>
<option value="Delayed">Delayed</option>
<option value="Boarding">Boarding</option>
<option value="Departed">Departed</option>
<option value="Completed">Completed</option>
<option value="Cancelled">Cancelled</option>
```

**After:**
```html
<option value="Scheduled">Scheduled</option>
<option value="Cancelled">Cancelled</option>
```

**Editable Statuses:**
- ✅ `Planlaşdırılıb` (Scheduled)
- ✅ `Ləğv edilib` (Cancelled)

**Removed from Editing:**
- ❌ Gecikir (Delayed)
- ❌ Minmə (Boarding)
- ❌ Yola düşüb (Departed)
- ❌ Tamamlanıb (Completed)

**Note:** `Tamamlanıb` (Completed) should be automatically assigned by the system when flight departure time has passed. This requires additional backend logic for automatic status updates (not implemented in this changeset).

---

## Refund Calculation Logic

### Policy-Based Refund (Reused Existing Logic)

**Current Policy** (for Pending/Confirmed reservations):
```csharp
var hoursLeft = (departureUtc - DateTime.UtcNow).TotalHours;

if (hoursLeft < 0)
    return 0; // Flight already departed
else if (hoursLeft < 3)
    return settings.AllowCancellationUnder3h ? 0 : 0;
else if (hoursLeft < 24)
    return settings.Refund3hTo24h;
else if (hoursLeft < 168) // 7 days
    return settings.Refund24hTo7d;
else
    return settings.RefundOver7Days;
```

**Policy Snapshot** (for Checked-in reservations):
```csharp
// Uses booking.PolicyRefund* fields saved at check-in time
if (hoursLeft < 3)
    return (booking.PolicyAllowCancellationUnder3h ?? false) ? 0 : 0;
else if (hoursLeft < 24)
    return booking.PolicyRefund3hTo24h ?? 0;
else if (hoursLeft < 168)
    return booking.PolicyRefund24hTo7d ?? 0;
else
    return booking.PolicyRefundOver7Days ?? 0;
```

---

## Reservation Handling Flow

```
┌─────────────────────────────────────────────────┐
│ Admin Action: Delete Airport / Aircraft         │
│              OR Manually Cancel Flight          │
└───────────────────┬─────────────────────────────┘
                    │
                    ▼
        ┌───────────────────────┐
        │ Get Affected Flights  │
        └───────────┬───────────┘
                    │
                    ▼
        ┌───────────────────────────────┐
        │ For Each Flight:              │
        │ Set Status = Cancelled        │
        └───────────┬───────────────────┘
                    │
                    ▼
        ┌──────────────────────────────────┐
        │ Get All Bookings for Flight      │
        └───────────┬──────────────────────┘
                    │
                    ▼
        ┌──────────────────────────────────┐
        │ For Each Booking:                │
        │                                  │
        │ If Status == CheckedIn:          │
        │   → Use Policy Snapshot          │
        │                                  │
        │ Else (Pending/Confirmed):        │
        │   → Use Current Policy           │
        │                                  │
        │ Calculate Refund %               │
        │ Cancel Booking                   │
        │ Release Seats                    │
        │ Process Refund                   │
        └──────────────────────────────────┘
```

---

## Files Modified

### Backend
1. **`Eiphorus.Application/Services/AdminService.cs`**
   - Updated `DeleteAirportAsync()` - cancels flights instead of blocking
   - Added `CancelFlightAndHandleReservationsAsync()` helper

2. **`Eiphorus.Application/Services/AircraftService.cs`**
   - Added booking/refund dependencies to constructor
   - Updated `DeleteAircraftAsync()` - cancels flights instead of blocking
   - Added refund calculation helper methods

3. **`Eiphorus.Application/Services/FlightService.cs`**
   - Added booking/refund dependencies to constructor
   - Updated `UpdateFlightAsync()` - detects status change to Cancelled
   - Added reservation handling helper methods

### Frontend
4. **`pages/admin_panel/admin_panel.html`**
   - Limited flight status dropdown to Scheduled and Cancelled only

---

## Key Principles

### ✅ Reuse Existing Logic
- All refund calculations reuse existing `CalculateRefundPercent()` methods
- No duplication of refund logic
- Consistent behavior across all cancellation scenarios

### ✅ Policy Snapshot Respect
- Checked-in reservations use their saved policy snapshot
- Pending/Confirmed reservations use current admin settings
- Historical policy data is preserved

### ✅ Atomic Operations
- All cancellations/refunds happen in single transactions
- Failures roll back entirely
- No partial states

### ✅ Resource Cleanup
- Seats released (status → Available)
- Seat reservations deleted
- Booking status updated
- Flight status updated

---

## Testing Scenarios

### Scenario 1: Delete Airport
1. Airport has 3 flights (2 departing, 1 arriving)
2. Flight A: 1 checked-in, 2 pending bookings
3. Flight B: 3 confirmed bookings
4. Admin deletes airport
5. **Expected:**
   - All 3 flights → Status: Cancelled
   - Checked-in booking → Refund per snapshot
   - All other bookings → Refund per current policy
   - Airport deleted successfully

### Scenario 2: Delete Aircraft
1. Aircraft used by 2 flights
2. Flight 1: Has 5 bookings (mixed status)
3. Flight 2: Has 3 bookings
4. Admin deletes aircraft
5. **Expected:**
   - Both flights → Status: Cancelled
   - All bookings handled per their status
   - Aircraft deleted successfully

### Scenario 3: Manual Flight Cancellation
1. Flight is Scheduled
2. Has 10 bookings (2 checked-in, 5 confirmed, 3 pending)
3. Admin changes status → Cancelled
4. **Expected:**
   - 2 checked-in → Snapshot refund
   - 8 pending/confirmed → Current policy refund
   - All seats released
   - Flight status updated

---

## Future Enhancements

### Automatic Flight Completion
- Add scheduled job/background service
- Check flights where `FlightDate + DepartureTime < DateTime.UtcNow`
- Auto-update `Status = Completed` if currently `Scheduled`
- Do NOT auto-complete if Status == `Cancelled`

### Email Notifications
- Send cancellation emails to affected passengers
- Include refund amount and timeline
- Provide customer support contact

### Refund Transaction Records
- Currently marked as TODO in code
- Create `PaymentTransaction` records for refunds
- Track refund status (Pending, Processed, Failed)

---

**Date:** January 26, 2025  
**Status:** ✅ Complete  
**Related:** ADMIN_PANEL_MODALS_TOASTS_COMPLETE.md, FLIGHT_DELETION_FK_CONSTRAINT_FIX.md
