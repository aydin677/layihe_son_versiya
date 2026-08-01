-- Step 1: Apply PaymentTransactions migration
-- Only runs if the table does not already exist

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES
               WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'PaymentTransactions')
BEGIN
    CREATE TABLE [dbo].[PaymentTransactions] (
        [Id]              INT IDENTITY(1,1)   NOT NULL,
        [BookingId]       INT                 NOT NULL,
        [PaymentIntentId] NVARCHAR(100)       NOT NULL,
        [TransactionId]   NVARCHAR(100)       NULL,
        [AmountCents]     BIGINT              NOT NULL,
        [Currency]        NVARCHAR(3)         NOT NULL,
        [Status]          INT                 NOT NULL,
        [FailureReason]   NVARCHAR(500)       NULL,
        [CreatedAt]       DATETIME2           NOT NULL,
        [UpdatedAt]       DATETIME2           NULL,

        CONSTRAINT [PK_PaymentTransactions]
            PRIMARY KEY CLUSTERED ([Id] ASC),

        CONSTRAINT [FK_PaymentTransactions_Bookings_BookingId]
            FOREIGN KEY ([BookingId])
            REFERENCES [dbo].[Bookings] ([Id])
            ON DELETE NO ACTION
    );

    -- Index for BookingId lookups
    CREATE NONCLUSTERED INDEX [IX_PaymentTransactions_BookingId]
        ON [dbo].[PaymentTransactions] ([BookingId] ASC);

    -- Unique index on PaymentIntentId for fast Stripe intent lookups
    CREATE UNIQUE NONCLUSTERED INDEX [IX_PaymentTransactions_PaymentIntentId]
        ON [dbo].[PaymentTransactions] ([PaymentIntentId] ASC);

    PRINT 'PaymentTransactions table created successfully.';
END
ELSE
BEGIN
    PRINT 'PaymentTransactions table already exists — skipping creation.';
END

-- Step 2: Record this migration in EF migration history
IF NOT EXISTS (
    SELECT 1 FROM [dbo].[__EFMigrationsHistory]
    WHERE [MigrationId] = '20260806000001_AddPaymentTransactions'
)
BEGIN
    INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20260806000001_AddPaymentTransactions', '8.0.11');
    PRINT 'Migration record inserted into __EFMigrationsHistory.';
END
ELSE
BEGIN
    PRINT 'Migration already recorded in __EFMigrationsHistory — skipping.';
END

-- Step 3: Verify
SELECT 'PaymentTransactions table' AS [Object], 'EXISTS' AS [Status]
WHERE EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES
              WHERE TABLE_NAME = 'PaymentTransactions')
UNION ALL
SELECT 'EF migration record', 'EXISTS'
WHERE EXISTS (SELECT 1 FROM [dbo].[__EFMigrationsHistory]
              WHERE [MigrationId] = '20260806000001_AddPaymentTransactions');
