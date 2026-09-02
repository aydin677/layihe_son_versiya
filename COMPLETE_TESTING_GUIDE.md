# Complete Testing Guide: Seats & Extras Pricing System

## Prerequisites

### 1. Run Database Migration
```powershell
cd Eiphorus_Airlines_Backend
.\run_migration.ps1
```

Or manually:
```powershell
dotnet ef migrations add AddSeatTypePricing --project Eiphorus.Infrastructure --startup-project .
dotnet ef database update --project Eiphorus.Infrastructure --startup-project .
```

### 2. Build and Start Backend
```powershell
cd Eiphorus_Airlines_Backend
dotnet build Eiphorus_Airlines.csproj
dotnet run --project Eiphorus_Airlines.csproj
```

Backend should start on: http://localhost:5123

### 3. Start Frontend
Open `Eiphorus_Airlines_Frontend/index.html` or use Live Server

---

## Test Suite

### Part 1: Admin Panel - Seats Pricing

#### Test 1.1: Navigate to Seats Page
1. Login as admin
2. Navigate to Admin Panel
3. Click "Oturacaqlar / Seats" in sidebar (between Airports and Reports)
4. **Expected:** Seats pricing page loads
5. **Expected:** Current prices displayed:
   - Window: $15.00
   - Middle: $0.00
   - Aisle: $10.00
6. **Expected:** Currency shows "USD" (read-only)

#### Test 1.2: Update Window Seat Price
1. Change Window price from $15.00 to $20.00
2. Click "Save Changes"
3. **Expected:** Green success message appears
4. **Expected:** No alert() popup
5. Refresh page (F5)
6. **Expected:** Window price still shows $20.00

#### Test 1.3: Set Middle Seat to Free
1. Current Middle price: $0.00
2. Change to $5.00
3. Click "Save Changes"
4. **Expected:** Price updates to $5.00
5. Click "Pulsuz / Free" button next to Middle
6. **Expected:** Input changes to $0.00
7. Click "Save Changes"
8. **Expected:** Success message
9. Refresh page
10. **Expected:** Middle shows $0.00

#### Test 1.4: Update Aisle Seat Price
1. Change Aisle from $10.00 to $12.00
2. Click "Save Changes"
3. **Expected:** Success message
4. **Expected:** Price persists after refresh

#### Test 1.5: Language Switching - Seats
1. Switch language to AZ
2. **Expected:** "Oturacaqlar" title
3. **Expected:** "Pulsuz" button text
4. **Expected:** "Dəyişiklikləri Saxla" save button
5. Switch to EN
6. **Expected:** "Seats" title
7. **Expected:** "Free" button text
8. **Expected:** "Save Changes" button
9. Switch to RU
10. **Expected:** "Места" title
11. **Expected:** "Бесплатно" button text
12. **Expected:** "Сохранить изменения" button

---

### Part 2: Admin Panel - Extras Pricing

#### Test 2.1: Navigate to Extras Page
1. In Admin Panel, click "Əlavələr / Extras" in sidebar
2. **Expected:** Extras pricing page loads
3. **Expected:** All extras displayed with current prices
4. **Expected:** Categories shown (Baggage/Meal/Assistance)
5. **Expected:** Currency shows "USD" (read-only)

#### Test 2.2: Update Baggage Price
1. Find "20 kg Baggage" (or similar)
2. Current price: $25.00 (or seed value)
3. Change to $30.00
4. Click "Save All Changes"
5. **Expected:** Green success message
6. Refresh page
7. **Expected:** New price $30.00 persists

#### Test 2.3: Set Assistance to Free
1. Find "Wheelchair Assistance" (or similar)
2. Click "Pulsuz / Free" button
3. **Expected:** Input changes to $0.00
4. Click "Save All Changes"
5. **Expected:** Success message
6. Refresh page
7. **Expected:** Price shows $0.00

#### Test 2.4: Update Multiple Extras
1. Change 3 different extras prices
2. Click "Save All Changes"
3. **Expected:** All prices update
4. **Expected:** Single success message (not 3 separate)
5. Refresh page
6. **Expected:** All changes persisted

#### Test 2.5: Language Switching - Extras
1. Switch to AZ
2. **Expected:** "Əlavələr" title
3. **Expected:** "Pulsuz" buttons
4. **Expected:** Category names localized
5. Switch to EN
6. **Expected:** "Extras" title
7. **Expected:** "Free" buttons
8. Switch to RU
9. **Expected:** "Дополнения" title
10. **Expected:** "Бесплатно" buttons

---

### Part 3: Customer Booking - Seat Selection

#### Test 3.1: Verify Dynamic Pricing Loads
1. Logout from admin
2. Start a flight search
3. Select a flight with Economy class
4. Proceed to Seat Selection
5. Open browser console (F12)
6. **Expected:** See log: "[SeatSelection] Seat type pricing loaded: {window: 20, aisle: 12, middle: 0}"
7. **Expected:** Prices match admin settings

#### Test 3.2: Select Window Seat
1. Click on a Window seat (e.g., 1A)
2. **Expected:** Seat turns blue (selected)
3. **Expected:** Price summary updates
4. **Expected:** Seat price shows $20.00 (if set to $20 in admin)
5. Click "Continue"
6. **Expected:** Proceeds to Extras

#### Test 3.3: Select Middle Seat (Free)
1. Back to Seat Selection
2. Deselect previous seat
3. Click on a Middle seat (e.g., 2B)
4. **Expected:** Seat price shows $0.00
5. **Expected:** Total doesn't increase
6. Click "Continue"

#### Test 3.4: Select Multiple Seats
1. Back to Seat Selection
2. For 2 passengers:
   - Select Window seat (1A) = $20
   - Select Aisle seat (2C) = $12
3. **Expected:** Seat price shows $32.00 ($20 + $12)
4. Click "Continue"

#### Test 3.5: Free Display Localization
1. Switch language to AZ
2. Select Middle seat ($0)
3. **Expected:** Price shows "Pulsuz" or $0
4. Switch to RU
5. **Expected:** Shows "Бесплатно" or $0
6. Switch to EN
7. **Expected:** Shows "Free" or $0

---

### Part 4: Customer Booking - Extras

#### Test 4.1: Verify Extras Load from API
1. On Extras page
2. **Expected:** All extras displayed (same as admin panel)
3. **Expected:** Prices match admin settings
4. **Expected:** Free options ($0) display correctly

#### Test 4.2: Select Paid Extras
1. Select "20 kg Baggage" ($30 if updated)
2. Select "Vegetarian Meal" ($15 or current price)
3. **Expected:** Total updates correctly
4. Click "Continue to Checkout"

#### Test 4.3: Select Free Extras
1. Back to Extras
2. Select "Wheelchair Assistance" ($0 if set to free)
3. **Expected:** Total doesn't increase
4. **Expected:** Extra is still shown as selected
5. Click "Continue to Checkout"

---

### Part 5: Checkout Display

#### Test 5.1: Verify Price Breakdown
1. On Checkout page
2. **Expected:** Flight price displayed
3. **Expected:** Seat surcharge displayed ($32 from test 3.4)
4. **Expected:** Extras total displayed ($30 + $15 = $45 from test 4.2)
5. **Expected:** Grand total = Flight + Seats + Extras
6. **Expected:** All prices in USD

#### Test 5.2: Verify Free Items Display
1. If free extras selected
2. **Expected:** Free extras appear in summary
3. **Expected:** Don't add to total
4. **Expected:** Still visible in passenger details

#### Test 5.3: Currency Display
1. **Expected:** All prices show with $ symbol
2. **Expected:** Two decimal places (e.g., $32.00)
3. **Expected:** USD currency label

---

### Part 6: Backend Validation

#### Test 6.1: Normal Booking (Prices Match)
1. Complete booking with:
   - 1 Window seat ($20)
   - 1 Baggage ($30)
2. Click "Complete Booking"
3. Check backend logs (console where `dotnet run` is running)
4. **Expected:** Log shows:
   ```
   [Booking] Seat price validation - Frontend sent: 20, Backend calculated: 20
   ```
5. **Expected:** Booking created successfully
6. **Expected:** Payment charged correct total

#### Test 6.2: Price Change During Booking
**Setup:**
1. Customer A: Select Window seat ($20)
2. Customer A: Don't complete booking yet
3. **Admin: Change Window price to $30**
4. Customer A: Now click "Complete Booking"

**Expected Backend Behavior:**
1. Backend log shows:
   ```
   [Booking] Seat price validation - Frontend sent: 20, Backend calculated: 30
   ```
2. Booking saves with SeatExtraTotal = $30 (NEW price)
3. Payment charged $30 (not $20)
4. Customer pays current price at booking time

#### Test 6.3: Verify Database Values
After test 6.2, check database:

```sql
SELECT TOP 1 
    BookingReference,
    SeatExtraTotal,
    ExtrasTotal,
    GrandTotal,
    CreatedAt
FROM Bookings
ORDER BY CreatedAt DESC;
```

**Expected:**
- SeatExtraTotal = $30 (backend-calculated)
- ExtrasTotal = correct sum from database
- GrandTotal = TicketPrice + $30 + ExtrasTotal

#### Test 6.4: Multiple Seat Types Validation
1. Customer: Select 2 Window ($20 each) + 1 Aisle ($12)
2. Frontend calculates: $52
3. Backend should recalculate: $20 + $20 + $12 = $52
4. **Expected:** Log shows both match
5. **Expected:** Booking saved with $52

#### Test 6.5: Free Seats Validation
1. Customer: Select Middle seat ($0)
2. Frontend sends: $0
3. Backend calculates: $0
4. **Expected:** Log shows both $0
5. **Expected:** Booking.SeatExtraTotal = $0
6. **Expected:** No payment charged for seats

---

### Part 7: Extras Backend Validation

#### Test 7.1: Verify Extras Use Database Prices
1. Admin: Change Meal price to $20
2. Customer: Select Meal (frontend might still show old $15 cached)
3. Complete booking
4. Check backend logs
5. **Expected:** Backend fetches ExtraOption.Price = $20 from database
6. **Expected:** Booking.ExtrasTotal uses $20 (not frontend value)
7. **Expected:** BookingExtra.PriceSnapshot = $20

#### Test 7.2: Query Database for Extras Validation
```sql
SELECT BE.*, EO.Name, EO.Price as CurrentPrice
FROM BookingExtras BE
JOIN ExtraOptions EO ON BE.ExtraOptionId = EO.Id
WHERE BE.BookingId = (
    SELECT TOP 1 Id FROM Bookings ORDER BY CreatedAt DESC
);
```

**Expected:**
- PriceSnapshot = database ExtraOption.Price at booking time
- Not the frontend-sent value

---

### Part 8: Edge Cases

#### Test 8.1: No Seats Selected
1. Skip seat selection
2. Proceed to Extras
3. Complete booking
4. **Expected:** SeatExtraTotal = $0
5. **Expected:** Booking works

#### Test 8.2: No Extras Selected
1. Select seat
2. Skip extras
3. Complete booking
4. **Expected:** ExtrasTotal = $0
5. **Expected:** Booking works

#### Test 8.3: All Free Selections
1. Select Middle seat ($0)
2. Select free Assistance ($0)
3. Complete booking
4. **Expected:** Only flight ticket charged
5. **Expected:** Booking.SeatExtraTotal = $0
6. **Expected:** Booking.ExtrasTotal = $0

#### Test 8.4: Invalid Seat Code
1. Try to book with manipulated localStorage
2. Add invalid seat code: "99Z"
3. Complete booking
4. **Expected:** Backend ignores invalid seat
5. **Expected:** Calculates price for valid seats only

#### Test 8.5: Mixed Cabin Seats (Should Not Happen)
1. If somehow mixed cabin seats in request
2. **Expected:** Backend filters by booking cabin class
3. **Expected:** Only cabin-matching seats calculated

---

### Part 9: Localization Full Test

#### Test 9.1: AZ Language End-to-End
1. Switch to AZ
2. Admin Panel → Seats: "Oturacaqlar"
3. Free button: "Pulsuz"
4. Save button: "Dəyişiklikləri Saxla"
5. Customer → Seat Selection: prices in AZ format
6. Customer → Extras: "Əlavələr" title
7. Customer → Checkout: summary in AZ
8. **Expected:** No English text anywhere

#### Test 9.2: EN Language End-to-End
1. Switch to EN
2. Admin Panel → Seats: "Seats"
3. Free button: "Free"
4. Save button: "Save Changes"
5. Customer pages: English labels
6. **Expected:** Consistent English throughout

#### Test 9.3: RU Language End-to-End
1. Switch to RU
2. Admin Panel → Seats: "Места"
3. Free button: "Бесплатно"
4. Customer pages: Russian labels
5. **Expected:** Consistent Russian throughout

#### Test 9.4: Language Switch During Booking
1. Start booking in EN
2. Select seats in EN
3. Switch to AZ mid-flow
4. **Expected:** UI updates to AZ
5. **Expected:** Prices remain same
6. Complete booking
7. **Expected:** Works correctly

---

### Part 10: Stress & Performance Tests

#### Test 10.1: Multiple Admin Users
1. Admin A: Change Window to $25
2. Admin B: Change Window to $30 (simultaneously)
3. **Expected:** Last write wins
4. **Expected:** No corruption
5. Refresh both: should show $30

#### Test 10.2: Multiple Customers Same Flight
1. Customer A: Select Window 1A
2. Customer B: Select Window 2B
3. Both complete booking
4. **Expected:** Both pay current price
5. **Expected:** No seat conflicts
6. **Expected:** Backend validates each separately

#### Test 10.3: Rapid Price Changes
1. Admin: Change Window: $20 → $25 → $30 → $15
2. Customer: Complete booking during changes
3. **Expected:** Backend uses latest price
4. **Expected:** No race conditions
5. **Expected:** Booking amount correct

#### Test 10.4: Page Refresh During Booking
1. Select seats ($20)
2. Refresh page (F5)
3. **Expected:** Selections lost (expected behavior)
4. **Expected:** Prices reload from API
5. Reselect seats
6. **Expected:** Fresh prices used

---

## Success Criteria

✅ All admin panel tests pass
✅ All customer booking tests pass
✅ Backend validation works correctly
✅ Frontend matches backend calculations
✅ Price changes immediately reflected
✅ Free items display correctly
✅ Localization works in all 3 languages
✅ No alert() popups used
✅ No console errors
✅ No hardcoded prices
✅ Database values correct
✅ Payment amounts correct
✅ Edge cases handled

---

## Common Issues & Solutions

### Issue 1: Migration Fails
**Error:** "Migration already exists"
**Solution:** 
```powershell
dotnet ef migrations remove --project Eiphorus.Infrastructure --startup-project .
```
Then run migration again.

### Issue 2: Build Fails
**Error:** ISeatTypePricingRepository not found
**Solution:** Check that dependency is registered in DI container.

### Issue 3: Frontend Shows Old Prices
**Solution:** 
1. Clear browser localStorage
2. Hard refresh (Ctrl+Shift+R)
3. Restart backend to ensure latest seed data

### Issue 4: Backend Logs Don't Appear
**Solution:** Check console where `dotnet run` is running, not browser console.

### Issue 5: Seats Page Not Loading
**Solution:** 
1. Check network tab for 404/500
2. Verify SeatTypePricing table exists in database
3. Verify seed data ran successfully

---

## Verification Queries

### Check Seed Data
```sql
SELECT * FROM SeatTypePricing;
```
Expected:
- Window: $15.00
- Middle: $0.00
- Aisle: $10.00

### Check Recent Bookings
```sql
SELECT TOP 5
    BookingReference,
    TicketPrice,
    SeatExtraTotal,
    ExtrasTotal,
    GrandTotal,
    CreatedAt
FROM Bookings
ORDER BY CreatedAt DESC;
```

### Check Extras Snapshots
```sql
SELECT 
    b.BookingReference,
    eo.Name,
    be.PriceSnapshot,
    eo.Price as CurrentPrice,
    be.Quantity
FROM BookingExtras be
JOIN Bookings b ON be.BookingId = b.Id
JOIN ExtraOptions eo ON be.ExtraOptionId = eo.Id
ORDER BY b.CreatedAt DESC;
```

### Verify Price Validation Log
Check backend console for lines like:
```
[Booking] Seat price validation - Frontend sent: 20, Backend calculated: 20
```

---

## Final Checklist

- [ ] Migration created and applied successfully
- [ ] Backend builds without errors
- [ ] Backend starts successfully on port 5123
- [ ] Frontend loads without console errors
- [ ] Admin can update seat prices
- [ ] Admin can update extras prices
- [ ] Free button sets price to $0
- [ ] Customer loads current prices from API
- [ ] Seat selection calculates correctly
- [ ] Extras selection calculates correctly
- [ ] Checkout displays correct totals
- [ ] Backend validates and recalculates prices
- [ ] Price changes during booking use NEW price
- [ ] All 3 languages work correctly
- [ ] Free items display as Pulsuz/Free/Бесплатно
- [ ] No alert() popups anywhere
- [ ] Database values match backend calculations
- [ ] Payment charges correct amount

---

## Testing Complete!

If all tests pass, the Seats & Extras pricing system is **production-ready** ✅

Report any failures with:
1. Test number and name
2. Expected behavior
3. Actual behavior
4. Browser console errors
5. Backend console logs
6. Screenshots if UI issue
