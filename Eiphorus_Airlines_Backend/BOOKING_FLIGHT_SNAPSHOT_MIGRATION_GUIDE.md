# Booking Flight Snapshot Fields Migration

## Məqsəd

Admin tərəfindən Flight hard delete edildikdən sonra user reservation history-də uçuş məlumatlarının (Flight Number, Route, Aircraft) göstərilməsini təmin etmək.

## Problem (əvvəl)

```
Admin → Flight hard delete
        ↓
Booking.FlightId = NULL
        ↓
My Reservations:
Uçuş: —
Marşrut: — → —
Təyyarə: —
```

## Həll (indi)

Booking yaradıldığı anda flight məlumatlarının snapshot-u Booking entity-də saxlanır:

- `FlightNumberSnapshot` (e.g. "EA110")
- `DepartureAirportSnapshot` (e.g. "GYD")
- `ArrivalAirportSnapshot` (e.g. "IST")
- `AircraftModelSnapshot` (e.g. "Airbus A350-900")

## Migration Tətbiqi

### 1️⃣ SQL Migration

```powershell
sqlcmd -S YOUR_SERVER -d Eiphorus_Airlines -i add_booking_flight_snapshot_fields.sql
```

**VƏ YA** SQL Server Management Studio-da `add_booking_flight_snapshot_fields.sql` açıb icra et.

### 2️⃣ Verify

```sql
SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Bookings' 
  AND COLUMN_NAME LIKE '%Snapshot'
ORDER BY COLUMN_NAME;
```

Gözlənilən nəticə:
```
COLUMN_NAME                  DATA_TYPE  CHAR_MAX_LEN  IS_NULLABLE
AircraftModelSnapshot        nvarchar   100           YES
ArrivalAirportSnapshot       nvarchar   10            YES
DepartureAirportSnapshot     nvarchar   10            YES
FlightNumberSnapshot         nvarchar   50            YES
```

### 3️⃣ Backend restart

Migration tətbiq edildikdən sonra backend-i restart et.

## Davranış

### Yeni Booking Yaradıldıqda

```csharp
var booking = new Booking {
    FlightId = flight.Id,
    // ── Flight snapshot (immutable) ────
    FlightNumberSnapshot = flight.FlightNumber,       // "EA110"
    DepartureAirportSnapshot = flight.DepartureAirport?.Code,  // "GYD"
    ArrivalAirportSnapshot = flight.ArrivalAirport?.Code,      // "IST"
    AircraftModelSnapshot = flight.Aircraft?.Model,    // "Airbus A350-900"
    // ...
};
```

### Flight Mövcuddursa (normal flow)

```
BookingResponse:
  FlightNumber = flight.FlightNumber  // Active Flight-dan
  From = flight.DepartureAirport.CityEn
  To = flight.ArrivalAirport.CityEn
  Aircraft = flight.Aircraft.Model
```

### Flight Silinibsə (snapshot fallback)

```
BookingResponse:
  FlightNumber = booking.FlightNumberSnapshot  // "EA110"
  From = booking.DepartureAirportSnapshot      // "GYD"
  To = booking.ArrivalAirportSnapshot          // "IST"
  Aircraft = booking.AircraftModelSnapshot     // "Airbus A350-900"
```

## Mövcud Booking-lərə Təsir

⚠️ Migration tətbiq edilənə qədər yaradılmış booking-lərdə snapshot field-ləri `NULL` olacaq.

Flight hələ mövcuddursa — problem yoxdur (Flight navigation istifadə edilir).

Flight silinibsə — snapshot yoxdur, `—` görünəcək.

**Həll:** Mövcud active booking-lər üçün snapshot populate script (lazım olarsa):

```sql
-- Populate snapshots for existing bookings where Flight still exists
UPDATE B
SET 
    B.FlightNumberSnapshot = F.FlightNumber,
    B.DepartureAirportSnapshot = F.RouteFrom,
    B.ArrivalAirportSnapshot = F.RouteTo,
    B.AircraftModelSnapshot = A.Model
FROM Bookings B
INNER JOIN Flights F ON B.FlightId = F.Id
LEFT JOIN Aircrafts A ON F.AircraftId = A.Id
WHERE B.FlightNumberSnapshot IS NULL
  AND B.FlightId IS NOT NULL;
```

## UI Görünmə

### My Reservations (flight silindikdən sonra)

```
Booking BK-202679267
━━━━━━━━━━━━━━━━━━━━━━━━
Uçuş: EA110 ✅
Marşrut: GYD → IST ✅
Tarix: 28.08.2026
Təyyarə: Airbus A350-900 ✅
Status: Ləğv edilib
```

### Admin Reservation Details (flight silindikdən sonra)

```
Reservation: BK-202679267
Flight: EA110 ✅
Route: GYD → IST ✅
Aircraft: Airbus A350-900 ✅
Status: Cancelled
```

## Test

### Yeni Booking (migration-dan sonra)

```
1. Flight EA115 (active) yaradılır
2. User booking edir
3. ✅ Booking.FlightNumberSnapshot = "EA115"
4. ✅ Booking.DepartureAirportSnapshot = "GYD"
5. ✅ Booking.ArrivalAirportSnapshot = "IST"
6. ✅ Booking.AircraftModelSnapshot = "Boeing 737-800"
```

### Flight Delete (snapshot test)

```
1. Admin → Flight EA115 → Sil (hard delete)
2. ✅ Flight silinir
3. ✅ Booking.FlightId = NULL
4. ✅ My Reservations açılır
5. ✅ Flight Number: EA115 (snapshot-dan)
6. ✅ Route: GYD → IST (snapshot-dan)
7. ✅ Aircraft: Boeing 737-800 (snapshot-dan)
```

## Əlaqəli Fayllar

- `add_booking_flight_snapshot_fields.sql` — Migration SQL
- `Booking.cs` — Entity snapshot field-ləri
- `BookingService.cs` — CreateBookingAsync (snapshot populate), BuildResponse (snapshot fallback)

## Rollback (lazım olarsa)

⚠️ **Data itkisi:** Snapshot məlumatları silinəcək!

```sql
ALTER TABLE [dbo].[Bookings] DROP COLUMN [FlightNumberSnapshot];
ALTER TABLE [dbo].[Bookings] DROP COLUMN [DepartureAirportSnapshot];
ALTER TABLE [dbo].[Bookings] DROP COLUMN [ArrivalAirportSnapshot];
ALTER TABLE [dbo].[Bookings] DROP COLUMN [AircraftModelSnapshot];
```

## Qeydlər

- ✅ Snapshot field-ləri **immutable** (booking yaradıldıqdan sonra dəyişməz)
- ✅ Flight mövcuddursa navigation istifadə edilir (real-time məlumat)
- ✅ Flight silinibsə snapshot fallback işləyir (tarixi məlumat)
- ✅ Mövcud booking-lərdə snapshot NULL ola bilər (Flight hələ mövcuddursa problem yoxdur)
- ✅ Hard delete transaction rollback işləyir
