-- Add SeatExtraTotal column to Bookings table
IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_NAME = 'Bookings' AND COLUMN_NAME = 'SeatExtraTotal'
)
BEGIN
    ALTER TABLE [dbo].[Bookings]
        ADD [SeatExtraTotal] decimal(10,2) NOT NULL DEFAULT 0;
    PRINT 'SeatExtraTotal column added to Bookings.';
END
ELSE
    PRINT 'SeatExtraTotal already exists — skipping.';

-- Record migration
IF NOT EXISTS (
    SELECT 1 FROM [dbo].[__EFMigrationsHistory]
    WHERE [MigrationId] = '20260807000001_AddSeatExtraTotalToBooking'
)
BEGIN
    INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20260807000001_AddSeatExtraTotalToBooking', '8.0.11');
    PRINT 'Migration record inserted.';
END

SELECT 'SeatExtraTotal column' AS [Object],
    CASE WHEN EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                     WHERE TABLE_NAME='Bookings' AND COLUMN_NAME='SeatExtraTotal')
         THEN 'EXISTS' ELSE 'MISSING' END AS [Status];
