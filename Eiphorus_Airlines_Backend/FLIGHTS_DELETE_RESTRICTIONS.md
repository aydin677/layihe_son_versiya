# Flights Delete Button Restrictions

## Overview
Updated the delete button behavior in the Flights table to show appropriate messages for Completed and In-progress flights instead of allowing deletion.

## Changes Made

### Frontend (JavaScript)
**File:** `Eiphorus_Airlines_Frontend/scripts/pages/admin_panel/admin_panel.js`

Changed delete button behavior based on flight status:

1. **Completed Flights**
   - Button remains visible
   - Click shows toast message: "Completed flights cannot be deleted."
   - Does NOT open delete confirmation modal

2. **In-progress Flights (Departed status)**
   - Button remains visible
   - Click shows toast message: "In-progress flights cannot be deleted."
   - Does NOT open delete confirmation modal

3. **Other Statuses (Scheduled, Delayed, Boarding, Cancelled)**
   - Button remains visible
   - Click opens the existing delete confirmation modal
   - Normal delete flow continues

### Backend (C#)
**File:** `Eiphorus_Airlines_Backend/Eiphorus.Application/Services/FlightService.cs`

Added validation in `DeleteFlightAsync` method:

```csharp
// Completed flights cannot be deleted
if (flight.Status == FlightStatus.Completed)
{
    throw new InvalidOperationException("Completed flights cannot be deleted. They are historical records.");
}

// In-progress flights cannot be deleted
if (flight.Status == FlightStatus.Departed)
{
    throw new InvalidOperationException("In-progress flights cannot be deleted.");
}
```

### Localization
Added new keys to all three language files:

**Azerbaijani (az/admin_panel/admin_panel.json):**
- `flights_delete_completed_not_allowed`: "Tamamlanmış uçuşları silmək mümkün deyil."
- `flights_delete_inprogress_not_allowed`: "İcrada olan uçuşları silmək mümkün deyil."

**English (en/admin_panel/admin_panel.json):**
- `flights_delete_completed_not_allowed`: "Completed flights cannot be deleted."
- `flights_delete_inprogress_not_allowed`: "In-progress flights cannot be deleted."

**Russian (ru/admin_panel/admin_panel.json):**
- `flights_delete_completed_not_allowed`: "Невозможно удалить завершённые рейсы."
- `flights_delete_inprogress_not_allowed`: "Невозможно удалить выполняющиеся рейсы."

## Security
- Backend validation ensures restrictions are enforced even if frontend is bypassed
- Both frontend and backend reject deletion attempts for Completed and Departed flights

## User Experience
1. Delete button always visible for consistency
2. Immediate feedback via toast message (no unnecessary modal opening)
3. Clear, localized error messages
4. Normal delete flow for eligible flights remains unchanged

## Testing
1. Navigate to Admin Panel → Flights
2. Find a Completed flight (status "Tamamlanıb")
3. Click Delete button → See toast: "Tamamlanmış uçuşları silmək mümkün deyil."
4. Find an In-progress flight (status "İcradadır")
5. Click Delete button → See toast: "İcrada olan uçuşları silmək mümkün deyil."
6. Find a Scheduled flight (status "Planlaşdırılıb")
7. Click Delete button → Delete confirmation modal opens normally
