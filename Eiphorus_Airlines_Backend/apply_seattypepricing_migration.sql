-- Apply AddSeatTypePricing migration manually
-- Migration: 20260810135940_AddSeatTypePricing
-- Database: Eiphorus_Airlines on .\SQLEXPRESS

USE [Eiphorus_Airlines];
GO

-- Check if table already exists
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[SeatTypePricings]') AND type in (N'U'))
BEGIN
    PRINT 'Creating SeatTypePricings table...'
    
    -- Create SeatTypePricings table
    CREATE TABLE [dbo].[SeatTypePricings] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [SeatType] INT NOT NULL,
        [Price] DECIMAL(10,2) NOT NULL,
        [Currency] NVARCHAR(3) NOT NULL DEFAULT 'USD',
        [UpdatedAt] DATETIME2 NOT NULL,
        CONSTRAINT [PK_SeatTypePricings] PRIMARY KEY ([Id])
    );
    
    -- Create unique index on SeatType
    CREATE UNIQUE INDEX [IX_SeatTypePricings_SeatType] 
    ON [dbo].[SeatTypePricings] ([SeatType]);
    
    -- Insert seed data
    -- SeatType: 1=Window, 2=Aisle, 3=Middle
    SET IDENTITY_INSERT [dbo].[SeatTypePricings] ON;
    
    INSERT INTO [dbo].[SeatTypePricings] ([Id], [Currency], [Price], [SeatType], [UpdatedAt])
    VALUES 
        (1, 'USD', 15.00, 1, '2024-01-01T00:00:00'),  -- Window: $15
        (2, 'USD', 0.00, 3, '2024-01-01T00:00:00'),   -- Middle: $0 (Free)
        (3, 'USD', 10.00, 2, '2024-01-01T00:00:00');  -- Aisle: $10
    
    SET IDENTITY_INSERT [dbo].[SeatTypePricings] OFF;
    
    PRINT 'SeatTypePricings table created successfully with seed data.'
    
    -- Add migration history record
    IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20260810135940_AddSeatTypePricing')
    BEGIN
        INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
        VALUES (N'20260810135940_AddSeatTypePricing', N'8.0.0');
        PRINT 'Migration record added to __EFMigrationsHistory.'
    END
END
ELSE
BEGIN
    PRINT 'SeatTypePricings table already exists. Skipping creation.'
END

-- Verify data
PRINT 'Current SeatTypePricings data:'
SELECT 
    Id,
    SeatType,
    CASE SeatType
        WHEN 1 THEN 'Window'
        WHEN 2 THEN 'Aisle'
        WHEN 3 THEN 'Middle'
        ELSE 'Unknown'
    END AS SeatTypeName,
    Price,
    Currency,
    UpdatedAt
FROM [dbo].[SeatTypePricings]
ORDER BY SeatType;
GO
