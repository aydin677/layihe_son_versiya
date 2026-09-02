-- Migration: Add Passengers table for storing complete passenger information
-- Purpose: Store all passenger personal, document, and contact information
-- Date: 2024

-- Create Passengers table
CREATE TABLE [dbo].[Passengers] (
    [Id] INT IDENTITY(1,1) NOT NULL,
    [BookingId] INT NOT NULL,
    [PassengerIndex] INT NOT NULL,
    
    -- Personal Information
    [FirstName] NVARCHAR(100) NOT NULL,
    [LastName] NVARCHAR(100) NOT NULL,
    [DateOfBirth] DATE NULL,
    [Gender] NVARCHAR(20) NULL,
    [Nationality] NVARCHAR(100) NULL,
    
    -- Document Information
    [DocumentType] NVARCHAR(50) NULL,
    [DocumentSubtype] NVARCHAR(50) NULL,
    [FinCode] NVARCHAR(50) NULL,
    [SerialNumber] NVARCHAR(50) NULL,
    [DocumentNumber] NVARCHAR(100) NULL,
    [DocumentExpiryDate] DATE NULL,
    
    -- Contact Information
    [PhoneCountryCode] NVARCHAR(10) NULL,
    [PhonePrefix] NVARCHAR(10) NULL,
    [PhoneNumber] NVARCHAR(50) NULL,
    
    -- Status
    [IsMinor] BIT NOT NULL DEFAULT 0,
    
    -- Audit
    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 NULL,
    
    CONSTRAINT [PK_Passengers] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Passengers_Bookings] FOREIGN KEY ([BookingId])
        REFERENCES [dbo].[Bookings] ([Id])
        ON DELETE CASCADE
);

-- Create indexes for efficient queries
CREATE INDEX [IX_Passengers_BookingId] ON [dbo].[Passengers] ([BookingId]);
CREATE INDEX [IX_Passengers_BookingId_PassengerIndex] ON [dbo].[Passengers] ([BookingId], [PassengerIndex]);

PRINT 'Passengers table created successfully';
