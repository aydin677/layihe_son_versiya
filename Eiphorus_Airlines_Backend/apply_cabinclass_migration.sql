SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

USE Eiphorus_Airlines;
GO

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_NAME = 'SeatHolds' AND COLUMN_NAME = 'CabinClass'
)
BEGIN
    ALTER TABLE SeatHolds
        ADD CabinClass nvarchar(50) NOT NULL DEFAULT 'Economy';
    PRINT 'CabinClass column added to SeatHolds.';
END
ELSE
    PRINT 'CabinClass column already exists.';
GO

IF NOT EXISTS (
    SELECT 1 FROM __EFMigrationsHistory
    WHERE MigrationId = '20260802000001_AddCabinClassToSeatHold'
)
BEGIN
    INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion)
    VALUES ('20260802000001_AddCabinClassToSeatHold', '8.0.11');
    PRINT 'Migration 20260802000001_AddCabinClassToSeatHold registered.';
END
GO
