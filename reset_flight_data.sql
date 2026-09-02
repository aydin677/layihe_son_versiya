-- Reset Flight and Reservation Test Data
-- This script deletes all flights and reservations while preserving users, airports, aircraft, and other master data

USE Eiphorus_Airlines;
GO

-- Disable foreign key constraints temporarily for easier deletion
-- (We'll delete in proper order anyway, but this ensures no issues)

PRINT 'Starting data cleanup...';

-- Step 1: Delete BookingExtras (depends on Bookings)
PRINT 'Deleting BookingExtras...';
DELETE FROM BookingExtras;
PRINT CONCAT('Deleted ', @@ROWCOUNT, ' BookingExtras records.');

-- Step 2: Delete BookingSeats (depends on Bookings)
PRINT 'Deleting BookingSeats...';
DELETE FROM BookingSeats;
PRINT CONCAT('Deleted ', @@ROWCOUNT, ' BookingSeats records.');

-- Step 3: Delete Bookings/Reservations (depends on Flights and Users)
PRINT 'Deleting Bookings...';
DELETE FROM Bookings;
PRINT CONCAT('Deleted ', @@ROWCOUNT, ' Bookings records.');

-- Step 4: Delete Flights
PRINT 'Deleting Flights...';
DELETE FROM Flights;
PRINT CONCAT('Deleted ', @@ROWCOUNT, ' Flights records.');

-- Verify counts
PRINT '';
PRINT '=== Verification ===';
SELECT COUNT(*) AS FlightsCount FROM Flights;
SELECT COUNT(*) AS BookingsCount FROM Bookings;
SELECT COUNT(*) AS BookingSeatsCount FROM BookingSeats;
SELECT COUNT(*) AS BookingExtrasCount FROM BookingExtras;
SELECT COUNT(*) AS UsersCount FROM AspNetUsers;
SELECT COUNT(*) AS AirportsCount FROM Airports;
SELECT COUNT(*) AS AircraftsCount FROM Aircrafts;
SELECT COUNT(*) AS AircraftCabinsCount FROM AircraftCabins;

PRINT '';
PRINT 'Cleanup completed successfully!';
GO
