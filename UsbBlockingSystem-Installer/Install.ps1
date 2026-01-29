# ═══════════════════════════════════════════════════════════════════════════════
# USB BLOCKING SYSTEM - COMPLETE INSTALLER
# Cài đặt: Windows Service + System Tray App
# Chạy với quyền Administrator
# ═══════════════════════════════════════════════════════════════════════════════

param(
    [string]$InstallPath = "C:\Program Files\UsbBlocking"
)

$ErrorActionPreference = "Stop"

Write-Host ""
Write-Host "╔════════════════════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║          USB BLOCKING SYSTEM - Enterprise Security Installer           ║" -ForegroundColor Cyan
Write-Host "╚════════════════════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# ═══════════════════════════════════════════════════════════════════════════════
# CHECK ADMIN RIGHTS
# ═══════════════════════════════════════════════════════════════════════════════

$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $isAdmin) {
    Write-Host "[ERROR] Script phải chạy với quyền Administrator!" -ForegroundColor Red
    Write-Host "Chuột phải -> Run as Administrator" -ForegroundColor Yellow
    pause
    exit 1
}

Write-Host "[INFO] Running as Administrator" -ForegroundColor Green

# ═══════════════════════════════════════════════════════════════════════════════
# PREPARE INSTALLATION DIRECTORY
# ═══════════════════════════════════════════════════════════════════════════════

Write-Host ""
Write-Host "[STEP 1] Preparing installation directory..." -ForegroundColor Yellow

if (Test-Path $InstallPath) {
    Write-Host "[INFO] Cleaning existing installation..." -ForegroundColor Yellow
    
    # Stop existing service if running
    $existingService = Get-Service -Name "UsbBlockingService" -ErrorAction SilentlyContinue
    if ($existingService) {
        Stop-Service -Name "UsbBlockingService" -Force -ErrorAction SilentlyContinue
        sc.exe delete "UsbBlockingService" | Out-Null
        Start-Sleep -Seconds 2
    }
}

New-Item -ItemType Directory -Force -Path $InstallPath | Out-Null
New-Item -ItemType Directory -Force -Path "$InstallPath\Service" | Out-Null
New-Item -ItemType Directory -Force -Path "$InstallPath\TrayApp" | Out-Null

Write-Host "[OK] Directory created: $InstallPath" -ForegroundColor Green

# ═══════════════════════════════════════════════════════════════════════════════
# COPY FILES
# ═══════════════════════════════════════════════════════════════════════════════

Write-Host ""
Write-Host "[STEP 2] Copying files..." -ForegroundColor Yellow

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path

# Copy Service files
Copy-Item "$scriptDir\Service\*" -Destination "$InstallPath\Service" -Recurse -Force
Write-Host "[OK] Service files copied" -ForegroundColor Green

# Copy TrayApp files
Copy-Item "$scriptDir\TrayApp\*" -Destination "$InstallPath\TrayApp" -Recurse -Force
Write-Host "[OK] TrayApp files copied" -ForegroundColor Green

# ═══════════════════════════════════════════════════════════════════════════════
# INSTALL WINDOWS SERVICE
# ═══════════════════════════════════════════════════════════════════════════════

Write-Host ""
Write-Host "[STEP 3] Installing Windows Service..." -ForegroundColor Yellow

$serviceName = "UsbBlockingService"
$serviceExe = "$InstallPath\Service\UsbBlockingService.exe"

New-Service -Name $serviceName `
    -BinaryPathName $serviceExe `
    -DisplayName "USB Blocking Service - Enterprise Security" `
    -Description "Monitors and controls USB device access with centralized admin approval" `
    -StartupType Automatic

# Configure service to restart on failure
sc.exe failure $serviceName reset= 86400 actions= restart/5000/restart/10000/restart/60000 | Out-Null

Write-Host "[OK] Windows Service installed" -ForegroundColor Green

# ═══════════════════════════════════════════════════════════════════════════════
# CREATE STARTUP SHORTCUT FOR TRAY APP
# ═══════════════════════════════════════════════════════════════════════════════

Write-Host ""
Write-Host "[STEP 4] Creating startup shortcut for TrayApp..." -ForegroundColor Yellow

$startupFolder = [Environment]::GetFolderPath("CommonStartup")
$shortcutPath = "$startupFolder\UsbTrayApp.lnk"
$trayExe = "$InstallPath\TrayApp\UsbTrayApp.exe"

$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $trayExe
$shortcut.WorkingDirectory = "$InstallPath\TrayApp"
$shortcut.IconLocation = "$trayExe,0"
$shortcut.Description = "USB Blocking Tray App"
$shortcut.Save()

Write-Host "[OK] Startup shortcut created" -ForegroundColor Green

# ═══════════════════════════════════════════════════════════════════════════════
# START SERVICES
# ═══════════════════════════════════════════════════════════════════════════════

Write-Host ""
Write-Host "[STEP 5] Starting services..." -ForegroundColor Yellow

# Start Windows Service
Start-Service -Name $serviceName
Start-Sleep -Seconds 2

$serviceStatus = Get-Service -Name $serviceName
if ($serviceStatus.Status -eq 'Running') {
    Write-Host "[OK] Windows Service is running" -ForegroundColor Green
}
else {
    Write-Host "[WARNING] Service may not be running. Status: $($serviceStatus.Status)" -ForegroundColor Yellow
}

# Start TrayApp for current user
Start-Process -FilePath $trayExe -WindowStyle Hidden
Write-Host "[OK] TrayApp started" -ForegroundColor Green

# ═══════════════════════════════════════════════════════════════════════════════
# COMPLETE
# ═══════════════════════════════════════════════════════════════════════════════

Write-Host ""
Write-Host "╔════════════════════════════════════════════════════════════════════════╗" -ForegroundColor Green
Write-Host "║                    INSTALLATION COMPLETE!                              ║" -ForegroundColor Green
Write-Host "╚════════════════════════════════════════════════════════════════════════╝" -ForegroundColor Green
Write-Host ""
Write-Host "Installed to: $InstallPath" -ForegroundColor Cyan
Write-Host ""
Write-Host "Components:" -ForegroundColor Yellow
Write-Host "  [Service]  UsbBlockingService - Running as SYSTEM (auto-start)" -ForegroundColor White
Write-Host "  [TrayApp]  UsbTrayApp - Running in System Tray (auto-start with login)" -ForegroundColor White
Write-Host ""
Write-Host "Configuration:" -ForegroundColor Yellow
Write-Host "  Edit: $InstallPath\Service\appsettings.json" -ForegroundColor White
Write-Host "  Then restart service: Restart-Service UsbBlockingService" -ForegroundColor White
Write-Host ""
Write-Host "Logs:" -ForegroundColor Yellow
Write-Host "  C:\ProgramData\UsbBlockingService\logs\" -ForegroundColor White
Write-Host ""

pause
