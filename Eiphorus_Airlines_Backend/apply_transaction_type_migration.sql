-- Add TransactionType column to PaymentTransactions table
-- with default value of 1 (Payment) for existing rows

USE Eiphorus_Airlines;
GO

-- Check if the column already exists
IF NOT EXISTS (
    SELECT 1 
    FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_NAME = 'PaymentTransactions' 
    AND COLUMN_NAME = 'TransactionType'
)
BEGIN
    -- Add the column with default value
    ALTER TABLE PaymentTransactions
    ADD TransactionType INT NOT NULL DEFAULT 1;
    
    PRINT 'TransactionType column added successfully with default value 1 (Payment)';
END
ELSE
BEGIN
    PRINT 'TransactionType column already exists';
END
GO
