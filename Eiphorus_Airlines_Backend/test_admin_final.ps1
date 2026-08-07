# Final Test - Admin Dashboard Endpoints
$baseUrl = "http://localhost:5123"

Write-Host "Waiting for server to start..." -ForegroundColor Cyan
Start-Sleep -Seconds 10

# Register a new user
Write-Host "`nRegistering test user..." -ForegroundColor Cyan
$registerBody = @{
    email = "testadmin@test.com"
    password = "TestAdmin123!"
    firstName = "Test"
    lastName = "Admin"
    birthDate = "1990-01-01"
    gender = "Male"
    phoneCountryCode = "+994"
    phoneNumber = "501234567"
    countryId = 1
    documentType = "Passport"
    citizenshipCountryCode = "AZ"
    documentNumber = "TEST123456"
    expiryDate = "2030-12-31"
} | ConvertTo-Json

try {
    $regResponse = Invoke-RestMethod -Uri "$baseUrl/api/auth/register" -Method Post -Body $registerBody -ContentType "application/json"
    Write-Host "User registered! Participant#: $($regResponse.participantNumber)" -ForegroundColor Green
    
    # Login with the new user
    $loginBody = @{
        participantNumber = $regResponse.participantNumber
        password = "TestAdmin123!"
    } | ConvertTo-Json
    
    $loginResponse = Invoke-RestMethod -Uri "$baseUrl/api/auth/login" -Method Post -Body $loginBody -ContentType "application/json"
    $token = $loginResponse.token
    Write-Host "Login successful! Token obtained." -ForegroundColor Green
} catch {
    # User might already exist, try to login
    Write-Host "Registration failed (user may exist), trying existing credentials..." -ForegroundColor Yellow
    
    # Try with any participant number pattern
    $loginBody = @{
        email = "eiphorus.airlines@gmail.com"
        password = "Admin123!"
    } | ConvertTo-Json
    
    try {
        $loginResponse = Invoke-RestMethod -Uri "$baseUrl/api/auth/login" -Method Post -Body $loginBody -ContentType "application/json"
        $token = $loginResponse.token
        Write-Host "Login successful with existing credentials!" -ForegroundColor Green
    } catch {
        Write-Host "All login attempts failed. Cannot test authenticated endpoints." -ForegroundColor Red
        Write-Host $_.Exception.Message
        $token = $null
    }
}

# Test public reservation policy endpoint
Write-Host "`nTesting GET /api/system-settings/reservation-policy (public)..." -ForegroundColor Cyan
try {
    $policyResponse = Invoke-RestMethod -Uri "$baseUrl/api/system-settings/reservation-policy" -Method Get
    Write-Host "✓ Policy endpoint SUCCESS!" -ForegroundColor Green
    Write-Host "  RefundOver7Days: $($policyResponse.refundOver7DaysPercent)%" -ForegroundColor Gray
    Write-Host "  Refund24hTo7d: $($policyResponse.refund24hTo7dPercent)%" -ForegroundColor Gray
} catch {
    Write-Host "✗ Policy endpoint FAILED!" -ForegroundColor Red
    Write-Host "  Error: $($_.Exception.Message)" -ForegroundColor Red
}

if ($token) {
    $headers = @{
        "Authorization" = "Bearer $token"
        "Accept" = "application/json"
    }
    
    # Test dashboard/stats endpoint
    Write-Host "`nTesting GET /api/admin/dashboard/stats..." -ForegroundColor Cyan
    try {
        $statsResponse = Invoke-RestMethod -Uri "$baseUrl/api/admin/dashboard/stats" -Method Get -Headers $headers
        Write-Host "✓ Dashboard stats SUCCESS!" -ForegroundColor Green
        Write-Host "  Total Users: $($statsResponse.totalUsers)" -ForegroundColor Gray
        Write-Host "  Total Flights: $($statsResponse.totalFlights)" -ForegroundColor Gray
        Write-Host "  Total Bookings: $($statsResponse.totalBookings)" -ForegroundColor Gray
        Write-Host "  Total Revenue: $" + $statsResponse.totalRevenue -ForegroundColor Gray
    } catch {
        $statusCode = $_.Exception.Response.StatusCode.value__
        Write-Host "✗ Dashboard stats returned HTTP $statusCode" -ForegroundColor Red
        if ($_.Exception.Response) {
            $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
            $responseBody = $reader.ReadToEnd()
            Write-Host "  Response: $responseBody" -ForegroundColor Red
        }
    }
    
    # Test reports endpoint
    Write-Host "`nTesting GET /api/admin/reports..." -ForegroundColor Cyan
    try {
        $reportsResponse = Invoke-RestMethod -Uri "$baseUrl/api/admin/reports" -Method Get -Headers $headers
        Write-Host "✓ Reports endpoint SUCCESS!" -ForegroundColor Green
        Write-Host "  Total Bookings: $($reportsResponse.bookingReport.totalBookings)" -ForegroundColor Gray
        Write-Host "  Current Balance: $" + $reportsResponse.revenueReport.currentBalance -ForegroundColor Gray
    } catch {
        $statusCode = $_.Exception.Response.StatusCode.value__
        Write-Host "✗ Reports returned HTTP $statusCode" -ForegroundColor Red
        if ($_.Exception.Response) {
            $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
            $responseBody = $reader.ReadToEnd()
            Write-Host "  Response: $responseBody" -ForegroundColor Red
        }
    }
}

Write-Host "`n=== Test Complete ===" -ForegroundColor Cyan
