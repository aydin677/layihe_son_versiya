# Airport Migration Fix - Manual Steps

## Problem Identified

The `MultilingualAirportSupport` migration had a logical error:
- It tried to **UPDATE** existing airport records (IDs 1-10) with new codes
- Old ID 8 had code "FRA", new ID 7 needs code "FRA"  
- This caused a duplicate key constraint violation on the unique index `IX_Airports_Code`

## Solution Applied

**Status:** Problematic migration files have been deleted.

**Next Steps:** You need to run these commands manually from PowerShell/Terminal:

### Step 1: Drop Existing Database (Development Only)

```powershell
cd c:\Users\User\Desktop\Eiphorus_Airlines\Eiphorus_Airlines_Backend\Eiphorus.Infrastructure
dotnet ef database drop --force --context AppDbContext --startup-project ..\Eiphorus_Airlines.csproj
```

**Note:** If you get an error saying the database doesn't exist, that's fine - continue to next step.

### Step 2: Create Fresh Migration

```powershell
dotnet ef migrations add AddMultilingualAirportFields --context AppDbContext --startup-project ..\Eiphorus_Airlines.csproj
```

This will create a new migration with:
- 100 airports with full multilingual support (NameAz/En/Ru, CityAz/En/Ru, CountryAz/En/Ru)
- All new records (INSERT), no conflicting UPDATEs
- Correct ID-to-Code mappings

### Step 3: Apply Migration

```powershell
dotnet ef database update --context AppDbContext --startup-project ..\Eiphorus_Airlines.csproj
```

This will:
- Create the database schema
- Seed all 100 airports with multilingual data
- Seed countries, aircrafts, cabin configurations, flights, and extra options

### Step 4: Verify

```powershell
cd ..
dotnet build
```

Should complete with 0 errors.

### Step 5: Test API

Start the backend:
```powershell
dotnet run
```

Then test the multilingual airport endpoint:
- `GET http://localhost:5123/api/airports?lang=en`
- `GET http://localhost:5123/api/airports?lang=az`
- `GET http://localhost:5123/api/airports?lang=ru`

Each should return 100 airports in the respective language.

---

## What Changed

### Files Modified:
1. **Eiphorus.Domain/Entities/Airport.cs** - Added 9 multilingual fields
2. **Eiphorus.Infrastructure/Configurations/AirportConfiguration.cs** - Configured new fields
3. **Eiphorus.Infrastructure/Data/AppDbSeedData.cs** - 100 airports with full translations
4. **Eiphorus.Application/Mapping/MappingProfile.cs** - Language-aware mapping
5. **Eiphorus.Application/Services/AirportService.cs** - Language parameter support
6. **Eiphorus.Application/Services/BookingService.cs** - Uses CityEn instead of City
7. **Eiphorus.Application/Services/FlightScheduleService.cs** - Uses NameEn/CityEn
8. **Controllers/AirportsController.cs** - Accepts ?lang= query parameter

### Files Deleted:
1. **Migrations/20260725011717_MultilingualAirportSupport.cs** - Problematic migration
2. **Migrations/20260725011717_MultilingualAirportSupport.Designer.cs** - Designer file
3. **MULTILINGUAL_AIRPORT_SEED_SAMPLE.cs** - Sample file no longer needed

---

## Architecture Preserved

✅ Clean Architecture maintained
✅ Backend as single source of truth
✅ Frontend will consume multilingual data via API
✅ Language switching supported at API level
✅ Per-language caching in frontend

---

## Next: Aircraft Migration

After airport migration is verified, we'll:
1. Analyze frontend `data/aircrafts` folder
2. Expand aircraft list to 13 realistic models
3. Migrate aircraft data to backend
4. Remove frontend aircraft JSON files
5. Update frontend to consume aircraft data from API

**Note:** Aircraft model names don't need localization (international names like "Airbus A320").
