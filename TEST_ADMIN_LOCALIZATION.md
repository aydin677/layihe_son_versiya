# Testing Guide: Admin Seats & Extras Localization

## Quick Test Steps

### 1. Start Backend (if not running)
```powershell
cd c:\Users\User\Desktop\Eiphorus_Airlines\Eiphorus_Airlines_Backend
dotnet run
```

### 2. Open Frontend
Navigate to: `http://localhost:5500/pages/admin_panel/admin_panel.html`

### 3. Login as Admin
Use admin credentials to access the admin panel.

---

## Test Scenarios

### A. Extras Localization Test

**Steps:**
1. Navigate to **Extras** section in admin panel
2. Wait for extras to load
3. Current language should show English labels:
   - "No extra baggage"
   - "20 kg Checked Bag"
   - "Baggage" (category)
   - "Free" (for $0 items)

**Switch to Azerbaijani (AZ):**
4. Click language selector → Choose AZ
5. Verify instant update to:
   - "Əlavə baqaj yoxdur"
   - "20 kq baqaj"
   - "Baqaj" (category)
   - "Pulsuz" (for free items, NO $ prefix)

**Switch to Russian (RU):**
6. Click language selector → Choose RU
7. Verify instant update to:
   - "Без дополнительного багажа"
   - "Багаж 20 кг"
   - "Багаж" (category)
   - "Бесплатно" (for free items, NO $ prefix)

**Expected Result:** ✅
- All extra names change immediately
- All category names change immediately
- "Free" text changes without $ prefix
- Input values remain unchanged

---

### B. Save Button State Test (Extras)

**Initial State:**
1. Navigate to Extras page
2. **Expected:** Save button is disabled (gray, cursor: not-allowed)

**Make a Change:**
3. Change any extra price (e.g., "20 kg Checked Bag" from 0.00 to 10.00)
4. **Expected:** Save button becomes enabled (blue gradient, cursor: pointer)

**Restore Original:**
5. Change the price back to original value (0.00)
6. **Expected:** Save button disabled again

**Save Changes:**
7. Change a price again
8. Click "Save"
9. **Expected:** 
   - Success message appears
   - Save button becomes disabled
   - Data persists on page refresh

**Hover Test:**
10. When disabled, hover over Save button
11. **Expected:** Cursor shows red "not-allowed" icon

---

### C. Save Button State Test (Seats)

**Initial State:**
1. Navigate to Seats page
2. **Expected:** Save button is disabled

**Make a Change:**
3. Change Window seat price (e.g., 15.00 to 20.00)
4. **Expected:** Button enabled

**Restore Original:**
5. Change back to 15.00
6. **Expected:** Button disabled

**Multiple Changes:**
7. Change Window to 20.00
8. Change Middle to 5.00
9. **Expected:** Button enabled (detects any change)
10. Restore Window to 15.00
11. **Expected:** Button still enabled (Middle still changed)
12. Restore Middle to 0.00
13. **Expected:** Button disabled (all restored)

---

### D. Language Switch Persistence Test

**Setup:**
1. Navigate to Extras page (English)
2. Change "20 kg Checked Bag" price to 15.00
3. **Expected:** Button enabled, value shows 15.00

**Switch Language:**
4. Switch to Azerbaijani
5. **Expected:**
   - Label changes to "20 kq baqaj"
   - Value still shows 15.00
   - Button still enabled (change detected)

**Save in Different Language:**
6. Click "Yadda saxla" (Save in AZ)
7. **Expected:**
   - Success message in Azerbaijani
   - Button disabled

**Switch Back:**
8. Switch to English
9. **Expected:**
   - Label shows "20 kg Checked Bag"
   - Value shows 15.00 (persisted)

---

### E. Free Price Display Test

**Check Free Extras:**
1. Navigate to Extras page
2. Find items with price 0.00:
   - "No extra baggage" ($0.00 in DB)
   - "No assistance" ($0.00 in DB)

**English (EN):**
3. Verify display shows "Free" (NOT "$Free" or "$0.00")

**Azerbaijani (AZ):**
4. Switch to AZ
5. Verify display shows "Pulsuz" (NOT "$Pulsuz")

**Russian (RU):**
6. Switch to RU
7. Verify display shows "Бесплатно" (NOT "$Бесплатно")

**Change to Paid:**
8. Change "No extra baggage" from 0.00 to 5.00
9. **Expected:** Display shows "$5.00" (with $ prefix)

**Change Back to Free:**
10. Click "Free" button
11. **Expected:** 
    - Input shows "0.00"
    - Display shows "Free" / "Pulsuz" / "Бесплатно" (no $ prefix)

---

### F. Backend API Test

**Test GET Endpoint:**
```powershell
# Test seat type pricing (should return 200)
curl http://localhost:5000/api/seattypepricing
```

**Expected Response:**
```json
{
  "success": true,
  "data": [
    {
      "id": 1,
      "seatType": "Window",
      "price": 15.00,
      "currency": "USD",
      "updatedAt": "2024-01-01T00:00:00Z"
    },
    {
      "id": 2,
      "seatType": "Middle",
      "price": 0.00,
      "currency": "USD",
      "updatedAt": "2024-01-01T00:00:00Z"
    },
    {
      "id": 3,
      "seatType": "Aisle",
      "price": 10.00,
      "currency": "USD",
      "updatedAt": "2024-01-01T00:00:00Z"
    }
  ]
}
```

**If 500 Error:**
```powershell
cd c:\Users\User\Desktop\Eiphorus_Airlines\Eiphorus_Airlines_Backend
dotnet ef database update
```

---

## Common Issues & Solutions

### Issue: Extras not loading
**Solution:** Check browser console for API errors, verify backend is running

### Issue: Language not switching
**Solution:** Check browser console, verify `languageChanged` event fires

### Issue: Save button always enabled
**Solution:** Check browser console for `originalExtrasData` / `originalSeatsData` values

### Issue: "$Pulsuz" still showing
**Solution:** Hard refresh (Ctrl+F5), clear browser cache

### Issue: 500 error on seats API
**Solution:** Run `dotnet ef database update` in backend directory

---

## Success Criteria

✅ **All extras names localized** in AZ/EN/RU
✅ **All categories localized** in AZ/EN/RU
✅ **"Free" displays without $ prefix**
✅ **Language switching updates immediately**
✅ **Save button disabled when no changes**
✅ **Save button shows not-allowed cursor**
✅ **Button enables on any price change**
✅ **Button disables after successful save**
✅ **Changes persist after page refresh**
✅ **No hardcoded English text**
✅ **No alert() calls**
✅ **Backend returns 200, not 500**

---

## Browser Console Checks

Open DevTools (F12) → Console tab

**Check for Errors:**
- No "Cannot read properties of undefined" errors
- No "extra.name" errors
- No "escapeHtml" errors

**Check for Success:**
```
[Extras] Loaded 9 extras
[Seats] Loaded 3 seat types
Language changed to: az
Save button disabled: true
Save button enabled: true
```

---

## Database Verification

**Check Current Prices:**
```sql
-- Seat type pricing
SELECT * FROM SeatTypePricings;

-- Extra options pricing
SELECT id, category, title, price FROM ExtraOptions;
```

**After Admin Changes:**
```sql
-- Verify updated prices
SELECT * FROM SeatTypePricings WHERE UpdatedAt > '2026-07-24';
SELECT * FROM ExtraOptions WHERE UpdatedAt > '2026-07-24';
```

---

## Regression Test

**Ensure these still work:**
- [ ] Admin can log in
- [ ] Dashboard displays correctly
- [ ] Other admin sections (Flights, Airports, etc.) still work
- [ ] Customer seat selection uses updated prices
- [ ] Customer extras page uses updated prices
- [ ] Checkout calculates correct totals

---

## Performance Check

**Page Load Time:**
- Seats page: < 500ms
- Extras page: < 1s (9 items)

**Language Switch:**
- Instant (< 100ms visual update)

**Save Operation:**
- < 2s for success message

---

## End-to-End Test

1. **Admin:** Update Window seat to $20
2. **Customer:** Book a flight → Select window seat
3. **Verify:** Seat price shows $20 in seat selection
4. **Admin:** Update "20 kg Bag" to $15
5. **Customer:** Add baggage on extras page
6. **Verify:** Baggage price shows $15
7. **Customer:** Complete checkout
8. **Verify:** Total includes updated prices ($20 seat + $15 bag + ticket)

---

## Completion Report

After testing, report results:

**Pass Criteria:**
- All test scenarios pass
- No console errors
- No 500 API errors
- All localizations display correctly
- Save button behavior matches specification

**Fail Criteria:**
- Any console errors
- 500 API errors persist
- Hardcoded English text remains
- Save button always enabled/disabled
- "$Pulsuz" formatting issue

---

## Next Steps After Testing

If all tests pass:
✅ Mark feature as complete
✅ Move to production deployment

If tests fail:
1. Document specific failures
2. Check browser console errors
3. Verify backend logs
4. Re-apply fixes as needed
5. Re-test until all scenarios pass
