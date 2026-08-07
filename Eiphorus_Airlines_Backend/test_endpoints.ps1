$baseUrl = "http://localhost:5123"

Write-Host "Waiting for server..." -ForegroundColor Cyan
Start-Sleep -Seconds 15

# Test public policy endpoint
Write-Host "`n[1/3] Testing public reservation policy endpoint..." -ForegroundColor Cyan
try {
    $policy = Invoke-RestMethod -Uri "$baseUrl/api/system-settings/reservation-policy" -Method Get
    Write-Host "SUCCESS - Policy endpoint working!" -ForegroundColor Green
    Write-Host "Refund >7days: $($policy.refundOver7DaysPercent)%" -ForegroundColor Gray
} catch {
    Write-Host "FAILED - Policy endpoint error: $($_.Exception.Message)" -ForegroundColor Red
}

# Register test user  
Write-Host "`n[2/3] Registering test user..." -ForegroundColor Cyan
$regBody = @{
    email = "testadmin2@test.com"
    password = "Test123!"
    firstName = "Test"
    lastName = "User"
    birthDate = "1990-01-01"
    gender = "Male"
    phoneCountryCode = "+994"
    phoneNumber = "501234999"
    countryId = 1
    documentType = "Passport"
    citizenshipCountryCode = "AZ"
    documentNumber = "TEST999"
    expiryDate = "2030-12-31"
} | ConvertTo-Json

try {
    $regResp = Invoke-RestMethod -Uri "$baseUrl/api/auth/register" -Method Post -Body $regBody -ContentType "application/json"
    $partNum = $regResp.participantNumber
    Write-Host "User registered: $partNum" -ForegroundColor Green
    
    # Login
    $loginBody = @{ participantNumber = $partNum; password = "Test123!" } | ConvertTo-Json
    $loginResp = Invoke-RestMethod -Uri "$baseUrl/api/auth/login" -Method Post -Body $loginBody -ContentType "application/json"
    $token = $loginResp.token
    Write-Host "Login successful!" -ForegroundColor Green
} catch {
    Write-Host "Registration/Login info: $($_.Exception.Message)" -ForegroundColor Yellow
    $token = $null
}

if ($token) {
    $headers = @{ "Authorization" = "Bearer $token" }
    
    Write-Host "`n[3/3] Testing admin endpoints..." -ForegroundColor Cyan
    
    # Test stats
    try {
        $stats = Invoke-RestMethod -Uri "$baseUrl/api/admin/dashboard/stats" -Headers $headers
        Write-Host "SUCCESS - Dashboard stats working!" -ForegroundColor Green
        Write-Host "Users: $($stats.totalUsers), Flights: $($stats.totalFlights), Bookings: $($stats.totalBookings)" -ForegroundColor Gray
    } catch {
        Write-Host "FAILED - Dashboard stats: HTTP $($_.Exception.Response.StatusCode.value__)" -ForegroundColor Red
    }
    
    # Test reports
    try {
        $reports = Invoke-RestMethod -Uri "$baseUrl/api/admin/reports" -Headers $headers
        Write-Host "SUCCESS - Reports endpoint working!" -ForegroundColor Green
        Write-Host "Total bookings in report: $($reports.bookingReport.totalBookings)" -ForegroundColor Gray
    } catch {
        Write-Host "FAILED - Reports: HTTP $($_.Exception.Response.StatusCode.value__)" -ForegroundColor Red
    }
} else {
    Write-Host "`n[3/3] Skipping admin tests - no auth token" -ForegroundColor Yellow
}

Write-Host "`nTest complete" -ForegroundColor Cyan
