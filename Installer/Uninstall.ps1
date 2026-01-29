# ═══════════════════════════════════════════════════════════════════════════════
# USB BLOCKING SYSTEM - UNINSTALLER
# Gỡ cài đặt hoàn toàn
# Chạy với quyền Administrator
# ═══════════════════════════════════════════════════════════════════════════════

param(
    [string]$InstallPath = "C:\Program Files\UsbBlocking"
)

$ErrorActionPreference = "Stop"

Write-Host ""
Write-Host "╔════════════════════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║              USB BLOCKING SYSTEM - Uninstaller                         ║" -ForegroundColor Cyan
Write-Host "╚════════════════════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# Check Admin
$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $isAdmin) {
    Write-Host "[ERROR] Script phải chạy với quyền Administrator!" -ForegroundColor Red
    pause
    exit 1
}

# ═══════════════════════════════════════════════════════════════════════════════
# STOP AND REMOVE SERVICE
# ═══════════════════════════════════════════════════════════════════════════════

Write-Host "[STEP 1] Stopping and removing Windows Service..." -ForegroundColor Yellow

$service = Get-Service -Name "UsbBlockingService" -ErrorAction SilentlyContinue
if ($service) {
    if ($service.Status -eq 'Running') {
        Stop-Service -Name "UsbBlockingService" -Force
        Write-Host "[OK] Service stopped" -ForegroundColor Green
    }
    
    sc.exe delete "UsbBlockingService" | Out-Null
    Start-Sleep -Seconds 2
    Write-Host "[OK] Service removed" -ForegroundColor Green
}
else {
    Write-Host "[INFO] Service not found" -ForegroundColor Yellow
}

# ═══════════════════════════════════════════════════════════════════════════════
# STOP TRAY APP
# ═══════════════════════════════════════════════════════════════════════════════

Write-Host ""
Write-Host "[STEP 2] Stopping TrayApp..." -ForegroundColor Yellow

Get-Process -Name "UsbTrayApp" -ErrorAction SilentlyContinue | Stop-Process -Force
Write-Host "[OK] TrayApp stopped" -ForegroundColor Green

# ═══════════════════════════════════════════════════════════════════════════════
# REMOVE STARTUP SHORTCUT
# ═══════════════════════════════════════════════════════════════════════════════

Write-Host ""
Write-Host "[STEP 3] Removing startup shortcut..." -ForegroundColor Yellow

$startupFolder = [Environment]::GetFolderPath("CommonStartup")
$shortcutPath = "$startupFolder\UsbTrayApp.lnk"

if (Test-Path $shortcutPath) {
    Remove-Item $shortcutPath -Force
    Write-Host "[OK] Shortcut removed" -ForegroundColor Green
}
else {
    Write-Host "[INFO] Shortcut not found" -ForegroundColor Yellow
}

# ═══════════════════════════════════════════════════════════════════════════════
# REMOVE FILES
# ═══════════════════════════════════════════════════════════════════════════════

Write-Host ""
Write-Host "[STEP 4] Removing installation files..." -ForegroundColor Yellow

if (Test-Path $InstallPath) {
    Remove-Item $InstallPath -Recurse -Force
    Write-Host "[OK] Installation files removed" -ForegroundColor Green
}
else {
    Write-Host "[INFO] Installation folder not found" -ForegroundColor Yellow
}

# ═══════════════════════════════════════════════════════════════════════════════
# OPTIONAL: REMOVE DATA
# ═══════════════════════════════════════════════════════════════════════════════

Write-Host ""
$removeData = Read-Host "Remove application data (logs, whitelist database)? [y/N]"

if ($removeData -eq 'y' -or $removeData -eq 'Y') {
    $dataPath = "C:\ProgramData\UsbBlockingService"
    if (Test-Path $dataPath) {
        Remove-Item $dataPath -Recurse -Force
        Write-Host "[OK] Application data removed" -ForegroundColor Green
    }
}

# ═══════════════════════════════════════════════════════════════════════════════
# COMPLETE
# ═══════════════════════════════════════════════════════════════════════════════

Write-Host ""
Write-Host "╔════════════════════════════════════════════════════════════════════════╗" -ForegroundColor Green
Write-Host "║                    UNINSTALL COMPLETE!                                 ║" -ForegroundColor Green
Write-Host "╚════════════════════════════════════════════════════════════════════════╝" -ForegroundColor Green
Write-Host ""

pause
