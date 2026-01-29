# USB BLOCKING SYSTEM - COMPLETE INSTALLER
# Cai dat: Windows Service + System Tray App
# Chay voi quyen Administrator

param(
    [string]$InstallPath = "C:\Program Files\UsbBlocking"
)

$ErrorActionPreference = "Stop"

Write-Host ""
Write-Host "USB BLOCKING SYSTEM - Enterprise Security Installer" -ForegroundColor Cyan
Write-Host ""

# CHECK ADMIN RIGHTS
$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $isAdmin) {
    Write-Host "ERROR: Script phai chay voi quyen Administrator!" -ForegroundColor Red
    Write-Host "Chuot phai -> Run as Administrator" -ForegroundColor Yellow
    pause
    exit 1
}

Write-Host "INFO: Running as Administrator" -ForegroundColor Green

# PREPARE INSTALLATION DIRECTORY
Write-Host ""
Write-Host "STEP 1: Preparing installation directory..." -ForegroundColor Yellow

if (Test-Path $InstallPath) {
    Write-Host "INFO: Cleaning existing installation..." -ForegroundColor Yellow
    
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

Write-Host "OK: Directory created: $InstallPath" -ForegroundColor Green

# COPY FILES
Write-Host ""
Write-Host "STEP 2: Copying files..." -ForegroundColor Yellow

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path

Copy-Item "$scriptDir\Service\*" -Destination "$InstallPath\Service" -Recurse -Force
Write-Host "OK: Service files copied" -ForegroundColor Green

Copy-Item "$scriptDir\TrayApp\*" -Destination "$InstallPath\TrayApp" -Recurse -Force
Write-Host "OK: TrayApp files copied" -ForegroundColor Green

# INSTALL WINDOWS SERVICE
Write-Host ""
Write-Host "STEP 3: Installing Windows Service..." -ForegroundColor Yellow

$serviceName = "UsbBlockingService"
$serviceExe = "$InstallPath\Service\UsbBlockingService.exe"

New-Service -Name $serviceName -BinaryPathName $serviceExe -DisplayName "USB Blocking Service" -Description "Monitors and controls USB device access" -StartupType Automatic

sc.exe failure $serviceName reset= 86400 actions= restart/5000/restart/10000/restart/60000 | Out-Null

Write-Host "OK: Windows Service installed" -ForegroundColor Green

# CREATE STARTUP SHORTCUT FOR TRAY APP
Write-Host ""
Write-Host "STEP 4: Creating startup shortcut for TrayApp..." -ForegroundColor Yellow

$startupFolder = [Environment]::GetFolderPath("CommonStartup")
$shortcutPath = "$startupFolder\UsbTrayApp.lnk"
$trayExe = "$InstallPath\TrayApp\UsbTrayApp.exe"

$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $trayExe
$shortcut.WorkingDirectory = "$InstallPath\TrayApp"
$shortcut.Description = "USB Blocking Tray App"
$shortcut.Save()

Write-Host "OK: Startup shortcut created" -ForegroundColor Green

# START SERVICES
Write-Host ""
Write-Host "STEP 5: Starting services..." -ForegroundColor Yellow

Start-Service -Name $serviceName
Start-Sleep -Seconds 2

$serviceStatus = Get-Service -Name $serviceName
if ($serviceStatus.Status -eq 'Running') {
    Write-Host "OK: Windows Service is running" -ForegroundColor Green
}
else {
    Write-Host "WARNING: Service status: $($serviceStatus.Status)" -ForegroundColor Yellow
}

Start-Process -FilePath $trayExe -WindowStyle Hidden
Write-Host "OK: TrayApp started" -ForegroundColor Green

# COMPLETE
Write-Host ""
Write-Host "INSTALLATION COMPLETE!" -ForegroundColor Green
Write-Host ""
Write-Host "Installed to: $InstallPath" -ForegroundColor Cyan
Write-Host "Service: UsbBlockingService (auto-start)" -ForegroundColor White
Write-Host "TrayApp: Running in System Tray" -ForegroundColor White
Write-Host ""
Write-Host "Config: $InstallPath\Service\appsettings.json" -ForegroundColor Yellow
Write-Host "Logs: C:\ProgramData\UsbBlockingService\logs\" -ForegroundColor Yellow
Write-Host ""

pause
