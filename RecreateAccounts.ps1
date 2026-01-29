Write-Host "Creating ADMIN account..." -ForegroundColor Yellow

$adminBody = '{"username":"admin","password":"admin123","fullName":"Administrator","role":"Admin"}'

try {
    $result1 = Invoke-RestMethod -Uri "http://localhost:5000/api/chat/users/register" -Method Post -ContentType "application/json" -Body $adminBody
    Write-Host "SUCCESS: Admin account created! User ID: $($result1.userId)" -ForegroundColor Green
}
catch {
    $err = $_.Exception
    if ($_.Exception.Response) {
        $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
        $err = $reader.ReadToEnd()
    }
    Write-Host "ERROR: $err" -ForegroundColor Red
}

Write-Host "`nCreating USER account..." -ForegroundColor Yellow

$userBody = '{"username":"user","password":"user123","fullName":"Normal User","role":"Employee"}'

try {
    $result2 = Invoke-RestMethod -Uri "http://localhost:5000/api/chat/users/register" -Method Post -ContentType "application/json" -Body $userBody
    Write-Host "SUCCESS: User account created! User ID: $($result2.userId)" -ForegroundColor Green
}
catch {
    $err = $_.Exception
    if ($_.Exception.Response) {
        $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
        $err = $reader.ReadToEnd()
    }
    Write-Host "ERROR: $err" -ForegroundColor Red
}

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "CREDENTIALS RE-ESTABLISHED" -ForegroundColor Cyan
