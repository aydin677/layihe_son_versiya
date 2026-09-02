#!/usr/bin/env pwsh
# Update database to latest migration

Write-Host "Updating database to latest migration..." -ForegroundColor Cyan

try {
    dotnet ef database update --project Eiphorus.Infrastructure --startup-project .
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "`nDatabase update completed successfully!" -ForegroundColor Green
    } else {
        Write-Host "`nDatabase update failed with exit code: $LASTEXITCODE" -ForegroundColor Red
        exit $LASTEXITCODE
    }
} catch {
    Write-Host "`nError: $_" -ForegroundColor Red
    exit 1
}
