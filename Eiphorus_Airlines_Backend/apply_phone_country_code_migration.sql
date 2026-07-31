-- Migration: AddPhoneCountryCodeToAppUser
-- Adds PhoneCountryCode column to AspNetUsers and records the migration.

SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_NAME = 'AspNetUsers' AND COLUMN_NAME = 'PhoneCountryCode'
)
BEGIN
    ALTER TABLE [AspNetUsers]
    ADD [PhoneCountryCode] nvarchar(5) NOT NULL DEFAULT '';

    PRINT 'Column PhoneCountryCode added to AspNetUsers.';
END
ELSE
BEGIN
    PRINT 'Column PhoneCountryCode already exists — skipping ALTER.';
END

IF NOT EXISTS (
    SELECT 1 FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = '20260804000001_AddPhoneCountryCodeToAppUser'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20260804000001_AddPhoneCountryCodeToAppUser', '9.0.0');

    PRINT 'Migration history record inserted.';
END
