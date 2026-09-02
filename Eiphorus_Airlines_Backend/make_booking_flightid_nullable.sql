-- Make Bookings.FlightId nullable to preserve booking history after flight hard delete
-- This allows admin to delete completed/cancelled flights while preserving user reservation records

-- Step 1: Check if column is already nullable
IF EXISTS (
    SELECT 1 
    FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_SCHEMA = 'dbo' 
      AND TABLE_NAME = 'Bookings' 
      AND COLUMN_NAME = 'FlightId' 
      AND IS_NULLABLE = 'NO'
)
BEGIN
    PRINT 'Making Bookings.FlightId nullable...';
    
    -- Step 2: Alter column to nullable
    ALTER TABLE [dbo].[Bookings] 
    ALTER COLUMN [FlightId] INT NULL;
    
    PRINT 'Bookings.FlightId is now nullable.';
END
ELSE
BEGIN
    PRINT 'Bookings.FlightId is already nullable. No changes needed.';
END

-- Verify the change
SELECT 
    COLUMN_NAME, 
    IS_NULLABLE, 
    DATA_TYPE 
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_SCHEMA = 'dbo' 
  AND TABLE_NAME = 'Bookings' 
  AND COLUMN_NAME = 'FlightId';
