# Aircraft API Verification Checklist

**Date:** _____________
**Tester:** _____________

## Pre-Verification

- [ ] Backend code compiled successfully (`dotnet build`)
- [ ] No compilation errors in solution
- [ ] AircraftRepository.cs exists in `Eiphorus.Infrastructure/Repositories/`
- [ ] AircraftRepository registered in `InfrastructureServiceRegistration.cs`

## Step 1: Start the API

```powershell
cd c:\Users\User\Desktop\Eiphorus_Airlines\Eiphorus_Airlines_Backend
dotnet run --project Eiphorus_Airlines.csproj
```

- [ ] API started without errors
- [ ] API URL: https://localhost:_____ (note the port)
- [ ] Swagger UI accessible

## Step 2: Database Verification

Run queries from `VERIFY_AIRCRAFT_DATA.sql`:

- [ ] Total Aircrafts = 13
- [ ] Total AircraftCabins ≥ 13
- [ ] All aircrafts have at least 1 cabin
- [ ] No aircraft has NULL cabins
- [ ] CabinClass values are 0, 1, 2, 3 (not NULL)
- [ ] SeatLettersJson is valid JSON array format

## Step 3: Swagger API Test

### GET /api/Aircrafts

- [ ] Response status: 200 OK
- [ ] Response is an array
- [ ] Array contains 13 aircraft objects
- [ ] Each aircraft has `id`, `model`, and `cabins` properties

### Check First Aircraft (Airbus A320)

Response structure:
```json
{
  "id": 1,
  "model": "Airbus A320",
  "cabins": [...]
}
```

- [ ] `id` = 1
- [ ] `model` = "Airbus A320"
- [ ] `cabins` is an array (not empty)
- [ ] `cabins` has 2 elements (Economy and Business)

### Check First Cabin (Economy)

```json
{
  "cabinClass": "Economy",
  "layout": "3-3",
  "rows": 30,
  "seatLetters": ["A","B","C","D","E","F"],
  "windowSeats": ["A","F"],
  "aisleSeats": ["C","D"],
  "middleSeats": ["B","E"]
}
```

- [ ] `cabinClass` = "Economy" (string, not number)
- [ ] `layout` = "3-3"
- [ ] `rows` = 30
- [ ] `seatLetters` is array with 6 elements
- [ ] `windowSeats` = ["A","F"]
- [ ] `aisleSeats` = ["C","D"]
- [ ] `middleSeats` = ["B","E"]
- [ ] All seat arrays contain strings (not objects)

### Check Second Cabin (Business)

```json
{
  "cabinClass": "Business",
  "layout": "2-2",
  "rows": 5,
  "seatLetters": ["A","C","D","F"],
  "windowSeats": ["A","F"],
  "aisleSeats": ["C","D"],
  "middleSeats": []
}
```

- [ ] `cabinClass` = "Business"
- [ ] `layout` = "2-2"
- [ ] `rows` = 5
- [ ] `seatLetters` is array with 4 elements
- [ ] `middleSeats` is empty array (not null)

## Step 4: Verify Other Aircrafts

### Airbus A321 (ID: 2)
- [ ] Has Economy cabin (rows=35)
- [ ] Has Business cabin (rows=7)

### Airbus A330 (ID: 3)
- [ ] Has Economy cabin
- [ ] Has PremiumEconomy cabin
- [ ] Has Business cabin
- [ ] Total: 3 cabins

### Boeing 777-300ER (ID: 5)
- [ ] Has Economy cabin
- [ ] Has PremiumEconomy cabin
- [ ] Has Business cabin
- [ ] Has First cabin
- [ ] Total: 4 cabins

## Step 5: Test Individual Endpoints

### GET /api/Aircrafts/1
- [ ] Returns single aircraft object
- [ ] `id` = 1
- [ ] Has `cabins` array

### GET /api/Aircrafts/model/airbus-a320
- [ ] Returns Airbus A320
- [ ] Has `cabins` array
- [ ] Same data as GET /api/Aircrafts/1

## Step 6: Data Accuracy Verification

Compare API response with seed data in `AppDbSeedData.cs`:

### Airbus A320 Cabins
- [ ] Economy: Layout="3-3", Rows=30, SeatLetters=["A","B","C","D","E","F"]
- [ ] Business: Layout="2-2", Rows=5, SeatLetters=["A","C","D","F"]

### Boeing 737-800 Cabins
- [ ] Economy: Rows=30
- [ ] Business: Rows=4

### Airbus A330 Cabins
- [ ] Economy: Layout="2-4-2", Rows=40
- [ ] PremiumEconomy: Layout="2-3-2", Rows=6
- [ ] Business: Layout="1-2-1", Rows=8

## Step 7: Frontend Compatibility Check

Compare API response with frontend JSON structure:

- [ ] API provides all data needed for seat selection
- [ ] `seatLetters` array matches frontend requirements
- [ ] `windowSeats`, `aisleSeats`, `middleSeats` replace `seatTypes` object
- [ ] Structure is suitable for frontend consumption

## Step 8: Error Handling

### Test non-existent aircraft
**GET /api/Aircrafts/999**
- [ ] Returns 404 Not Found

**GET /api/Aircrafts/model/nonexistent**
- [ ] Returns 404 Not Found

## Issues Found

Document any issues discovered during verification:

### Issue 1:
**Description:** ________________________________
**Severity:** [ ] Critical  [ ] Major  [ ] Minor
**Status:** [ ] Fixed  [ ] Pending  [ ] Won't Fix

### Issue 2:
**Description:** ________________________________
**Severity:** [ ] Critical  [ ] Major  [ ] Minor
**Status:** [ ] Fixed  [ ] Pending  [ ] Won't Fix

## Final Verification

- [ ] All aircraft return cabins data
- [ ] CabinClass values are correct strings
- [ ] Rows and SeatLetters match expected values
- [ ] API response structure is suitable for frontend
- [ ] No errors or warnings in API logs
- [ ] Response time is acceptable (< 1 second)

## Approval

- [ ] ✅ **VERIFIED - Ready for frontend migration**
- [ ] ❌ **ISSUES FOUND - Do not proceed with frontend migration**

## Notes

_________________________________
_________________________________
_________________________________

## Next Steps After Approval

1. [ ] Read `FRONTEND_API_MIGRATION_PLAN.md`
2. [ ] Update `scripts/api.js` to add aircraft API functions
3. [ ] Update `seat_selection.js` to consume API
4. [ ] Test frontend seat selection thoroughly
5. [ ] Delete static JSON files from `data/aircrafts/`

---

**IMPORTANT:** Do NOT delete frontend JSON files until this checklist is 100% complete and approved!
