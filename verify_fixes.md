# Quick Verification Guide

## 1. Backend Build Test

```powershell
cd Eiphorus_Airlines_Backend
dotnet build Eiphorus_Airlines.csproj
```

**Expected:** Build succeeds with no errors

---

## 2. API Authorization Test

### Test Seats GET (Public)
```bash
curl http://localhost:5123/api/seattypepricing
```

**Expected:** 
- Status: 200 OK
- Response: JSON with seat pricing data
- No 401 Unauthorized

### Test Seats PUT (Admin Only)
```bash
# Without token - should fail
curl -X PUT http://localhost:5123/api/seattypepricing/1 \
  -H "Content-Type: application/json" \
  -d '{"price": 20.00}'
```

**Expected:** 401 Unauthorized

```bash
# With admin token - should succeed
curl -X PUT http://localhost:5123/api/seattypepricing/1 \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer {your-admin-token}" \
  -d '{"price": 20.00}'
```

**Expected:** 200 OK with updated data

---

## 3. Extras API Test

```bash
curl http://localhost:5123/api/extras
```

**Expected:**
- Status: 200 OK
- Response: JSON array with extras
- Each object has: `id`, `category`, `title`, `description`, `price`
- **NOT** `name` (verify property is `title`)

Example response:
```json
[
  {
    "id": 1,
    "category": "Baggage",
    "title": "20 kg Baggage",
    "description": "Standard checked baggage.",
    "price": 25.00
  }
]
```

---

## 4. Frontend Admin Panel Test

### A. Open Admin Panel
1. Navigate to admin panel
2. Login with admin credentials
3. Open browser console (F12)

### B. Test Seats Page
1. Click "Oturacaqlar / Seats" in sidebar
2. **Check console:** No 401 errors
3. **Check console:** No undefined errors
4. **Verify:** Prices load in inputs
5. **Verify:** Window, Middle, Aisle all populated
6. Change Window price to $20
7. Click "Save Changes"
8. **Verify:** Success message appears (no alert)
9. Refresh page
10. **Verify:** New price persists

### C. Test Extras Page
1. Click "Əlavələr / Extras" in sidebar
2. **Check console:** No TypeError
3. **Check console:** No "undefined" errors
4. **Verify:** All extras display
5. **Verify:** Each shows title (e.g., "20 kg Baggage")
6. **Verify:** Each shows category (e.g., "Baggage")
7. **Verify:** Each has price input
8. Change a price
9. Click "Save All Changes"
10. **Verify:** Success message appears
11. Refresh page
12. **Verify:** New price persists

---

## 5. Console Error Check

### Open Browser Console
**Should NOT see:**
- ❌ `401 Unauthorized` on GET seattypepricing
- ❌ `TypeError: Cannot read properties of undefined`
- ❌ `extra.name is undefined`
- ❌ Any errors calling escapeHtml

**Should see:**
- ✅ Successful API calls
- ✅ Data loaded messages
- ✅ No errors

---

## 6. Network Tab Check

### Monitor API Calls
1. Open Network tab (F12)
2. Navigate to Seats page
3. **Verify:** GET `/api/seattypepricing` → Status 200
4. **Verify:** Response has `data` array with 3 items
5. Navigate to Extras page
6. **Verify:** GET `/api/extras` → Status 200
7. **Verify:** Response is array of objects
8. **Verify:** Each object has `title` property

---

## 7. Property Name Verification

### Check API Response Structure
```javascript
// In browser console on Extras page:
console.log(extrasPricingData[0]);

// Should output:
{
  id: 1,
  category: "Baggage",
  title: "20 kg Baggage",  // ← 'title' exists
  description: "...",
  price: 25.00
}

// Should NOT have:
{
  name: "..."  // ← 'name' should NOT exist
}
```

---

## Quick Pass/Fail Checklist

- [ ] Backend builds without errors
- [ ] GET /api/seattypepricing returns 200 (no token)
- [ ] GET /api/extras returns 200 (no token)
- [ ] PUT /api/seattypepricing returns 401 (no token)
- [ ] PUT /api/seattypepricing returns 200 (with admin token)
- [ ] Seats page loads without console errors
- [ ] Extras page loads without console errors
- [ ] No TypeError about undefined
- [ ] All extras display with titles
- [ ] Price changes save successfully
- [ ] No alert() popups
- [ ] Success messages appear inline

---

## If Any Test Fails

### Seats 401 Error
- Check: Did you remove `[Authorize]` from class level?
- Check: Is backend running?
- Check: Is API_BASE correct in frontend?

### Extras undefined Error
- Check: Did you change `extra.name` to `extra.title`?
- Check: Did you add null check to `escapeHtml()`?
- Check: Is API returning `title` property?

### Prices Not Saving
- Check: Is admin token being sent?
- Check: Is `[Authorize(Roles = "Admin")]` on PUT?
- Check: Check backend logs for errors

---

## Success Criteria

✅ All tests pass
✅ No console errors
✅ Prices load correctly
✅ Prices save correctly
✅ No undefined values
✅ No 401 errors on GET
✅ Admin can update prices
✅ Customers can view prices

---

**Status:** Ready for testing
**Date:** 2026-07-24
