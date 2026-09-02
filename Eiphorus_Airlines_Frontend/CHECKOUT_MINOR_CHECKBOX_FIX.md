# Checkout JavaScript Error Fix

## Error Fixed

**ReferenceError: minorC is not defined**

Location: `check_out.js` line 3381 (within `validatePassengerForms()`)

## Root Cause

In the `validatePassengerForms()` function's passenger loop, the code attempted to access `minorCb?.checked` to determine if a passenger is a minor, but the `minorCb` variable was never declared within the loop scope.

### Code Context

**Line 3381 (incorrect):**
```javascript
isMinor: minorCb?.checked || false,  // ← minorCb is undefined!
```

The variable `minorCb` was used but never declared in the `validatePassengerForms()` function.

### Why This Happened

The `collectPassengerFormData()` function (line ~3257) correctly declares `minorCb`:
```javascript
const minorCb = document.getElementById(`paxMinor_${i}`);
```

However, when `validatePassengerForms()` was modified to add the `isMinor` field to passenger data, the corresponding `minorCb` declaration was not added to that function's loop.

## Solution Applied

Added the missing variable declaration at the beginning of the passenger loop in `validatePassengerForms()`.

### File Modified

**`scripts/pages/check_out/check_out.js`**

**Before (line ~3304-3306):**
```javascript
for (let i = 0; i < count; i++) {
    const get = id => (document.getElementById(id)?.value || "").trim();

    if (lockedPassengers.has(i)) {
```

**After (line ~3304-3307):**
```javascript
for (let i = 0; i < count; i++) {
    const get = id => (document.getElementById(id)?.value || "").trim();
    const minorCb = document.getElementById(`paxMinor_${i}`);  // ← ADDED

    if (lockedPassengers.has(i)) {
```

## How It Works

Each passenger form has a unique minor checkbox with ID: `paxMinor_${i}` where `i` is the 0-based passenger index.

The fix:
1. Gets the minor checkbox element for the current passenger: `document.getElementById(\`paxMinor_\${i}\`)`
2. Stores it in `minorCb` variable
3. Later in the loop (line 3381), accesses `minorCb?.checked` to determine if the checkbox is selected
4. Uses the optional chaining operator `?.` to safely handle null/undefined
5. Falls back to `false` if the checkbox doesn't exist or is unchecked

This maintains the per-passenger minor status logic:
- Passenger 1 minor checkbox → `isMinor` for Passenger 1
- Passenger 2 minor checkbox → `isMinor` for Passenger 2
- etc.

## Impact

### What This Fixes:
- ✅ `validatePassengerForms()` no longer throws ReferenceError
- ✅ Payment button click completes successfully
- ✅ Booking/payment request is sent to backend
- ✅ Minor passenger status is correctly captured per passenger

### What Remains Unchanged:
- ❌ Checkout UI (no visual changes)
- ❌ Validation logic (same validation rules)
- ❌ Document type handling (New Gen ID/Old Gen ID/Passport rules unchanged)
- ❌ Seat selection (unchanged)
- ❌ Passenger extras (baggage/meal/assistance unchanged)
- ❌ Payment flow (unchanged)
- ❌ Backend code (unchanged)

## Verification Steps

1. ✅ Navigate to checkout page
2. ✅ Select 2 passengers
3. ✅ Fill in Passenger 1 information (without minor checkbox)
4. ✅ Fill in Passenger 2 information
5. ✅ **Check the minor checkbox** for Passenger 2: "Bu sərnişin azyaşlıdır və ya hələ yetkinlik yaşına çatmayıb"
6. ✅ Click "Ödənişi təsdiqlə"
7. ✅ Confirm NO ReferenceError in browser console
8. ✅ Confirm `validatePassengerForms()` returns successfully
9. ✅ Confirm booking request is sent to backend
10. ✅ Confirm backend receives `isMinor: true` for Passenger 2, `isMinor: false` for Passenger 1

## Expected Passenger Data Structure

After the fix, `validatePassengerForms()` returns:

```javascript
[
  {
    passengerIndex: 0,
    firstName: "...",
    lastName: "...",
    // ... other fields
    isMinor: false  // ← Passenger 1's minor checkbox state
  },
  {
    passengerIndex: 1,
    firstName: "...",
    lastName: "...",
    // ... other fields
    isMinor: true   // ← Passenger 2's minor checkbox state
  }
]
```

Each passenger's `isMinor` value comes from their individual minor checkbox, maintaining the per-passenger validation structure.

## Files Changed

**Modified:**
1. `scripts/pages/check_out/check_out.js` - Added `minorCb` variable declaration (1 line added)

**Not Changed:**
- No HTML changes
- No CSS changes
- No backend changes
- No other JavaScript files changed

## Testing Note

The minor checkbox is located in each passenger's form card and labeled:
```
Bu sərnişin azyaşlıdır və ya hələ yetkinlik yaşına çatmayıb
```

The checkbox ID format is: `paxMinor_0`, `paxMinor_1`, etc. (0-indexed)

This fix ensures the JavaScript correctly reads each passenger's individual checkbox state.
