-- Migration: Make Booking.FlightId nullable to support flight deletion
-- This allows cancelled bookings to persist after their flight is deleted

BEGIN TRANSACTION;

-- Step 1: Drop existing FK constraint
DECLARE @ConstraintName NVARCHAR(200);
SELECT @ConstraintName = name 
FROM sys.foreign_keys 
WHERE parent_object_id = OBJECT_ID('Bookings') 
  AND referenced_object_id = OBJECT_ID('Flights');

IF @ConstraintName IS NOT NULL
BEGIN
    DECLARE @SQL NVARCHAR(MAX) = 'ALTER TABLE Bookings DROP CONSTRAINT ' + QUOTENAME(@ConstraintName);
    EXEC sp_executesql @SQL;
    PRINT 'Dropped FK constraint: ' + @ConstraintName;
END

-- Step 2: Make FlightId column nullable
ALTER TABLE Bookings
ALTER COLUMN FlightId INT NULL;

PRINT 'Made Bookings.FlightId nullable';

-- Step 3: Recreate FK constraint with nullable FK
ALTER TABLE Bookings
ADD CONSTRAINT FK_Bookings_Flights_FlightId
FOREIGN KEY (FlightId) REFERENCES Flights(Id)
ON DELETE NO ACTION;

PRINT 'Recreated FK constraint with nullable FK';

COMMIT TRANSACTION;

PRINT 'Migration completed successfully';
