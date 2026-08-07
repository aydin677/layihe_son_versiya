-- Migration: AddReservationPolicyToBooking
-- Adds policy snapshot fields to Bookings table

-- Check if columns already exist before adding them
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'PolicyRefundOver7Days')
BEGIN
    ALTER TABLE [dbo].[Bookings] ADD [PolicyRefundOver7Days] int NULL;
    PRINT 'Added PolicyRefundOver7Days column';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'PolicyRefund24hTo7d')
BEGIN
    ALTER TABLE [dbo].[Bookings] ADD [PolicyRefund24hTo7d] int NULL;
    PRINT 'Added PolicyRefund24hTo7d column';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'PolicyRefund3hTo24h')
BEGIN
    ALTER TABLE [dbo].[Bookings] ADD [PolicyRefund3hTo24h] int NULL;
    PRINT 'Added PolicyRefund3hTo24h column';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'PolicyAllowCancellationUnder3h')
BEGIN
    ALTER TABLE [dbo].[Bookings] ADD [PolicyAllowCancellationUnder3h] bit NULL;
    PRINT 'Added PolicyAllowCancellationUnder3h column';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'PolicyAllowCancellationAfterCheckin')
BEGIN
    ALTER TABLE [dbo].[Bookings] ADD [PolicyAllowCancellationAfterCheckin] bit NULL;
    PRINT 'Added PolicyAllowCancellationAfterCheckin column';
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'PolicyAcceptedAt')
BEGIN
    ALTER TABLE [dbo].[Bookings] ADD [PolicyAcceptedAt] datetime2 NULL;
    PRINT 'Added PolicyAcceptedAt column';
END

-- Insert migration history record if not exists
IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = '20260807174315_AddReservationPolicyToBooking')
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20260807174315_AddReservationPolicyToBooking', '8.0.11');
    PRINT 'Migration history record added';
END

PRINT 'Migration completed successfully!';
