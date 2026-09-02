# Migration Script for AddSeatTypePricing
# Run this script to create and apply the migration

Write-Host "======================================" -ForegroundColor Cyan
Write-Host "Eiphorus Airlines - Migration Script" -ForegroundColor Cyan
Write-Host "======================================" -ForegroundColor Cyan
Write-Host ""

# Step 1: Create Migration
Write-Host "Step 1: Creating migration 'AddSeatTypePricing'..." -ForegroundColor Yellow
dotnet ef migrations add AddSeatTypePricing --project Eiphorus.Infrastructure --startup-project .

if ($LASTEXITCODE -ne 0) {
    Write-Host ""
    Write-Host "Migration creation failed!" -ForegroundColor Red
    Write-Host "Please check the error messages above." -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "Migration created successfully!" -ForegroundColor Green
Write-Host ""

# Step 2: Apply Migration
Write-Host "Step 2: Applying migration to database..." -ForegroundColor Yellow
dotnet ef database update --project Eiphorus.Infrastructure --startup-project .

if ($LASTEXITCODE -ne 0) {
    Write-Host ""
    Write-Host "Database update failed!" -ForegroundColor Red
    Write-Host "Please check the error messages above." -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "Database updated successfully!" -ForegroundColor Green
Write-Host ""

# Step 3: Verify
Write-Host "======================================" -ForegroundColor Cyan
Write-Host "Migration Complete!" -ForegroundColor Green
Write-Host "======================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "1. Build the project: dotnet build Eiphorus_Airlines.csproj" -ForegroundColor White
Write-Host "2. Run the backend: dotnet run --project Eiphorus_Airlines.csproj" -ForegroundColor White
Write-Host "3. Open frontend and test admin panel" -ForegroundColor White
Write-Host "4. Test seat selection and booking flow" -ForegroundColor White
Write-Host ""
