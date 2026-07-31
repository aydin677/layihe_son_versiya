SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

USE Eiphorus_Airlines;
GO

-- ── Create CabinPassengerReservations table ──────────────────────────
IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.TABLES
    WHERE TABLE_NAME = 'CabinPassengerReservations'
)
BEGIN
    CREATE TABLE CabinPassengerReservations (
        Id             int            IDENTITY(1,1) NOT NULL,
        FlightId       int            NOT NULL,
        CabinClass     nvarchar(50)   NOT NULL,
        UserId         nvarchar(450)  NOT NULL,
        PassengerCount int            NOT NULL,
        CreatedAtUtc   datetime2      NOT NULL,
        ExpiresAtUtc   datetime2      NOT NULL,
        IsConfirmed    bit            NOT NULL DEFAULT 0,
        CONSTRAINT PK_CabinPassengerReservations PRIMARY KEY (Id),
        CONSTRAINT FK_CabinPassengerReservations_Flights_FlightId
            FOREIGN KEY (FlightId) REFERENCES Flights(Id)
            ON DELETE NO ACTION
    );
    PRINT 'Table CabinPassengerReservations created.';
END
ELSE
    PRINT 'Table CabinPassengerReservations already exists.';
GO

-- ── Composite index for expiry sweep + capacity sum ───────────────────
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_CabinPassengerReservations_FlightId_CabinClass_ExpiresAtUtc'
      AND object_id = OBJECT_ID('CabinPassengerReservations')
)
BEGIN
    CREATE INDEX IX_CabinPassengerReservations_FlightId_CabinClass_ExpiresAtUtc
        ON CabinPassengerReservations (FlightId, CabinClass, ExpiresAtUtc);
    PRINT 'Composite index created.';
END
GO

-- ── Filtered unique index: one active reservation per user per flight+cabin ─
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_CabinPassengerReservations_Active'
      AND object_id = OBJECT_ID('CabinPassengerReservations')
)
BEGIN
    CREATE UNIQUE INDEX IX_CabinPassengerReservations_Active
        ON CabinPassengerReservations (FlightId, CabinClass, UserId)
        WHERE IsConfirmed = 0;
    PRINT 'Unique filtered index IX_CabinPassengerReservations_Active created.';
END
GO

-- ── Register migration in EF history ─────────────────────────────────
IF NOT EXISTS (
    SELECT 1 FROM __EFMigrationsHistory
    WHERE MigrationId = '20260803000001_AddCabinPassengerReservation'
)
BEGIN
    INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion)
    VALUES ('20260803000001_AddCabinPassengerReservation', '8.0.11');
    PRINT 'Migration 20260803000001_AddCabinPassengerReservation registered.';
END
GO
