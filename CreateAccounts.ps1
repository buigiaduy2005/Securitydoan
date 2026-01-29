Write-Host "Creating ADMIN account (without linkedAgentId)..." -ForegroundColor Yellow

$adminBody = '{"username":"admin","password":"admin123","fullName":"Administrator","role":"Admin"}'

try {
    $result1 = Invoke-RestMethod -Uri "http://localhost:5000/api/chat/users/register" -Method Post -ContentType "application/json" -Body $adminBody
    Write-Host "SUCCESS: Admin account created! User ID: $($result1.userId)" -ForegroundColor Green
}
catch {
    Write-Host "ERROR: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host "`nCreating USER account (without linkedAgentId)..." -ForegroundColor Yellow

$userBody = '{"username":"user","password":"user123","fullName":"Normal User","role":"Employee"}'

try {
    $result2 = Invoke-RestMethod -Uri "http://localhost:5000/api/chat/users/register" -Method Post -ContentType "application/json" -Body $userBody
    Write-Host "SUCCESS: User account created! User ID: $($result2.userId)" -ForegroundColor Green
}
catch {
    Write-Host "ERROR: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "CREDENTIALS:" -ForegroundColor Cyan
Write-Host "1. ADMIN - username: admin, password: admin123" -ForegroundColor White
Write-Host "2. USER  - username: user, password: user123" -ForegroundColor White
Write-Host "Login at: http://localhost:5173/chat/login" -ForegroundColor Gray
Write-Host "========================================" -ForegroundColor Cyan
