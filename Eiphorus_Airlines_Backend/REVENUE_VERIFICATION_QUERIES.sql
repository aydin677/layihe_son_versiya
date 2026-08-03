-- SQL Queries to Verify Revenue Calculation
-- Run these queries to verify the revenue calculation is working correctly

USE Eiphorus_Airlines;
GO

-- ══════════════════════════════════════════════════════════════════
-- 1. Check all PaymentTransactions with their types
-- ══════════════════════════════════════════════════════════════════
SELECT 
    Id,
    BookingId,
    TransactionType,
    CASE TransactionType
        WHEN 1 THEN 'Payment'
        WHEN 2 THEN 'Refund'
        ELSE 'Unknown'
    END AS TransactionTypeLabel,
    Status,
    CASE Status
        WHEN 0 THEN 'Pending'
        WHEN 1 THEN 'Succeeded'
        WHEN 2 THEN 'Failed'
        ELSE 'Unknown'
    END AS StatusLabel,
    AmountCents,
    AmountCents / 100.0 AS AmountUSD,
    Currency,
    PaymentIntentId,
    TransactionId,
    CreatedAt
FROM PaymentTransactions
ORDER BY CreatedAt DESC;

-- ══════════════════════════════════════════════════════════════════
-- 2. Revenue Calculation - Succeeded Payments
-- ══════════════════════════════════════════════════════════════════
SELECT 
    COUNT(*) AS SucceededPaymentCount,
    SUM(AmountCents) AS TotalPaymentCents,
    SUM(AmountCents) / 100.0 AS TotalPaymentUSD
FROM PaymentTransactions
WHERE Status = 1 -- Succeeded
  AND TransactionType = 1; -- Payment

-- ══════════════════════════════════════════════════════════════════
-- 3. Revenue Calculation - Succeeded Refunds
-- ══════════════════════════════════════════════════════════════════
SELECT 
    COUNT(*) AS SucceededRefundCount,
    SUM(AmountCents) AS TotalRefundCents,
    SUM(AmountCents) / 100.0 AS TotalRefundUSD
FROM PaymentTransactions
WHERE Status = 1 -- Succeeded
  AND TransactionType = 2; -- Refund

-- ══════════════════════════════════════════════════════════════════
-- 4. Net Revenue Calculation (What AdminService Returns)
-- ══════════════════════════════════════════════════════════════════
SELECT 
    (
        ISNULL((
            SELECT SUM(AmountCents) 
            FROM PaymentTransactions 
            WHERE Status = 1 AND TransactionType = 1
        ), 0) 
        - 
        ISNULL((
            SELECT SUM(AmountCents) 
            FROM PaymentTransactions 
            WHERE Status = 1 AND TransactionType = 2
        ), 0)
    ) / 100.0 AS NetRevenueUSD;

-- ══════════════════════════════════════════════════════════════════
-- 5. Transaction Summary by Type and Status
-- ══════════════════════════════════════════════════════════════════
SELECT 
    CASE TransactionType
        WHEN 1 THEN 'Payment'
        WHEN 2 THEN 'Refund'
        ELSE 'Unknown'
    END AS TransactionTypeLabel,
    CASE Status
        WHEN 0 THEN 'Pending'
        WHEN 1 THEN 'Succeeded'
        WHEN 2 THEN 'Failed'
        ELSE 'Unknown'
    END AS StatusLabel,
    COUNT(*) AS TransactionCount,
    SUM(AmountCents) AS TotalAmountCents,
    SUM(AmountCents) / 100.0 AS TotalAmountUSD
FROM PaymentTransactions
GROUP BY TransactionType, Status
ORDER BY TransactionType, Status;

-- ══════════════════════════════════════════════════════════════════
-- 6. Detailed Transaction History with Booking References
-- ══════════════════════════════════════════════════════════════════
SELECT 
    pt.Id,
    b.BookingReference,
    b.Status AS BookingStatus,
    CASE pt.TransactionType
        WHEN 1 THEN 'Payment'
        WHEN 2 THEN 'Refund'
        ELSE 'Unknown'
    END AS TransactionTypeLabel,
    CASE pt.Status
        WHEN 0 THEN 'Pending'
        WHEN 1 THEN 'Succeeded'
        WHEN 2 THEN 'Failed'
        ELSE 'Unknown'
    END AS StatusLabel,
    pt.AmountCents / 100.0 AS AmountUSD,
    pt.PaymentIntentId,
    pt.TransactionId,
    pt.CreatedAt,
    pt.UpdatedAt
FROM PaymentTransactions pt
INNER JOIN Bookings b ON pt.BookingId = b.Id
ORDER BY pt.CreatedAt DESC;

-- ══════════════════════════════════════════════════════════════════
-- 7. Check for any Pending or Failed Refunds (Should be none after fix)
-- ══════════════════════════════════════════════════════════════════
SELECT 
    pt.Id,
    b.BookingReference,
    CASE pt.Status
        WHEN 0 THEN 'Pending'
        WHEN 2 THEN 'Failed'
    END AS StatusLabel,
    pt.AmountCents / 100.0 AS AmountUSD,
    pt.PaymentIntentId,
    pt.CreatedAt
FROM PaymentTransactions pt
INNER JOIN Bookings b ON pt.BookingId = b.Id
WHERE pt.TransactionType = 2 -- Refund
  AND pt.Status IN (0, 2); -- Pending or Failed

-- ══════════════════════════════════════════════════════════════════
-- 8. Compare Old vs New Revenue Calculation
-- ══════════════════════════════════════════════════════════════════
SELECT 
    'Old Calculation (from Bookings)' AS CalculationMethod,
    SUM(GrandTotal) AS RevenueUSD
FROM Bookings
WHERE Status IN (1, 3) -- Confirmed or CheckedIn

UNION ALL

SELECT 
    'New Calculation (from Transactions)' AS CalculationMethod,
    (
        ISNULL((
            SELECT SUM(AmountCents) 
            FROM PaymentTransactions 
            WHERE Status = 1 AND TransactionType = 1
        ), 0) 
        - 
        ISNULL((
            SELECT SUM(AmountCents) 
            FROM PaymentTransactions 
            WHERE Status = 1 AND TransactionType = 2
        ), 0)
    ) / 100.0 AS RevenueUSD;

-- ══════════════════════════════════════════════════════════════════
-- Expected Results:
-- ══════════════════════════════════════════════════════════════════
-- Before any refunds:
--   - Old Calculation: Sum of confirmed/checked-in booking GrandTotal
--   - New Calculation: Same as old (all payments, no refunds)
--
-- After account deletion with refunds:
--   - Old Calculation: Still includes cancelled bookings (incorrect)
--   - New Calculation: Payments minus refunds (correct net revenue)
-- ══════════════════════════════════════════════════════════════════
