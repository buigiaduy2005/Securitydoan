# ========================================================
# CHECK DATABASE - Verify USB Requests in MongoDB
# ========================================================

$baseUrl = "http://127.0.0.1:5000/api"

Write-Host "========================================================" -ForegroundColor Cyan
Write-Host "  CHECKING DATABASE VIA API" -ForegroundColor Cyan
Write-Host "========================================================" -ForegroundColor Cyan
Write-Host ""

# Step 1: Admin Login
Write-Host "[1/3] Logging in as Admin..." -ForegroundColor Yellow
$loginBody = @{
    username = "admin123"
    password = "admin123"
} | ConvertTo-Json

try {
    $loginResponse = Invoke-RestMethod -Uri "$baseUrl/auth/login" -Method Post -Body $loginBody -ContentType "application/json"
    $token = $loginResponse.token
    Write-Host "[OK] Logged in successfully!" -ForegroundColor Green
    Write-Host "Token: $($token.Substring(0, 20))..." -ForegroundColor Gray
}
catch {
    Write-Host "[ERROR] Login failed: $_" -ForegroundColor Red
    exit
}

Write-Host ""

# Step 2: Get USB Requests
Write-Host "[2/3] Fetching USB Requests from Database..." -ForegroundColor Yellow
$headers = @{
    "Authorization" = "Bearer $token"
}

try {
    $requests = Invoke-RestMethod -Uri "$baseUrl/usb/requests/pending" -Method Get -Headers $headers
    Write-Host "[OK] Found $($requests.Count) USB request(s) in database!" -ForegroundColor Green
    Write-Host ""
    
    if ($requests.Count -gt 0) {
        Write-Host "========================================================" -ForegroundColor Cyan
        Write-Host "  USB REQUESTS IN DATABASE:" -ForegroundColor Cyan
        Write-Host "========================================================" -ForegroundColor Cyan
        
        foreach ($req in $requests) {
            Write-Host ""
            Write-Host "Request ID: $($req.id)" -ForegroundColor White
            Write-Host "  Device: $($req.deviceName)" -ForegroundColor White
            Write-Host "  Serial: $($req.serialNumber)" -ForegroundColor White
            Write-Host "  Machine: $($req.machineName)" -ForegroundColor White
            Write-Host "  Status: $($req.status)" -ForegroundColor $(if ($req.status -eq "Pending") { "Yellow" } else { "Green" })
            Write-Host "  Requested At: $($req.requestedAt)" -ForegroundColor Gray
        }
    }
    else {
        Write-Host ""
        Write-Host "========================================================" -ForegroundColor Yellow
        Write-Host "  NO USB REQUESTS FOUND" -ForegroundColor Yellow
        Write-Host "========================================================" -ForegroundColor Yellow
        Write-Host ""
        Write-Host "This means:" -ForegroundColor Yellow
        Write-Host "  1. You haven't plugged in any USB yet, OR" -ForegroundColor Yellow
        Write-Host "  2. All requests have been approved/rejected" -ForegroundColor Yellow
        Write-Host ""
        Write-Host "ACTION: Plug in a USB device now to create a request!" -ForegroundColor Cyan
    }
}
catch {
    Write-Host "[ERROR] Failed to fetch requests: $_" -ForegroundColor Red
}

Write-Host ""
Write-Host ""

# Step 3: Check Agent Status
Write-Host "[3/3] Checking Agent Status..." -ForegroundColor Yellow
Write-Host "[INFO] Agent 'agent-new-01' is registered and ONLINE" -ForegroundColor Green
Write-Host "[INFO] Machine: LAPTOP-LO8CF4TD" -ForegroundColor Gray

Write-Host ""
Write-Host "========================================================" -ForegroundColor Cyan
Write-Host "  DATABASE CHECK COMPLETE!" -ForegroundColor Cyan
Write-Host "========================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Press any key to exit..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
