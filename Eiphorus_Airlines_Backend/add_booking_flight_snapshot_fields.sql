-- Add flight snapshot fields to Bookings table
-- These fields preserve flight information even after the flight is hard deleted by admin

-- Check if columns already exist and add them if they don't
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'Bookings' AND COLUMN_NAME = 'FlightNumberSnapshot')
BEGIN
    PRINT 'Adding FlightNumberSnapshot column...';
    ALTER TABLE [dbo].[Bookings] 
    ADD [FlightNumberSnapshot] NVARCHAR(50) NULL;
    PRINT 'FlightNumberSnapshot added.';
END
ELSE
BEGIN
    PRINT 'FlightNumberSnapshot already exists.';
END

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'Bookings' AND COLUMN_NAME = 'DepartureAirportSnapshot')
BEGIN
    PRINT 'Adding DepartureAirportSnapshot column...';
    ALTER TABLE [dbo].[Bookings] 
    ADD [DepartureAirportSnapshot] NVARCHAR(10) NULL;
    PRINT 'DepartureAirportSnapshot added.';
END
ELSE
BEGIN
    PRINT 'DepartureAirportSnapshot already exists.';
END

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'Bookings' AND COLUMN_NAME = 'ArrivalAirportSnapshot')
BEGIN
    PRINT 'Adding ArrivalAirportSnapshot column...';
    ALTER TABLE [dbo].[Bookings] 
    ADD [ArrivalAirportSnapshot] NVARCHAR(10) NULL;
    PRINT 'ArrivalAirportSnapshot added.';
END
ELSE
BEGIN
    PRINT 'ArrivalAirportSnapshot already exists.';
END

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'Bookings' AND COLUMN_NAME = 'AircraftModelSnapshot')
BEGIN
    PRINT 'Adding AircraftModelSnapshot column...';
    ALTER TABLE [dbo].[Bookings] 
    ADD [AircraftModelSnapshot] NVARCHAR(100) NULL;
    PRINT 'AircraftModelSnapshot added.';
END
ELSE
BEGIN
    PRINT 'AircraftModelSnapshot already exists.';
END

-- Verify the changes
PRINT 'Verifying new columns...';
SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Bookings' 
  AND COLUMN_NAME IN ('FlightNumberSnapshot', 'DepartureAirportSnapshot', 'ArrivalAirportSnapshot', 'AircraftModelSnapshot')
ORDER BY COLUMN_NAME;

PRINT 'Migration completed successfully.';
