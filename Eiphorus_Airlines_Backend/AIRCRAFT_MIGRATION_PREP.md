# Aircraft Migration Preparation

## Current Status

### Frontend Aircraft Data (5 models)
Located in: `Eiphorus_Airlines_Frontend/data/aircrafts/`

1. `airbus_a320.json` - Economy (3-3, 30 rows) + Business (2-2, 5 rows)
2. `airbus_a321.json` - Economy (3-3, 35 rows) + Business (2-2, 7 rows)
3. `airbus_a330.json` - Not checked yet
4. `boeing_737_800.json` - Economy (3-3, 30 rows) + Business (2-2, 4 rows)
5. `boeing_777_300er.json` - Not checked yet

### Backend Aircraft Entity
Located in: `Eiphorus.Domain/Entities/Aircraft.cs`

```csharp
public class Aircraft
{
    public int Id { get; set; }
    public string Model { get; set; } = string.Empty;
    
    // Navigation properties
    public ICollection<AircraftCabin>   Cabins          { get; set; }
    public ICollection<Flight>          Flights         { get; set; }
    public ICollection<FlightSchedule>  FlightSchedules { get; set; }
}
```

**Current Seed Data (AppDbSeedData.cs):**
- 5 aircraft models already seeded (IDs 1-5)
- Cabin configurations already seeded via `AircraftCabin` entity

---

## Analysis

### What Frontend JSON Contains:
- `model`: Aircraft model name (e.g., "Airbus A320")
- `cabinClasses`: Object with cabin configurations
  - Each cabin has: `layout`, `rows`, `seatLetters`, `seatTypes`
  - Seat types: `window`, `aisle`, `middle`

### What Backend Already Has:
- ✅ `Aircraft` entity with Model field
- ✅ `AircraftCabin` entity with full seat configuration
- ✅ Existing seed data for 5 aircraft models
- ✅ Cabin layouts, rows, seat letters already stored as JSON

---

## Migration Strategy

### Option 1: Expand Current Aircraft List (RECOMMENDED)

Since backend already has 5 aircraft with full cabin configurations, we should:

1. **Keep existing 5 aircraft** (IDs 1-5)
2. **Add 8 more realistic aircraft models** (IDs 6-13)
3. **Define cabin configurations for new aircraft**
4. **Delete frontend aircraft JSON files** (backend is single source of truth)
5. **Keep API unchanged** (already returns aircraft data)

### Proposed 13 Aircraft Models

#### Narrow-body (Single Aisle):
1. ✅ Airbus A320 (ID=1) - Existing
2. ✅ Airbus A321 (ID=2) - Existing  
3. ✅ Boeing 737-800 (ID=4) - Existing
4. **NEW:** Airbus A319 (ID=6) - Smaller version of A320
5. **NEW:** Boeing 737 MAX 8 (ID=7) - Modern 737 variant
6. **NEW:** Boeing 737-900ER (ID=8) - Stretched 737

#### Wide-body (Twin Aisle):
7. ✅ Airbus A330 (ID=3) - Existing
8. ✅ Boeing 777-300ER (ID=5) - Existing
9. **NEW:** Airbus A350-900 (ID=9) - Modern wide-body
10. **NEW:** Boeing 787-9 Dreamliner (ID=10) - Fuel-efficient wide-body
11. **NEW:** Airbus A380 (ID=11) - Super jumbo (4-cabin config)
12. **NEW:** Boeing 777-200ER (ID=12) - Shorter 777 variant
13. **NEW:** Airbus A340-300 (ID=13) - 4-engine long-haul

---

## Cabin Configuration Template

### Standard Narrow-body (A319, A320, A321, 737 family)
- **Layout:** 3-3
- **Economy:** 25-35 rows
- **Business:** 4-7 rows (2-2 layout)
- **Seat Letters:** A, B, C, D, E, F

### Standard Wide-body (A330, A350, 777, 787)
- **Layout:** 2-4-2 or 3-3-3
- **Economy:** 35-45 rows
- **Premium Economy:** 6-10 rows
- **Business:** 8-12 rows (1-2-1 or 2-2-2)
- **First (on some):** 2-4 rows (1-2-1)

### Super Jumbo (A380)
- **Layout:** 3-4-3 (Economy), 2-4-2 (others)
- **Economy:** 50+ rows
- **Premium Economy:** 10 rows
- **Business:** 14 rows
- **First:** 4 rows

---

## Implementation Plan

### Phase 1: Update Seed Data ✅ COMPLETED
- ✅ 5 aircraft models already in AppDbSeedData.cs
- ✅ All cabin configurations already seeded

### Phase 2: Add 8 New Aircraft Models
**File:** `Eiphorus.Infrastructure/Data/AppDbSeedData.cs`

Add to `SeedAircrafts()`:
```csharp
new Aircraft { Id = 6,  Model = "Airbus A319"           },
new Aircraft { Id = 7,  Model = "Boeing 737 MAX 8"      },
new Aircraft { Id = 8,  Model = "Boeing 737-900ER"      },
new Aircraft { Id = 9,  Model = "Airbus A350-900"       },
new Aircraft { Id = 10, Model = "Boeing 787-9"          },
new Aircraft { Id = 11, Model = "Airbus A380"           },
new Aircraft { Id = 12, Model = "Boeing 777-200ER"      },
new Aircraft { Id = 13, Model = "Airbus A340-300"       }
```

Add cabin configurations to `SeedAircraftCabins()` for IDs 6-13.

### Phase 3: Create Migration
```powershell
cd Eiphorus.Infrastructure
dotnet ef migrations add ExpandAircraftFleet --context AppDbContext --startup-project ..\Eiphorus_Airlines.csproj
dotnet ef database update --context AppDbContext --startup-project ..\Eiphorus_Airlines.csproj
```

### Phase 4: Delete Frontend Aircraft JSONs
After verifying backend API returns all 13 aircraft:
- Delete `Eiphorus_Airlines_Frontend/data/aircrafts/` folder
- Update frontend to only use API

### Phase 5: Verify
```powershell
# Test API
GET http://localhost:5123/api/aircrafts

# Should return 13 aircraft with full cabin configurations
```

---

## API Endpoints (Already Exist)

### Current Aircraft API:
- `GET /api/aircrafts` - Returns all aircraft models
- `GET /api/aircrafts/{id}` - Returns specific aircraft with cabin config
- `GET /api/seats/{aircraftId}` - Returns seat map

✅ **No changes needed to API** - just expand seed data!

---

## Notes

1. **No Localization Needed:** Aircraft model names are international (Airbus A320, Boeing 777)
2. **Backend is Source of Truth:** Frontend JSON files will be deleted after migration
3. **Existing Flights:** Current flights use aircraft IDs 1-5, no impact
4. **Clean Architecture Preserved:** Domain → Infrastructure → Application → API
5. **Cabin Configurations:** Already stored in `AircraftCabin` entity with JSON fields

---

## Success Criteria

✅ Backend seed has 13 aircraft models  
✅ Each aircraft has proper cabin configuration  
✅ Migration applies successfully  
✅ API returns all 13 aircraft  
✅ Frontend aircraft JSON files deleted  
✅ Frontend uses API for aircraft data  
✅ Existing flights still work (use IDs 1-5)

---

## DO NOT START AIRCRAFT MIGRATION UNTIL:
1. ✅ Airport migration is fixed
2. ✅ `dotnet build` completes with 0 errors
3. ✅ `dotnet ef database update` completes successfully
4. ✅ Airport API returns 100 multilingual airports

**First fix the airport migration issue, then we'll proceed with aircraft expansion.**
