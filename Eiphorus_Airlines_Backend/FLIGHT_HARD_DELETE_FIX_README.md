# Flight Hard Delete — Reservation History Qorunması

## Problem

Rezervasiyası olan `Cancelled` və ya `Completed` uçuşları admin hard delete etdikdə:

```
❌ SQL Error:
Cannot insert the value NULL into column 'FlightId',
table 'Eiphorus_Airlines.dbo.Bookings';
column does not allow nulls.
```

## Səbəb

**Database vs. Code uyğunsuzluğu:**

| Layer | FlightId Nullable? |
|-------|-------------------|
| EF Entity (`Booking.cs`) | ✅ `int? FlightId` |
| EF Configuration | ✅ `.IsRequired(false)` |
| **Database** | ❌ `INT NOT NULL` |

Database migration tətbiq edilməyib.

## Həll

### 1️⃣ SQL Migration tətbiq et

```powershell
# SQL Server-ə bağlan və migration-ı icra et
sqlcmd -S YOUR_SERVER_NAME -d Eiphorus_Airlines -i make_booking_flightid_nullable.sql
```

**VƏ YA**

SQL Server Management Studio-da `make_booking_flightid_nullable.sql` aç və icra et (F5).

### 2️⃣ Yoxla

```sql
SELECT COLUMN_NAME, IS_NULLABLE, DATA_TYPE 
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'Bookings' AND COLUMN_NAME = 'FlightId';
```

Gözlənilən:
```
FlightId  |  YES  |  int
```

### 3️⃣ Backend restart et

Migration tətbiq edildikdən sonra backend application-ı restart edin.

## Davranış (migration-dan sonra)

### Admin → Ləğv et (Soft Delete)

```
Scheduled Flight EA110
        ↓
  Admin: Ləğv et
        ↓
Flight.Status = Cancelled
Booking.Status = Cancelled
        ↓
User My Reservations:
"Uçuş ləğv edildi" ✅
```

### Admin → Sil (Hard Delete)

```
Cancelled/Completed Flight EA110
        ↓
  Admin: Sil (hard delete)
        ↓
DELETE: CabinPassengerReservations
DELETE: SeatHolds
DELETE: SeatReservations
UPDATE: Booking.FlightId = NULL
DELETE: Flight
        ↓
User My Reservations:
Booking qalır ✅
Flight məlumatı: "N/A" / "Deleted" ✅
Payment history qalır ✅
```

## Qorunan Məlumatlar

Flight hard delete ediləndə **silinməyən** user history:

- ✅ `Bookings` (FlightId=NULL)
- ✅ `Passengers`
- ✅ `PaymentTransactions`
- ✅ `BookingExtras`
- ✅ Booking reference (BK-...)
- ✅ Dates, prices, passenger count

## Silinən Məlumatlar

Flight hard delete zamanı silinən flight-specific operational data:

- ❌ `CabinPassengerReservations` (temporary session)
- ❌ `SeatHolds` (temporary session)
- ❌ `SeatReservations` (flight-specific)
- ❌ `Flight` record

## Frontend Uyğunluğu

`my_account.html` və `admin_panel.html` artıq nullable flight handle edir:

```javascript
// Flight məlumatları nullable
const flightNumber = booking.flight?.flightNumber || 'N/A';
const route = booking.flight?.route || 'Silindi';
const departureTime = booking.flight?.departureTime || '--:--';
```

## Test Ssenarisi

### Test 1: Rezervasiyasız Flight Delete

```
1. EA101 (Completed, rezervasiya yoxdur)
2. Admin → Sil
3. ✅ Flight silinir
4. ✅ HTTP 200 OK
```

### Test 2: Rezervasiyalı Flight Delete (migration-dan ƏVVƏL)

```
1. EA110 (Cancelled, BookingId=144)
2. Admin → Sil
3. ❌ SQL Error: FlightId cannot be NULL
4. ❌ HTTP 500
5. ❌ Transaction rollback
```

### Test 3: Rezervasiyalı Flight Delete (migration-dan SONRA)

```
1. EA110 (Cancelled, BookingId=144)
2. Admin → Sil
3. ✅ CabinPassengerReservations silindi
4. ✅ SeatHolds silindi
5. ✅ SeatReservations silindi
6. ✅ Booking.FlightId = NULL
7. ✅ Flight silindi
8. ✅ HTTP 200 OK
9. ✅ User My Reservations-da booking görünür
```

## Migration Rollback (lazım olarsa)

⚠️ **XƏBƏRDARLIQ:** Yalnız heç bir NULL FlightId yoxdursa işləyir!

```sql
ALTER TABLE [dbo].[Bookings] 
ALTER COLUMN [FlightId] INT NOT NULL;
```

## Əlaqəli Fayllar

- `make_booking_flightid_nullable.sql` — SQL migration
- `APPLY_BOOKING_FLIGHTID_NULLABLE_MIGRATION.md` — Detailed guide
- `FlightService.cs` → `HardDeleteFlightAsync()` — Backend implementation

## Qeydlər

- ✅ `Scheduled → Cancelled` (soft delete) əməliyyatı **dəyişməyib**
- ✅ User cancellation, refund, check-in məntiqləri **toxunulmayıb**
- ✅ Rezervasiyasız flight deletion **artıq işləyir**
- ✅ `InProgress` flight silinmə qaydası **dəyişməyib**
- ✅ Transaction rollback xəta zamanı işləyir
