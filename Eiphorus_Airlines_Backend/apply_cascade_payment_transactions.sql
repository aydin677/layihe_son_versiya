-- Alter FK_PaymentTransactions_Bookings_BookingId from RESTRICT to CASCADE
-- This allows deleting a Booking to automatically delete its PaymentTransaction rows.

IF EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = 'FK_PaymentTransactions_Bookings_BookingId'
)
BEGIN
    ALTER TABLE [dbo].[PaymentTransactions]
        DROP CONSTRAINT [FK_PaymentTransactions_Bookings_BookingId];
    PRINT 'Dropped FK_PaymentTransactions_Bookings_BookingId';
END

ALTER TABLE [dbo].[PaymentTransactions]
    ADD CONSTRAINT [FK_PaymentTransactions_Bookings_BookingId]
    FOREIGN KEY ([BookingId])
    REFERENCES [dbo].[Bookings] ([Id])
    ON DELETE CASCADE;

PRINT 'Re-added FK_PaymentTransactions_Bookings_BookingId with CASCADE';

-- Record migration in EF history
IF NOT EXISTS (
    SELECT 1 FROM [dbo].[__EFMigrationsHistory]
    WHERE [MigrationId] = '20260808000001_CascadeDeletePaymentTransactions'
)
BEGIN
    INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20260808000001_CascadeDeletePaymentTransactions', '8.0.11');
    PRINT 'Migration record inserted.';
END

-- Verify
SELECT
    fk.name          AS FK_Name,
    fk.delete_referential_action_desc AS DeleteAction
FROM sys.foreign_keys fk
WHERE fk.name = 'FK_PaymentTransactions_Bookings_BookingId';
