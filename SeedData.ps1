$ErrorActionPreference = "Stop"

$baseUrl = "http://127.0.0.1:5000/api"

Write-Host "1. Logging in as Agent..."
$loginBody = @{
    AgentId     = "seed-agent-01"
    Password    = "AgencyPassword123" # Will auto-register if new
    MachineName = "SERVER-SEED"
    IpAddress   = "127.0.0.1"
} | ConvertTo-Json

try {
    $loginResp = Invoke-RestMethod -Uri "$baseUrl/auth/agent/login" -Method Post -Body $loginBody -ContentType "application/json"
    $token = $loginResp.token
    Write-Host "   [OK] Logged in. Token received."
}
catch {
    Write-Error "Login failed. Ensure API is running at $baseUrl"
}

Write-Host "`n2. Sending Dummy USB Request..."
$requestBody = @{
    SerialNumber = "TEST-USB-INIT-001"
    DeviceName   = "Kingston DataTraveler (TEST)"
    VendorId     = "VID_0951"
    ProductId    = "PID_1666"
    MachineName  = "SERVER-SEED"
    IpAddress    = "127.0.0.1"
    UserId       = "SYSTEM_TEST"
} | ConvertTo-Json

$headers = @{
    Authorization = "Bearer $token"
}

try {
    $resp = Invoke-RestMethod -Uri "$baseUrl/usb/request" -Method Post -Body $requestBody -ContentType "application/json" -Headers $headers
    Write-Host "   [OK] Request Sent!"
    Write-Host "   Status: " $resp.status
    Write-Host "`n CHECK DASHBOARD NOW! A new request should appear."
}
catch {
    Write-Error "Failed to send request: $_"
}
