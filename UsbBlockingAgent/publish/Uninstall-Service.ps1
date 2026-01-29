# USB Blocking Agent - Service Uninstaller
# Chạy với quyền Administrator

$serviceName = "UsbBlockingAgent"

Write-Host "╔════════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║     USB Blocking Agent - Service Uninstaller               ║" -ForegroundColor Cyan
Write-Host "╚════════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# Check if running as Administrator
$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $isAdmin) {
    Write-Host "[ERROR] This script must be run as Administrator!" -ForegroundColor Red
    pause
    exit 1
}

# Check if service exists
$service = Get-Service -Name $serviceName -ErrorAction SilentlyContinue

if (-not $service) {
    Write-Host "[INFO] Service not found. Nothing to uninstall." -ForegroundColor Yellow
    pause
    exit 0
}

Write-Host "[INFO] Found service: $($service.DisplayName)" -ForegroundColor Cyan
Write-Host "[INFO] Current status: $($service.Status)" -ForegroundColor Cyan
Write-Host ""

# Stop service if running
if ($service.Status -eq 'Running') {
    Write-Host "[INFO] Stopping service..." -ForegroundColor Yellow
    Stop-Service -Name $serviceName -Force
    Start-Sleep -Seconds 2
    Write-Host "[OK] Service stopped" -ForegroundColor Green
}

# Remove service
Write-Host "[INFO] Removing service..." -ForegroundColor Yellow
sc.exe delete $serviceName
Start-Sleep -Seconds 2

Write-Host ""
Write-Host "╔════════════════════════════════════════════════════════════╗" -ForegroundColor Green
Write-Host "║           Service Uninstalled Successfully!                ║" -ForegroundColor Green
Write-Host "╚════════════════════════════════════════════════════════════╝" -ForegroundColor Green
Write-Host ""

pause
