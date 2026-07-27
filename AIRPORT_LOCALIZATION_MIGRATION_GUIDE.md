# Airport Localization Migration Guide

## ✅ What Has Been Done

### Backend Architecture (Complete)
1. **Entity Model**: Airport entity now has 9 multilingual fields
2. **EF Configuration**: All fields properly configured
3. **API**: Supports `?lang=az|en|ru` query parameter
4. **Service Layer**: Language parameter flows through all layers
5. **DTOs & Mapping**: Returns localized data based on language

### Frontend (Complete)
1. **API Client**: Auto-detects language from localStorage
2. **Airport Service**: Per-language caching, language switching support
3. **Integration**: Ready to work with backend API

## ⚠️ What YOU Need To Do

### Step 1: Update Seed Data in AppDbSeedData.cs

The current seed data uses old single-language fields (`Name`, `City`, `Country`).
You need to replace the `SeedAirports` method with multilingual data.

**File**: `Eiphorus.Infrastructure/Data/AppDbSeedData.cs`

**Current format (WRONG)**:
```csharp
new Airport { Id = 1, Code = "GYD", Name = "...", City = "...", Country = "..." }
```

**Required format (CORRECT)**:
```csharp
new Airport
{
    Id = 1,
    Code = "GYD",
    NameAz = "Heydər Əliyev Beynəlxalq Hava Limanı",
    NameEn = "Heydar Aliyev International Airport",
    NameRu = "Международный аэропорт Гейдар Алиев",
    CityAz = "Bakı",
    CityEn = "Baku",
    CityRu = "Баку",
    CountryAz = "Azərbaycan",
    CountryEn = "Azerbaijan",
    CountryRu = "Азербайджан"
}
```

**Data Source**:
- Azerbaijani translations: From deleted `airports_az.json` (backed up in your version control)
- English translations: From deleted `airports_en.json`
- Russian translations: From deleted `airports_ru.json`

**For the 18 NEW airports (IDs 83-100)**, you can:
- Use English for all 3 languages initially
- Add proper translations later

### Step 2: Create and Apply Migration

```powershell
cd "c:\Users\User\Desktop\Eiphorus_Airlines\Eiphorus_Airlines_Backend"

# Create migration
dotnet ef migrations add AddMultilingualAirportFields --project Eiphorus.Infrastructure --startup-project Eiphorus_Airlines.csproj

# Review the migration file in Eiphorus.Infrastructure/Migrations/
# It should:
# - Add 9 new columns: NameAz, NameEn, NameRu, CityAz, CityEn, CityRu, CountryAz, CountryEn, CountryRu
# - Drop 3 old columns: Name, City, Country
# - Update seed data with new format

# Apply migration
dotnet ef database update --project Eiphorus.Infrastructure --startup-project Eiphorus_Airlines.csproj
```

### Step 3: Build and Run

```powershell
# Stop any running instances first
Get-Process -Name "Eiphorus_Airlines" -ErrorAction SilentlyContinue | Stop-Process -Force

# Build
dotnet build Eiphorus.sln

# Run
dotnet run --project Eiphorus_Airlines.csproj
```

### Step 4: Test API

Open Swagger: `http://localhost:5123/swagger`

**Test 1: Default language (English)**
```
GET /api/airports
```
Expected: Airport names in English

**Test 2: Azerbaijani**
```
GET /api/airports?lang=az
```
Expected: Airport names in Azerbaijani

**Test 3: Russian**
```
GET /api/airports?lang=ru
```
Expected: Airport names in Russian

**Test 4: Specific airport**
```
GET /api/airports/GYD?lang=az
```
Expected:
```json
{
  "id": 1,
  "code": "GYD",
  "name": "Heydər Əliyev Beynəlxalq Hava Limanı",
  "city": "Bakı",
  "country": "Azərbaycan"
}
```

### Step 5: Test Frontend

1. Open `home.html` in browser
2. Check Developer Tools → Network tab
3. Check the API request to `/api/airports?lang=XX`
4. Verify departure/destination dropdowns show localized names
5. Switch language (AZ/EN/RU) and verify dropdowns reload

## 🔧 Troubleshooting

### Problem: Compilation error "Airport does not contain 'Name'"
**Solution**: The old Flight seed data might reference `airport.Name`. 
- Check FlightRepository.cs and any other files
- These should use navigation properties or load data differently

### Problem: Migration fails with "column already exists"
**Solution**: 
```powershell
# Drop and recreate database
dotnet ef database drop --project Eiphorus.Infrastructure --startup-project Eiphorus_Airlines.csproj
dotnet ef database update --project Eiphorus.Infrastructure --startup-project Eiphorus_Airlines.csproj
```

### Problem: API returns empty names
**Solution**: Check seed data - make sure all 9 fields are populated for each airport

### Problem: Frontend shows English names even when language is AZ
**Solution**: 
- Check browser localStorage: `localStorage.getItem("lang")`
- Check Network tab: Verify API is called with `?lang=az`
- Clear airport cache: `AirportService.clearCache()`

## 📋 Verification Checklist

- [ ] Seed data updated with all 9 multilingual fields for 100 airports
- [ ] Migration created and applied successfully
- [ ] Backend builds without errors
- [ ] API `/api/airports?lang=en` returns English names
- [ ] API `/api/airports?lang=az` returns Azerbaijani names
- [ ] API `/api/airports?lang=ru` returns Russian names
- [ ] Frontend home.html loads airports from API
- [ ] Changing language in frontend reloads airport dropdowns
- [ ] No more references to old airport JSON files

## 📊 Data Quality Check

Run these SQL queries after migration:

```sql
-- Check for NULL values (should return 0)
SELECT COUNT(*) FROM Airports WHERE NameAz IS NULL OR NameEn IS NULL OR NameRu IS NULL;

-- Check for empty strings (should return 0)
SELECT COUNT(*) FROM Airports WHERE NameAz = '' OR NameEn = '' OR NameRu = '';

-- Verify count (should return 100)
SELECT COUNT(*) FROM Airports;

-- Sample data check
SELECT Id, Code, NameAz, NameEn, NameRu, CityEn FROM Airports WHERE Id IN (1, 2, 3, 4, 5);
```

## 🎯 Expected Final Result

**API Response for `GET /api/airports?lang=az`** (first 3):
```json
[
  {
    "id": 1,
    "code": "GYD",
    "name": "Heydər Əliyev Beynəlxalq Hava Limanı",
    "city": "Bakı",
    "country": "Azərbaycan"
  },
  {
    "id": 2,
    "code": "IST",
    "name": "İstanbul Hava Limanı",
    "city": "İstanbul",
    "country": "Türkiyə"
  },
  {
    "id": 3,
    "code": "SAW",
    "name": "Sabiha Gökçen Beynəlxalq Hava Limanı",
    "city": "İstanbul",
    "country": "Türkiyə"
  }
]
```

**Frontend Dropdown** (when language = AZ):
```
Bakı - Heydər Əliyev Beynəlxalq Hava Limanı (GYD)
İstanbul - İstanbul Hava Limanı (IST)
İstanbul - Sabiha Gökçen Beynəlxalq Hava Limanı (SAW)
...
```
