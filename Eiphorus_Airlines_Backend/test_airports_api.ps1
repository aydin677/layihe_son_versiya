# Test airports API with authentication
$baseUrl = "http://localhost:5123/api"

# Login as admin
Write-Host "Logging in as admin..." -ForegroundColor Cyan
$loginBody = @{
    participantNumber = "EP-11111111"
    password = "Salam123_"
} | ConvertTo-Json

try {
    $loginResponse = Invoke-RestMethod -Uri "$baseUrl/auth/login" -Method POST -Body $loginBody -ContentType "application/json"
    $token = $loginResponse.token
    Write-Host "[OK] Login successful!" -ForegroundColor Green
    
    # Call airports endpoint
    Write-Host "`nCalling /api/admin/airports..." -ForegroundColor Cyan
    $headers = @{
        "Authorization" = "Bearer $token"
    }
    
    $airports = Invoke-RestMethod -Uri "$baseUrl/admin/airports?language=az" -Method GET -Headers $headers
    Write-Host "[OK] API call successful!" -ForegroundColor Green
    
    # Find GNU and IST
    $gnu = $airports | Where-Object { $_.code -eq "GNU" }
    $ist = $airports | Where-Object { $_.code -eq "IST" }
    
    Write-Host "`n=== RESULTS ===" -ForegroundColor Yellow
    
    Write-Host "`nGNU Airport:" -ForegroundColor Cyan
    Write-Host "  Code: $($gnu.code)"
    Write-Host "  FlightCount: $($gnu.flightCount)"
    Write-Host "  PlannedFlightCount: $($gnu.plannedFlightCount)"
    Write-Host "  InProgressFlightCount: $($gnu.inProgressFlightCount)"
    Write-Host "  IsActive: $($gnu.isActive)"
    
    Write-Host "`nIST Airport:" -ForegroundColor Cyan
    Write-Host "  Code: $($ist.code)"
    Write-Host "  FlightCount: $($ist.flightCount)"
    Write-Host "  PlannedFlightCount: $($ist.plannedFlightCount)"
    Write-Host "  InProgressFlightCount: $($ist.inProgressFlightCount)"
    Write-Host "  IsActive: $($ist.isActive)"
    
    Write-Host "`n=== VERIFICATION ===" -ForegroundColor Yellow
    
    $gnuPass = $gnu.plannedFlightCount -eq 1 -and $gnu.inProgressFlightCount -eq 0
    $istPass = $ist.plannedFlightCount -eq 1 -and $ist.inProgressFlightCount -eq 0
    
    if ($gnuPass) {
        Write-Host "[PASS] GNU: planned=1, inProgress=0" -ForegroundColor Green
    } else {
        Write-Host "[FAIL] GNU: expected planned=1, inProgress=0" -ForegroundColor Red
    }
    
    if ($istPass) {
        Write-Host "[PASS] IST: planned=1, inProgress=0" -ForegroundColor Green
    } else {
        Write-Host "[FAIL] IST: expected planned=1, inProgress=0" -ForegroundColor Red
    }
    
    if ($gnuPass -and $istPass) {
        Write-Host "`n*** ALL TESTS PASSED ***" -ForegroundColor Green
    } else {
        Write-Host "`n*** SOME TESTS FAILED ***" -ForegroundColor Red
    }
    
} catch {
    Write-Host "[ERROR] $_" -ForegroundColor Red
    Write-Host "Response: $($_.Exception.Response)" -ForegroundColor Red
}
