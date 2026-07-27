# Fix Airport Migration Script
Write-Host "===== Fixing Airport Migration =====" -ForegroundColor Cyan

# Step 1: Drop database
Write-Host "`n[1/4] Dropping existing database..." -ForegroundColor Yellow
Set-Location "c:\Users\User\Desktop\Eiphorus_Airlines\Eiphorus_Airlines_Backend\Eiphorus.Infrastructure"
dotnet ef database drop --force --context AppDbContext --startup-project ..\Eiphorus_Airlines.csproj
if ($LASTEXITCODE -ne 0) {
    Write-Host "Note: Database might not exist yet, continuing..." -ForegroundColor Gray
}

# Step 2: Remove problematic migration
Write-Host "`n[2/4] Removing problematic migration..." -ForegroundColor Yellow
Remove-Item ".\Migrations\20260725011717_MultilingualAirportSupport.cs" -ErrorAction SilentlyContinue
Remove-Item ".\Migrations\20260725011717_MultilingualAirportSupport.Designer.cs" -ErrorAction SilentlyContinue
Write-Host "Migration files removed." -ForegroundColor Green

# Step 3: Create new migration
Write-Host "`n[3/4] Creating fresh migration..." -ForegroundColor Yellow
dotnet ef migrations add AddMultilingualAirportFields --context AppDbContext --startup-project ..\Eiphorus_Airlines.csproj
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Migration creation failed!" -ForegroundColor Red
    exit 1
}
Write-Host "New migration created successfully." -ForegroundColor Green

# Step 4: Apply migration to database
Write-Host "`n[4/4] Applying migration to database..." -ForegroundColor Yellow
dotnet ef database update --context AppDbContext --startup-project ..\Eiphorus_Airlines.csproj
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Database update failed!" -ForegroundColor Red
    exit 1
}

Write-Host "`n===== Migration Fixed Successfully! =====" -ForegroundColor Green
Write-Host "Database now has 100 multilingual airports." -ForegroundColor Green
