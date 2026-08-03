# Revenue Calculation Fix - Summary

## Issue
Admin Dashboard revenue calculation was incorrect:
1. Revenue was calculated from bookings, not payment transactions
2. Refunds were not accounted for in revenue calculation
3. Refund transactions were created with `Pending` status instead of `Succeeded`

## Solution

### 1. Updated AdminService Revenue Calculation

**Before:**
```csharp
// Calculate total revenue from confirmed and checked-in bookings
var totalRevenue = allBookings
    .Where(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn)
    .Sum(b => b.GrandTotal);
```

**After:**
```csharp
// Calculate net revenue from PaymentTransactions
// Net Revenue = Sum(Succeeded Payments) - Sum(Succeeded Refunds)
var allTransactions = await _paymentTransactionRepository.GetAllAsync(cancellationToken);

var succeededPayments = allTransactions
    .Where(t => t.Status == PaymentTransactionStatus.Succeeded && 
               t.TransactionType == PaymentTransactionType.Payment)
    .Sum(t => t.AmountCents);

var succeededRefunds = allTransactions
    .Where(t => t.Status == PaymentTransactionStatus.Succeeded && 
               t.TransactionType == PaymentTransactionType.Refund)
    .Sum(t => t.AmountCents);

// Convert from cents to dollars
var totalRevenue = (succeededPayments - succeededRefunds) / 100.0m;
```

**Changes:**
- ✅ Now uses PaymentTransactions instead of Bookings
- ✅ Only counts Succeeded transactions (ignores Pending/Failed)
- ✅ Calculates net revenue: Payments minus Refunds
- ✅ Works in cents (database storage) and converts to dollars for display

### 2. Updated AuthService Refund Creation

**Before:**
```csharp
var refundTransaction = new PaymentTransaction
{
    // ...
    TransactionId = null, // Will be set when actual refund is processed
    Status = Domain.Enums.PaymentTransactionStatus.Pending,
    CreatedAt = DateTime.UtcNow
};
```

**After:**
```csharp
var refundTransaction = new PaymentTransaction
{
    // ...
    TransactionId = $"txn_refund_{booking.BookingReference}_{DateTime.UtcNow:yyyyMMddHHmmss}",
    Status = Domain.Enums.PaymentTransactionStatus.Succeeded, // Mark as Succeeded immediately (no real gateway)
    CreatedAt = DateTime.UtcNow,
    UpdatedAt = DateTime.UtcNow
};
```

**Changes:**
- ✅ Refund transactions now created with `Status = Succeeded`
- ✅ TransactionId is generated immediately (not null)
- ✅ UpdatedAt is set to track when refund was processed
- ✅ Reflects that this project doesn't use a real payment gateway

### 3. Added IPaymentTransactionRepository Dependency

**AdminService constructor updated:**
```csharp
public AdminService(
    UserManager<AppUser> userManager,
    IBookingRepository bookingRepository,
    IFlightRepository flightRepository,
    IPaymentTransactionRepository paymentTransactionRepository) // NEW
{
    _userManager = userManager;
    _bookingRepository = bookingRepository;
    _flightRepository = flightRepository;
    _paymentTransactionRepository = paymentTransactionRepository; // NEW
}
```

## Revenue Formula

```
Net Revenue = Sum(Succeeded Payment Transactions) - Sum(Succeeded Refund Transactions)
```

Where:
- **Payment transactions** (TransactionType = 1): Positive revenue
- **Refund transactions** (TransactionType = 2): Negative revenue
- **Failed/Pending transactions**: Ignored (not counted in revenue)

## Files Modified

1. **Eiphorus.Application/Services/AdminService.cs**
   - Added `_paymentTransactionRepository` dependency
   - Replaced booking-based revenue calculation with transaction-based calculation
   - Implemented net revenue formula (payments - refunds)

2. **Eiphorus.Application/Services/AuthService.cs**
   - Updated refund transaction creation to use `Status = Succeeded`
   - Added `TransactionId` generation for refunds
   - Added `UpdatedAt` timestamp

## Testing Scenarios

### Scenario 1: No Refunds
- 2 succeeded payment transactions: $220.00
- 0 refund transactions
- **Expected Revenue**: $220.00

### Scenario 2: With Refunds
- 2 succeeded payment transactions: $220.00
- 1 succeeded refund transaction: $110.00
- **Expected Revenue**: $110.00 ($220 - $110)

### Scenario 3: Failed Transactions
- 2 succeeded payment transactions: $220.00
- 1 failed payment transaction: $50.00
- 1 succeeded refund transaction: $110.00
- **Expected Revenue**: $110.00 (failed transaction ignored)

### Scenario 4: Pending Refunds (Legacy)
- 2 succeeded payment transactions: $220.00
- 1 pending refund transaction: $110.00
- **Expected Revenue**: $220.00 (pending refund not counted)

## Implementation Status

✅ **Revenue Calculation**: Fixed to use PaymentTransactions with net formula
✅ **Refund Status**: New refunds created as Succeeded immediately
✅ **Dependency Injection**: IPaymentTransactionRepository already registered
✅ **Migration**: TransactionType column already added to database

## Notes

- This fix assumes the project does not integrate with a real payment gateway
- Refunds are processed instantly without gateway approval
- All existing payment transactions default to TransactionType = Payment (value 1)
- Revenue is calculated in real-time from the database on each dashboard load
- No caching is implemented (can be added later if performance becomes an issue)

## Date
Fix applied: 2026-07-24
