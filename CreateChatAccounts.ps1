# Tạo tài khoản Admin và User qua API

Write-Host "Creating Admin account..."
try {
    $adminBody = @{
        username      = "admin"
        password      = "admin123"
        fullName      = "Administrator"
        linkedAgentId = "seed-agent-01"
        role          = "Admin"
    } | ConvertTo-Json

    $response1 = Invoke-WebRequest -Uri "http://localhost:5000/api/chat/users/register" `
        -Method POST `
        -ContentType "application/json" `
        -Body $adminBody

    Write-Host "✓ Admin account created" -ForegroundColor Green
}
catch {
    Write-Host "✗ Admin account error: $($_.Exception.Message)" -ForegroundColor Yellow
}

Write-Host "`nCreating User account..."
try {
    $userBody = @{
        username      = "user"
        password      = "user123"
        fullName      = "Normal User"
        linkedAgentId = "agent-new-01"
        role          = "Employee"
    } | ConvertTo-Json

    $response2 = Invoke-WebRequest -Uri "http://localhost:5000/api/chat/users/register" `
        -Method POST `
        -ContentType "application/json" `
        -Body $userBody

    Write-Host "✓ User account created" -ForegroundColor Green
}
catch {
    Write-Host "✗ User account error: $($_.Exception.Message)" -ForegroundColor Yellow
}

Write-Host "`n═══════════════════════════════════════════════════════════"
Write-Host "TÀI KHOẢN ĐÃ TẠO:"
Write-Host "═══════════════════════════════════════════════════════════"
Write-Host "1. ADMIN (Truy cập Dashboard + Chat)"
Write-Host "   Username: admin"
Write-Host "   Password: admin123"
Write-Host "   Role: Admin"
Write-Host ""
Write-Host "2. USER (Chỉ truy cập Chat)"
Write-Host "   Username: user"
Write-Host "   Password: user123"
Write-Host "   Role: Employee"
Write-Host "═══════════════════════════════════════════════════════════"
