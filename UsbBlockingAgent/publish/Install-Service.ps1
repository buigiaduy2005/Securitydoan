# USB Blocking Agent - Windows Service Installer
# Chạy với quyền Administrator

$serviceName = "UsbBlockingAgent"
$displayName = "USB Blocking Agent - Enterprise Security"
$description = "Monitors and controls USB device access with centralized admin approval"
$exePath = Join-Path $PSScriptRoot "UsbBlockingAgent.exe"

Write-Host "╔════════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║     USB Blocking Agent - Service Installer                 ║" -ForegroundColor Cyan
Write-Host "╚════════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# Check if running as Administrator
$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $isAdmin) {
    Write-Host "[ERROR] This script must be run as Administrator!" -ForegroundColor Red
    Write-Host "Right-click PowerShell and select 'Run as Administrator'" -ForegroundColor Yellow
    pause
    exit 1
}

# Check if EXE exists
if (-not (Test-Path $exePath)) {
    Write-Host "[ERROR] UsbBlockingAgent.exe not found!" -ForegroundColor Red
    Write-Host "Expected location: $exePath" -ForegroundColor Yellow
    pause
    exit 1
}

# Check if service already exists
$existingService = Get-Service -Name $serviceName -ErrorAction SilentlyContinue

if ($existingService) {
    Write-Host "[INFO] Service already exists. Stopping and removing..." -ForegroundColor Yellow
    
    if ($existingService.Status -eq 'Running') {
        Stop-Service -Name $serviceName -Force
        Write-Host "[OK] Service stopped" -ForegroundColor Green
    }
    
    sc.exe delete $serviceName
    Start-Sleep -Seconds 2
    Write-Host "[OK] Old service removed" -ForegroundColor Green
}

# Create new service
Write-Host "[INFO] Installing service..." -ForegroundColor Cyan

New-Service -Name $serviceName `
            -BinaryPathName $exePath `
            -DisplayName $displayName `
            -Description $description `
            -StartupType Automatic

Write-Host "[OK] Service installed successfully!" -ForegroundColor Green

# Configure service to restart on failure
sc.exe failure $serviceName reset= 86400 actions= restart/60000/restart/60000/restart/60000

Write-Host "[OK] Service recovery configured" -ForegroundColor Green

# Start service
Write-Host "[INFO] Starting service..." -ForegroundColor Cyan
Start-Service -Name $serviceName
Start-Sleep -Seconds 2

$serviceStatus = Get-Service -Name $serviceName
if ($serviceStatus.Status -eq 'Running') {
    Write-Host "[OK] Service is running!" -ForegroundColor Green
} else {
    Write-Host "[WARNING] Service installed but not running. Status: $($serviceStatus.Status)" -ForegroundColor Yellow
    Write-Host "Check Event Viewer for errors." -ForegroundColor Yellow
}

Write-Host ""
Write-Host "╔════════════════════════════════════════════════════════════╗" -ForegroundColor Green
Write-Host "║              Installation Complete!                        ║" -ForegroundColor Green
Write-Host "╚════════════════════════════════════════════════════════════╝" -ForegroundColor Green
Write-Host ""
Write-Host "Service Name: $serviceName" -ForegroundColor Cyan
Write-Host "Status: $($serviceStatus.Status)" -ForegroundColor Cyan
Write-Host ""
Write-Host "To manage the service:" -ForegroundColor Yellow
Write-Host "  - Start:   Start-Service $serviceName" -ForegroundColor White
Write-Host "  - Stop:    Stop-Service $serviceName" -ForegroundColor White
Write-Host "  - Restart: Restart-Service $serviceName" -ForegroundColor White
Write-Host "  - Status:  Get-Service $serviceName" -ForegroundColor White
Write-Host ""

pause
