# Start backend and test airports API
Write-Host "Building application..." -ForegroundColor Cyan
$buildOutput = dotnet build Eiphorus_Airlines.csproj 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed:" -ForegroundColor Red
    Write-Host $buildOutput
    exit 1
}
Write-Host "Build successful!" -ForegroundColor Green

Write-Host "`nStarting backend server..." -ForegroundColor Cyan
$process = Start-Process -FilePath "dotnet" -ArgumentList "run --project Eiphorus_Airlines.csproj" -PassThru -NoNewWindow

Write-Host "Waiting for server to start (30 seconds)..." -ForegroundColor Yellow
Start-Sleep -Seconds 30

Write-Host "`nTesting /admin/airports endpoint..." -ForegroundColor Cyan
try {
    $response = Invoke-RestMethod -Uri "https://localhost:7259/admin/airports?language=az" -Method GET -SkipCertificateCheck
    Write-Host "`nAPI Response received!" -ForegroundColor Green
    
    # Find GNU and IST airports
    $gnu = $response | Where-Object { $_.code -eq "GNU" }
    $ist = $response | Where-Object { $_.code -eq "IST" }
    
    Write-Host "`n=== GNU Airport ===" -ForegroundColor Cyan
    Write-Host "FlightCount: $($gnu.flightCount)"
    Write-Host "PlannedFlightCount: $($gnu.plannedFlightCount)"
    Write-Host "InProgressFlightCount: $($gnu.inProgressFlightCount)"
    Write-Host "IsActive: $($gnu.isActive)"
    
    Write-Host "`n=== IST Airport ===" -ForegroundColor Cyan
    Write-Host "FlightCount: $($ist.flightCount)"
    Write-Host "PlannedFlightCount: $($ist.plannedFlightCount)"
    Write-Host "InProgressFlightCount: $($ist.inProgressFlightCount)"
    Write-Host "IsActive: $($ist.isActive)"
    
    # Verify expected values
    if ($gnu.plannedFlightCount -eq 1 -and $ist.plannedFlightCount -eq 1) {
        Write-Host "`n✓ SUCCESS: Both airports show plannedFlightCount=1" -ForegroundColor Green
    } else {
        Write-Host "`n✗ FAILED: Expected plannedFlightCount=1 for both airports" -ForegroundColor Red
    }
    
    if ($gnu.inProgressFlightCount -eq 0 -and $ist.inProgressFlightCount -eq 0) {
        Write-Host "✓ SUCCESS: Both airports show inProgressFlightCount=0" -ForegroundColor Green
    } else {
        Write-Host "✗ FAILED: Expected inProgressFlightCount=0 for both airports" -ForegroundColor Red
    }
    
} catch {
    Write-Host "Error calling API: $_" -ForegroundColor Red
}

Write-Host "`nStopping server..." -ForegroundColor Yellow
Stop-Process -Id $process.Id -Force
Write-Host "Done!" -ForegroundColor Green
