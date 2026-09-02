# Bookings.FlightId Nullable Migration Guide

## Məqsəd

Admin tərəfindən `Cancelled` və ya `Completed` uçuşların hard delete edilməsi zamanı user reservation/booking history-ni qorumaq.

## Problem

Hazırda database-də:
```sql
Bookings.FlightId INT NOT NULL
```

EF Core entity-də isə:
```csharp
public int? FlightId { get; set; }  // nullable
```

Bu uyğunsuzluq səbəbindən Flight hard delete zamanı:
```
Cannot insert the value NULL into column 'FlightId'
```
xətası yaranır.

## Həll

`Bookings.FlightId`-i nullable etmək (INT NULL).

## Tədbir

### 1. SQL Migration-ı tətbiq et

SQL Server Management Studio və ya `sqlcmd` ilə:

```powershell
sqlcmd -S YOUR_SERVER -d Eiphorus_Airlines -i make_booking_flightid_nullable.sql
```

**VƏ YA** SQL Server Management Studio-da `make_booking_flightid_nullable.sql` faylını açıb icra et.

### 2. Migration-ın uğurla tətbiq edildiyini yoxla

SQL query:
```sql
SELECT 
    COLUMN_NAME, 
    IS_NULLABLE, 
    DATA_TYPE 
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'Bookings' 
  AND COLUMN_NAME = 'FlightId';
```

Gözlənilən nəticə:
```
COLUMN_NAME  IS_NULLABLE  DATA_TYPE
FlightId     YES          int
```

### 3. Backend-i restart et

Migration tətbiq edildikdən sonra backend application-ı restart edin.

## Flight Hard Delete Davranışı (migration-dan sonra)

### Silinən:
- `CabinPassengerReservations` (flight-specific temporary)
- `SeatHolds` (flight-specific temporary)
- `SeatReservations` (flight-specific operational)
- `Flight` record

### Qorunan:
- `Bookings` (FlightId → NULL, booking history saxlanır)
- `Passengers` (BookingId FK vasitəsilə)
- `PaymentTransactions` (BookingId FK vasitəsilə)
- `BookingExtras` (BookingId FK vasitəsilə)

## My Reservations-da Görünmə

Flight silindikdən sonra user My Reservations-da görsənməyə davam edir:

```
Booking.FlightId = NULL
Booking.Status = Cancelled / Completed
Booking.BookingReference = "BK-..."
Booking.DepartureDate = ...
Booking.PassengerCount = ...
Booking.GrandTotal = ...
PaymentTransactions = intact
```

Frontend Flight navigation-ı nullable handle edir:
```javascript
flight?.flightNumber || 'N/A'
flight?.route || 'Deleted Flight'
```

## Rollback (lazım olarsa)

Əgər migration-ı geri qaytarmaq lazım olarsa:

```sql
-- XƏBƏRDARLIQ: Yalnız heç bir NULL FlightId yoxdursa işləyir
ALTER TABLE [dbo].[Bookings] 
ALTER COLUMN [FlightId] INT NOT NULL;
```

## Test

1. Rezervasiyalı Cancelled uçuş yarat
2. Admin → Uçuşlar → Ləğv et
3. Admin → Uçuşlar → Sil
4. Yoxla: Flight silinib, amma Booking My Reservations-da görünür
