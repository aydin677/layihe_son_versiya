SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

USE Eiphorus_Airlines;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_SeatHolds_FlightId_SeatId_Active'
      AND object_id = OBJECT_ID('SeatHolds')
)
BEGIN
    CREATE UNIQUE INDEX IX_SeatHolds_FlightId_SeatId_Active
    ON SeatHolds (FlightId, SeatId)
    WHERE IsConfirmed = 0;
    PRINT 'Index IX_SeatHolds_FlightId_SeatId_Active created.';
END
ELSE
    PRINT 'Index IX_SeatHolds_FlightId_SeatId_Active already exists.';
GO

IF NOT EXISTS (
    SELECT 1 FROM __EFMigrationsHistory
    WHERE MigrationId = '20260801000001_AddSeatHoldUniqueConstraint'
)
BEGIN
    INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion)
    VALUES ('20260801000001_AddSeatHoldUniqueConstraint', '8.0.11');
    PRINT 'Migration registered.';
END
GO
