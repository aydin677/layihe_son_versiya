-- Migration: Make Booking.UserId nullable to allow user deletion while preserving checked-in bookings
-- This allows DELETE /api/auth/delete-account to work correctly

BEGIN TRANSACTION;

-- Step 1: Drop the foreign key constraint
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Bookings_AspNetUsers_UserId')
BEGIN
    ALTER TABLE [Bookings] DROP CONSTRAINT [FK_Bookings_AspNetUsers_UserId];
    PRINT 'Dropped FK_Bookings_AspNetUsers_UserId';
END

-- Step 2: Make UserId column nullable
ALTER TABLE [Bookings] ALTER COLUMN [UserId] nvarchar(450) NULL;
PRINT 'Made Bookings.UserId nullable';

-- Step 3: Re-create foreign key constraint with ON DELETE SET NULL
ALTER TABLE [Bookings] 
ADD CONSTRAINT [FK_Bookings_AspNetUsers_UserId] 
FOREIGN KEY ([UserId]) 
REFERENCES [AspNetUsers] ([Id])
ON DELETE SET NULL;
PRINT 'Re-created FK_Bookings_AspNetUsers_UserId with ON DELETE SET NULL';

COMMIT TRANSACTION;

PRINT 'Migration completed successfully';
GO
