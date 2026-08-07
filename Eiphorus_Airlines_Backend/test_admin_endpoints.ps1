# Test Admin Dashboard Endpoints
$baseUrl = "http://localhost:5123"

# First, register a test admin user if needed, or use existing credentials
# For now, let's just test the endpoints without auth to see the actual error

# Test dashboard/stats endpoint without auth (should show actual server error)
Write-Host "Testing GET /api/admin/dashboard/stats (will show 401 or 500)..."
try {
    $statsResponse = Invoke-WebRequest -Uri "$baseUrl/api/admin/dashboard/stats" -Method Get -UseBasicParsing
    Write-Host "Stats endpoint returned: $($statsResponse.StatusCode)" -ForegroundColor Green
} catch {
    $statusCode = $_.Exception.Response.StatusCode.value__
    Write-Host "Stats endpoint returned: $statusCode" -ForegroundColor $(if ($statusCode -eq 401) { "Yellow" } else { "Red" })
    if ($_.Exception.Response) {
        $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
        $responseBody = $reader.ReadToEnd()
        Write-Host "Response: $responseBody"
    }
}

# Test reports endpoint without auth (should show actual server error)
Write-Host "`nTesting GET /api/admin/reports (will show 401 or 500)..."
try {
    $reportsResponse = Invoke-WebRequest -Uri "$baseUrl/api/admin/reports" -Method Get -UseBasicParsing
    Write-Host "Reports endpoint returned: $($reportsResponse.StatusCode)" -ForegroundColor Green
} catch {
    $statusCode = $_.Exception.Response.StatusCode.value__
    Write-Host "Reports endpoint returned: $statusCode" -ForegroundColor $(if ($statusCode -eq 401) { "Yellow" } else { "Red" })
    if ($_.Exception.Response) {
        $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
        $responseBody = $reader.ReadToEnd()
        Write-Host "Response: $responseBody"
    }
}

# Test the public reservation policy endpoint
Write-Host "`nTesting GET /api/system-settings/reservation-policy (public endpoint)..."
try {
    $policyResponse = Invoke-WebRequest -Uri "$baseUrl/api/system-settings/reservation-policy" -Method Get -UseBasicParsing
    Write-Host "Policy endpoint SUCCESS! Status: $($policyResponse.StatusCode)" -ForegroundColor Green
    Write-Host "Response: $($policyResponse.Content)"
} catch {
    Write-Host "Policy endpoint FAILED!" -ForegroundColor Red
    Write-Host $_.Exception.Message
}
