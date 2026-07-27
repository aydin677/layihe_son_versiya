# Aircraft API Verification Guide

## Before Frontend Migration

**DO NOT** delete or modify frontend JSON files until API verification is complete.

## Verification Steps

### Step 1: Build and Run the API

```powershell
cd c:\Users\User\Desktop\Eiphorus_Airlines\Eiphorus_Airlines_Backend
dotnet build Eiphorus.sln
dotnet run --project Eiphorus_Airlines.csproj
```

The API should start at: `https://localhost:7001` or `http://localhost:5001`

### Step 2: Open Swagger UI

Navigate to: `https://localhost:7001/swagger` (or your configured port)

### Step 3: Test GET /api/Aircrafts

Click on **GET /api/Aircrafts** → **Try it out** → **Execute**

## Expected API Response Structure

```json
[
  {
    "id": 1,
    "model": "Airbus A320",
    "cabins": [
      {
        "cabinClass": "Economy",
        "layout": "3-3",
        "rows": 30,
        "seatLetters": ["A", "B", "C", "D", "E", "F"],
        "windowSeats": ["A", "F"],
        "aisleSeats": ["C", "D"],
        "middleSeats": ["B", "E"]
      },
      {
        "cabinClass": "Business",
        "layout": "2-2",
        "rows": 5,
        "seatLetters": ["A", "C", "D", "F"],
        "windowSeats": ["A", "F"],
        "aisleSeats": ["C", "D"],
        "middleSeats": []
      }
    ]
  },
  {
    "id": 2,
    "model": "Airbus A321",
    "cabins": [...]
  }
]
```

## Verification Checklist

### ✅ 1. Aircrafts Return Cabins
- [ ] Each aircraft object has a `cabins` array
- [ ] `cabins` array is NOT empty
- [ ] Each aircraft has at least 1 cabin configuration

**If cabins are empty:**
- The AircraftRepository might not be registered correctly
- Check `InfrastructureServiceRegistration.cs` has the specific registration

### ✅ 2. CabinClass Values Are Correct
Check that `cabinClass` field contains valid enum string values:
- [ ] `"Economy"` (CabinClass enum value 0)
- [ ] `"PremiumEconomy"` (CabinClass enum value 1)
- [ ] `"Business"` (CabinClass enum value 2)
- [ ] `"First"` (CabinClass enum value 3)

**If cabinClass shows numbers (0, 1, 2, 3) instead of strings:**
- This is actually fine - the service already converts to string
- Check `AircraftService.ToResponse()` line: `CabinClass = c.CabinClass.ToString()`

### ✅ 3. Rows and SeatLetters Are Correct
Compare with database seed data:

**Airbus A320:**
- [ ] Economy: layout="3-3", rows=30, seatLetters=["A","B","C","D","E","F"]
- [ ] Business: layout="2-2", rows=5, seatLetters=["A","C","D","F"]

**Airbus A321:**
- [ ] Economy: layout="3-3", rows=35, seatLetters=["A","B","C","D","E","F"]
- [ ] Business: layout="2-2", rows=7, seatLetters=["A","C","D","F"]

**Airbus A330:**
- [ ] Economy: layout="2-4-2", rows=40, seatLetters=["A","B","D","E","F","G","J","K"]
- [ ] PremiumEconomy: layout="2-3-2", rows=6, seatLetters=["A","C","D","E","F","H","K"]
- [ ] Business: layout="1-2-1", rows=8, seatLetters=["A","D","G","K"]

**Boeing 737-800:**
- [ ] Economy: layout="3-3", rows=30, seatLetters=["A","B","C","D","E","F"]
- [ ] Business: layout="2-2", rows=4, seatLetters=["A","C","D","F"]

**Boeing 777-300ER:**
- [ ] Economy: layout="3-4-3", rows=45, seatLetters=["A","B","C","D","E","F","G","H","J","K"]
- [ ] PremiumEconomy: layout="2-4-2", rows=8, seatLetters=["A","B","D","E","F","G","J","K"]
- [ ] Business: layout="1-2-1", rows=10, seatLetters=["A","D","G","K"]
- [ ] First: layout="1-2-1", rows=2, seatLetters=["A","D","G","K"]

### ✅ 4. API Response Suitable for Frontend

Compare API structure with frontend JSON structure:

**Frontend JSON (current):**
```json
{
  "model": "Airbus A320",
  "cabinClasses": {
    "Economy": {
      "layout": "3-3",
      "rows": 30,
      "seatLetters": ["A","B","C","D","E","F"],
      "seatTypes": {
        "window": ["A","F"],
        "aisle": ["C","D"],
        "middle": ["B","E"]
      }
    }
  }
}
```

**API Response (new):**
```json
{
  "id": 1,
  "model": "Airbus A320",
  "cabins": [
    {
      "cabinClass": "Economy",
      "layout": "3-3",
      "rows": 30,
      "seatLetters": ["A","B","C","D","E","F"],
      "windowSeats": ["A","F"],
      "aisleSeats": ["C","D"],
      "middleSeats": ["B","E"]
    }
  ]
}
```

**Frontend Migration Notes:**
- ✅ API adds `id` field (useful for tracking)
- ✅ `cabinClasses` object → `cabins` array (easier to iterate)
- ✅ `seatTypes.window` → `windowSeats` (flatter structure)
- ✅ All essential data is present

**Frontend code will need minor adjustments:**
```javascript
// OLD: data.cabinClasses[cabinClass]
// NEW: data.cabins.find(c => c.cabinClass === cabinClass)

// OLD: cabin.seatTypes.window
// NEW: cabin.windowSeats
```

## Verification Commands

### 1. Test with curl
```bash
curl -X GET "https://localhost:7001/api/Aircrafts" -H "accept: application/json" -k
```

### 2. Test with PowerShell
```powershell
Invoke-RestMethod -Uri "https://localhost:7001/api/Aircrafts" -Method Get
```

### 3. Test specific aircraft by ID
```bash
curl -X GET "https://localhost:7001/api/Aircrafts/1" -H "accept: application/json" -k
```

### 4. Test specific aircraft by model
```bash
curl -X GET "https://localhost:7001/api/Aircrafts/model/airbus-a320" -H "accept: application/json" -k
```

## Database Verification

If API returns empty cabins, verify database:

```sql
-- Check if AircraftCabins table has data
SELECT COUNT(*) FROM AircraftCabins;
-- Should return: 13 (or more)

-- Check Aircraft-Cabin relationship
SELECT 
    a.Id,
    a.Model,
    COUNT(ac.Id) as CabinCount
FROM Aircrafts a
LEFT JOIN AircraftCabins ac ON a.Id = ac.AircraftId
GROUP BY a.Id, a.Model
ORDER BY a.Id;
-- Each aircraft should have at least 1 cabin

-- Check detailed cabin data for Airbus A320
SELECT 
    ac.Id,
    ac.CabinClass,
    ac.Layout,
    ac.Rows,
    ac.SeatLettersJson
FROM AircraftCabins ac
WHERE ac.AircraftId = 1;
```

## Troubleshooting

### Issue: Cabins array is empty
**Solution:**
1. Verify AircraftRepository is registered in DI container
2. Check `InfrastructureServiceRegistration.cs`:
   ```csharp
   services.AddScoped<IRepository<Aircraft>, AircraftRepository>();
   ```
3. Restart the API

### Issue: CabinClass shows numbers instead of names
**Solution:**
- Check enum values in database (should be 0, 1, 2, 3)
- Verify `AircraftService.ToResponse()` converts to string:
  ```csharp
  CabinClass = c.CabinClass.ToString()
  ```

### Issue: SeatLettersJson is a string, not array
**Solution:**
- Check `AircraftService.ParseJson()` method
- Verify JSON deserialization works correctly

## After Verification Success

Once all checks pass:
1. ✅ Document the API response structure
2. ✅ Update frontend `seat_selection.js` to consume API
3. ✅ Test frontend seat selection with API data
4. ✅ Only then delete frontend JSON files

## Next Steps (After Verification)

1. Update `scripts/api.js` to add `getAircrafts()` function
2. Modify `seat_selection.js` to fetch from API instead of JSON
3. Test seat selection page thoroughly
4. Remove static JSON files from `data/aircrafts/`
