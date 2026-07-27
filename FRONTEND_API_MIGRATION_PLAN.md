# Frontend Aircraft Data Migration Plan

## Current State: Static JSON Files

**Location:** `Eiphorus_Airlines_Frontend/data/aircrafts/`

**Files:**
- airbus_a320.json
- airbus_a321.json
- airbus_a330.json
- boeing_737_800.json
- boeing_777_300er.json

## Target State: API Consumption

**Endpoint:** `GET /api/Aircrafts`

## Data Structure Comparison

### Current Frontend JSON Structure
```json
{
  "model": "Airbus A320",
  "cabinClasses": {
    "Economy": {
      "layout": "3-3",
      "rows": 30,
      "seatLetters": ["A", "B", "C", "D", "E", "F"],
      "seatTypes": {
        "window": ["A", "F"],
        "aisle": ["C", "D"],
        "middle": ["B", "E"]
      }
    },
    "Business": {
      "layout": "2-2",
      "rows": 5,
      "seatLetters": ["A", "C", "D", "F"],
      "seatTypes": {
        "window": ["A", "F"],
        "aisle": ["C", "D"]
      }
    }
  }
}
```

### New API Response Structure
```json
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
}
```

## Key Differences

| Feature | Current JSON | New API | Migration Impact |
|---------|-------------|---------|------------------|
| **Root structure** | Object with `cabinClasses` | Object with `cabins` array | Change access pattern |
| **Aircraft ID** | Not present | `id` field added | Can use for tracking |
| **Cabin access** | `cabinClasses[className]` | `cabins.find(c => c.cabinClass === className)` | Update lookup logic |
| **Seat types** | Nested `seatTypes` object | Flat properties | Simpler access |
| **Window seats** | `seatTypes.window` | `windowSeats` | Rename property |
| **Aisle seats** | `seatTypes.aisle` | `aisleSeats` | Rename property |
| **Middle seats** | `seatTypes.middle` | `middleSeats` | Rename property |

## Frontend Code Changes Required

### 1. Update API Client (scripts/api.js)

**Add new function:**
```javascript
async function getAircrafts() {
    try {
        const response = await fetch(`${API_BASE_URL}/Aircrafts`);
        if (!response.ok) {
            throw new Error(`HTTP error! status: ${response.status}`);
        }
        return await response.json();
    } catch (error) {
        console.error('Error fetching aircrafts:', error);
        throw error;
    }
}

async function getAircraftByModel(model) {
    try {
        // Convert model name to URL format (e.g., "Airbus A320" -> "airbus-a320")
        const modelSlug = model.toLowerCase().replace(/\s+/g, '-');
        const response = await fetch(`${API_BASE_URL}/Aircrafts/model/${modelSlug}`);
        if (!response.ok) {
            throw new Error(`HTTP error! status: ${response.status}`);
        }
        return await response.json();
    } catch (error) {
        console.error(`Error fetching aircraft ${model}:`, error);
        throw error;
    }
}
```

### 2. Update Seat Selection Logic

**OLD CODE (using JSON):**
```javascript
// Load aircraft data from JSON file
const response = await fetch(`./data/aircrafts/${aircraftModel}.json`);
const aircraftData = await response.json();

// Access cabin configuration
const cabin = aircraftData.cabinClasses[cabinClass];

// Access seat types
const windowSeats = cabin.seatTypes.window;
const aisleSeats = cabin.seatTypes.aisle;
const middleSeats = cabin.seatTypes.middle;
```

**NEW CODE (using API):**
```javascript
// Load aircraft data from API
const aircraftData = await getAircraftByModel(aircraftModel);

// Access cabin configuration
const cabin = aircraftData.cabins.find(c => c.cabinClass === cabinClass);
if (!cabin) {
    throw new Error(`Cabin class ${cabinClass} not found for ${aircraftModel}`);
}

// Access seat types (flatter structure)
const windowSeats = cabin.windowSeats;
const aisleSeats = cabin.aisleSeats;
const middleSeats = cabin.middleSeats;
```

### 3. Update Seat Map Generation

**OLD CODE:**
```javascript
function generateSeatMap(aircraftData, cabinClass) {
    const cabin = aircraftData.cabinClasses[cabinClass];
    const { layout, rows, seatLetters, seatTypes } = cabin;
    
    // Generate seats using seatTypes.window, seatTypes.aisle, etc.
}
```

**NEW CODE:**
```javascript
function generateSeatMap(aircraftData, cabinClass) {
    const cabin = aircraftData.cabins.find(c => c.cabinClass === cabinClass);
    if (!cabin) return;
    
    const { layout, rows, seatLetters, windowSeats, aisleSeats, middleSeats } = cabin;
    
    // Generate seats using windowSeats, aisleSeats, etc.
}
```

## Migration Steps (DO AFTER API VERIFICATION)

### Phase 1: Dual Support (Recommended)
Keep both JSON files and API, use feature flag to switch:

1. ✅ Add API functions to `scripts/api.js`
2. ✅ Update seat selection to support both formats
3. ✅ Add config flag: `USE_API_FOR_AIRCRAFTS = true`
4. ✅ Test thoroughly with API
5. ✅ If successful, remove JSON files

### Phase 2: Direct Migration (Alternative)
Directly replace JSON with API:

1. ✅ Update `scripts/api.js` with new functions
2. ✅ Update `seat_selection.js` to use API
3. ✅ Test seat selection page
4. ✅ Delete JSON files

## Verification Before Migration

**CRITICAL: Complete these checks first!**

1. ✅ Run `dotnet build` - verify no compilation errors
2. ✅ Run `dotnet run` - start the API
3. ✅ Open Swagger UI at `https://localhost:7001/swagger`
4. ✅ Test `GET /api/Aircrafts`
5. ✅ Verify response contains `cabins` array
6. ✅ Verify `cabinClass` values are strings (Economy, Business, etc.)
7. ✅ Verify `seatLetters`, `windowSeats`, `aisleSeats`, `middleSeats` are arrays
8. ✅ Compare response with expected data in `API_VERIFICATION_GUIDE.md`

## Rollback Plan

If API migration causes issues:

1. Keep JSON files until API is fully verified
2. Revert frontend changes
3. Fix API issues
4. Re-test before removing JSON files

## Benefits of API Migration

✅ **Single Source of Truth:** Aircraft data maintained in one place (database)
✅ **Dynamic Updates:** Add/modify aircraft without frontend deployment
✅ **Consistency:** Same data across all application parts
✅ **Scalability:** Can add more aircraft models easily
✅ **Type Safety:** Backend validation ensures data integrity

## Current Status

- ✅ Backend: Aircraft entity created
- ✅ Backend: AircraftCabin entity created
- ✅ Backend: Database migrations applied
- ✅ Backend: Seed data for 13 aircraft models
- ✅ Backend: AircraftRepository with Include() created
- ✅ Backend: API endpoints implemented
- ⏳ **Verification: API response pending**
- ⏳ Frontend: Still using static JSON files
- ⏳ Frontend: API integration pending

## Next Step

**Run the API and verify the response before making any frontend changes!**

Follow the steps in `API_VERIFICATION_GUIDE.md` to complete verification.
