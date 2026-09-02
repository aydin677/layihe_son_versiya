# Passenger Persistence Fix - Implementation Summary

## Problem Identified

Testing reservation `BK-202640726` revealed that passenger personal information was being lost after booking creation.

**Checkout data existed:**
- Passenger 1 (owner): Complete information including Old Generation ID with Serial AA1234568
- Passenger 2 (non-owner): Complete information including New Generation ID with FIN 1654E7D

**Admin API returned:**
- Passenger 1: Partial data with incorrect document field mapping
- Passenger 2: Only name, all other fields missing

## Root Causes Found

### 1. Missing Passenger Entity
The system had NO dedicated Passenger entity to store passenger personal/document information.
- `Booking` entity: Only had `PassengerCount` (int)
- `SeatReservation` entity: Only had `PassengerName` (string) and `PassengerDocument` (string)
- No structured storage for DOB, Gender, Nationality, DocumentType, DocumentSubtype, FIN, SerialNumber, Phone, etc.

### 2. Frontend NOT Sending Passenger Data
`Eiphorus_Airlines_Frontend/scripts/pages/check_out/check_out.js`:
- `validatePassengerForms()` collected all passenger details into `booking.passengers_data`
- `createBooking()` function **DID NOT INCLUDE** `passengers_data` in the booking request
- Only sent: `passengerCount`, `passengerExtras`, seat codes

### 3. Backend DTO Missing Passenger Fields
`Eiphorus.Application/DTOs/Bookings/CreateBookingRequest.cs`:
- Had `PassengerCount` (int)
- Had `PassengerExtras` (List<PassengerExtrasRequest>)
- **NO `Passengers` collection** to receive passenger personal information

### 4. BookingService Not Persisting Passengers
`Eiphorus.Application/Services/BookingService.cs` `CreateBookingAsync`:
- Created Booking entity
- Created BookingExtra records for baggage/meal/assistance
- **Did NOT create Passenger records**

### 5. BookingRepository Not Loading Passengers
`Eiphorus.Infrastructure/Repositories/BookingRepository.cs` `GetByReferenceAsync`:
- Included: User, Flight, Extras, SeatReservations
- **Did NOT Include: Passengers**
- EF Core never loaded Passenger records even if they existed in database

### 6. Database Schema Missing Passengers Table
No migration had been applied to create the `Passengers` table.

## Implementation Changes

### Backend Changes

#### 1. New Passenger Entity
**File:** `Eiphorus_Airlines_Backend/Eiphorus.Domain/Entities/Passenger.cs`

```csharp
public class Passenger
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public int PassengerIndex { get; set; }
    
    // Personal Information
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Nationality { get; set; }
    
    // Document Information (respects document type business rules)
    public string? DocumentType { get; set; }
    public string? DocumentSubtype { get; set; }  // "new" or "old" for ID cards
    public string? FinCode { get; set; }          // New generation ID cards only
    public string? SerialNumber { get; set; }     // Old generation ID cards only
    public string? DocumentNumber { get; set; }   // Passports only
    public DateOnly? DocumentExpiryDate { get; set; }
    
    // Contact Information
    public string? PhoneCountryCode { get; set; }
    public string? PhonePrefix { get; set; }
    public string? PhoneNumber { get; set; }
    
    // Status
    public bool IsMinor { get; set; } = false;
    
    // Audit
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
```

#### 2. Booking Entity Updated
**File:** `Eiphorus_Airlines_Backend/Eiphorus.Domain/Entities/Booking.cs`

Added navigation property:
```csharp
public ICollection<Passenger> Passengers { get; set; } = new List<Passenger>();
```

#### 3. EF Configuration
**File:** `Eiphorus_Airlines_Backend/Eiphorus.Infrastructure/Configurations/PassengerConfiguration.cs`

Configures Passenger entity with proper relationships, indexes, and constraints.

#### 4. DbContext Updated
**File:** `Eiphorus_Airlines_Backend/Eiphorus.Infrastructure/Data/AppDbContext.cs`

Added:
```csharp
public DbSet<Passenger> Passengers { get; set; }
```

#### 5. CreateBookingRequest DTO Extended
**File:** `Eiphorus_Airlines_Backend/Eiphorus.Application/DTOs/Bookings/CreateBookingRequest.cs`

Added:
```csharp
public List<PassengerInfoRequest> Passengers { get; set; } = new();

public class PassengerInfoRequest
{
    public int PassengerIndex { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Nationality { get; set; }
    public string? DocumentType { get; set; }
    public string? DocumentSubtype { get; set; }
    public string? FinCode { get; set; }
    public string? SerialNumber { get; set; }
    public string? DocumentNumber { get; set; }
    public string? DocumentExpiryDate { get; set; }
    public string? PhoneCountryCode { get; set; }
    public string? PhonePrefix { get; set; }
    public string? PhoneNumber { get; set; }
    public bool IsMinor { get; set; } = false;
}
```

#### 6. BookingService Updated
**File:** `Eiphorus_Airlines_Backend/Eiphorus.Application/Services/BookingService.cs`

Added passenger persistence logic in `CreateBookingAsync`:
```csharp
if (request.Passengers != null && request.Passengers.Count > 0)
{
    foreach (var paxRequest in request.Passengers)
    {
        // Parse dates and create Passenger entity
        var passenger = new Passenger { /* ... */ };
        booking.Passengers.Add(passenger);
    }
}
```

#### 7. BookingRepository Fixed
**File:** `Eiphorus_Airlines_Backend/Eiphorus.Infrastructure/Repositories/BookingRepository.cs`

Added `.Include(b => b.Passengers)` to:
- `GetByReferenceAsync`
- `GetByUserIdAsync`
- `GetAllWithDetailsAsync`

#### 8. AdminService Already Updated
**File:** `Eiphorus_Airlines_Backend/Eiphorus.Application/Services/AdminService.cs`

`GetBookingDetailAsync` already updated to:
1. Check for persisted passenger data first (`booking.Passengers`)
2. Fall back to user profile for owner passenger if no persisted data
3. Fall back to seat reservation name if neither available

### Frontend Changes

#### 1. validatePassengerForms Fixed
**File:** `Eiphorus_Airlines_Frontend/scripts/pages/check_out/check_out.js`

Fixed document field separation (lines ~3340-3375):
```javascript
// OLD (WRONG): Combined all document fields into single documentNumber
let docNumber;
if (isAzIdCard && subCode === "new")      docNumber = get(`pax_fin_${i}`);
else if (isAzIdCard && subCode === "old") docNumber = get(`pax_serial_${i}`);
else                                      docNumber = get(`pax_docNumber_${i}`);

// NEW (CORRECT): Separate fields based on document type/subtype
let documentNumber = null;
let documentSubtype = null;
let finCode = null;
let serialNumber = null;

if (isAzIdCard && subCode === "new") {
    documentSubtype = "new";
    finCode = get(`pax_fin_${i}`);
} else if (isAzIdCard && subCode === "old") {
    documentSubtype = "old";
    serialNumber = get(`pax_serial_${i}`);
} else {
    documentNumber = get(`pax_docNumber_${i}`);
}
```

Returns proper passenger object structure:
```javascript
passengerResults.push({
    passengerIndex: i,
    firstName, lastName, dateOfBirth, gender, nationality,
    documentType, documentSubtype, finCode, serialNumber, documentNumber,
    documentExpiryDate,
    phoneCountryCode, phonePrefix, phoneNumber,
    isMinor,
    seatCode
});
```

#### 2. createBooking Fixed
**File:** `Eiphorus_Airlines_Frontend/scripts/pages/check_out/check_out.js`

Added passengers to booking request (line ~3489):
```javascript
const bookingRequest = {
    // ... existing fields ...
    passengerExtras: booking.passengerExtrasPayload || [],
    passengers: booking.passengers_data || []  // ← ADDED
};
```

### Database Migration

**File:** `Eiphorus_Airlines_Backend/add_passengers_table.sql`

Creates `Passengers` table with all required fields and proper foreign key relationship to `Bookings` table with CASCADE delete.

## Document Type Business Rules

The system correctly handles three document scenarios:

### 1. Identity Card - New Generation (Azerbaijan)
- DocumentType = "id_card"
- DocumentSubtype = "new"
- **FinCode** = populated
- SerialNumber = NULL
- DocumentNumber = NULL

### 2. Identity Card - Old Generation (Azerbaijan)
- DocumentType = "id_card"
- DocumentSubtype = "old"
- FinCode = NULL
- **SerialNumber** = populated
- DocumentNumber = NULL

### 3. Passport
- DocumentType = "passport"
- DocumentSubtype = NULL
- FinCode = NULL
- SerialNumber = NULL
- **DocumentNumber** = populated

## Expected Result for BK-202640726

After migration is applied and system is restarted:

### Passenger 1 (Owner) - d dd
```
FirstName: d
LastName: dd
DateOfBirth: 01.01.2000
Gender: Female (Qadın)
Nationality: Azerbaijan (Azərbaycan)

DocumentType: Identity Card (Şəxsiyyət vəsiqəsi)
DocumentSubtype: Old Generation (Köhnə nəsil)
FinCode: — (not applicable)
SerialNumber: AA1234568
DocumentNumber: — (not applicable)
DocumentExpiryDate: 01.01.2050

PhoneCountryCode: +994
PhonePrefix: 50
PhoneNumber: 8252089
```

### Passenger 2 (Non-owner) - add dmdmxs
```
FirstName: add
LastName: dmdmxs
DateOfBirth: 08.17.2016
Gender: Male (Kişi)
Nationality: Azerbaijan (Azərbaycan)

DocumentType: Identity Card (Şəxsiyyət vəsiqəsi)
DocumentSubtype: New Generation (Yeni nəsil)
FinCode: 1654E7D
SerialNumber: — (not applicable)
DocumentNumber: — (not applicable)
DocumentExpiryDate: 01.01.2050

IsMinor: true
```

Plus existing seat/extras data remains unchanged.

## Migration Instructions

### 1. Apply Database Migration

```powershell
cd Eiphorus_Airlines_Backend
sqlcmd -S (localdb)\MSSQLLocalDB -d eiphorus_airlines -i add_passengers_table.sql
```

Or using SQL Server Management Studio:
1. Connect to `(localdb)\MSSQLLocalDB`
2. Select `eiphorus_airlines` database
3. Open `add_passengers_table.sql`
4. Execute

### 2. Verify Migration

```sql
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Passengers';
-- Should return: Passengers

SELECT COLUMN_NAME, DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Passengers';
-- Should show all passenger fields
```

### 3. Rebuild and Restart Backend

```powershell
dotnet build
dotnet run
```

### 4. Test with New Reservation

Create a NEW test reservation (BK-202640726 will remain with old structure unless you create a new booking).

The new reservation should:
1. Send complete passenger data from checkout
2. Backend persists all passenger fields
3. Admin API returns complete passenger information
4. Admin modal displays all fields correctly with "—" for non-applicable fields

### 5. Verify BK-202640726

Since BK-202640726 was created BEFORE this fix:
- It will NOT have Passenger records in database
- AdminService will fall back to User profile for owner passenger
- Non-owner passenger will still show only name from SeatReservation

To properly test, create a **NEW** reservation after applying the migration.

## Files Modified

### Backend
1. `Eiphorus.Domain/Entities/Passenger.cs` - NEW
2. `Eiphorus.Domain/Entities/Booking.cs` - MODIFIED (added Passengers navigation)
3. `Eiphorus.Infrastructure/Configurations/PassengerConfiguration.cs` - NEW
4. `Eiphorus.Infrastructure/Data/AppDbContext.cs` - MODIFIED (added Passengers DbSet)
5. `Eiphorus.Application/DTOs/Bookings/CreateBookingRequest.cs` - MODIFIED (added Passengers + PassengerInfoRequest)
6. `Eiphorus.Application/Services/BookingService.cs` - MODIFIED (added passenger persistence)
7. `Eiphorus.Infrastructure/Repositories/BookingRepository.cs` - MODIFIED (added Include Passengers)
8. `Eiphorus.Application/Services/AdminService.cs` - Already had passenger retrieval logic

### Frontend
1. `scripts/pages/check_out/check_out.js` - MODIFIED
   - Fixed `validatePassengerForms()` document field separation
   - Fixed `createBooking()` to include passengers array

### Database
1. `add_passengers_table.sql` - NEW migration script

## Testing Checklist

After migration:

- [ ] `dotnet build` succeeds with zero errors
- [ ] Create a new test booking with 2 passengers
- [ ] Verify checkout request contains both passengers' complete data (check browser console)
- [ ] Verify booking is created successfully
- [ ] Verify payment confirmation works
- [ ] Open Admin → Reservations → click new booking
- [ ] Verify Passenger 1 shows complete personal/document/contact info
- [ ] Verify Passenger 2 shows complete personal/document/contact info
- [ ] Verify document fields follow correct business rules (FIN for new gen ID, Serial for old gen ID)
- [ ] Verify "(Sahib)" marker appears on correct passenger dynamically
- [ ] Verify seat assignments are correct
- [ ] Verify baggage/meal/assistance extras are correct per passenger
- [ ] Verify non-applicable document fields show "—"
