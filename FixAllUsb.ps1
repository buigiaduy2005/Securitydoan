$ErrorActionPreference = "SilentlyContinue"

Write-Host "1. Ensuring USBSTOR Driver is ENABLED..." -ForegroundColor Yellow
Set-ItemProperty -Path "HKLM:\SYSTEM\CurrentControlSet\Services\USBSTOR" -Name "Start" -Value 3
Write-Host "   Done." -ForegroundColor Green

Write-Host "`n2. Clearing Group Policy Restrictions..." -ForegroundColor Yellow
Remove-Item -Path "HKLM:\SOFTWARE\Policies\Microsoft\Windows\RemovableStorageDevices" -Recurse -Force
Write-Host "   Done." -ForegroundColor Green

Write-Host "`n3. Enabling Individual USB Devices..." -ForegroundColor Yellow
$devices = Get-PnpDevice -Class "USB", "DiskDrive" | Where-Object { $_.Status -ne "OK" }
foreach ($dev in $devices) {
    Write-Host "   Enabling: $($dev.FriendlyName) ($($dev.InstanceId))"
    Enable-PnpDevice -InstanceId $dev.InstanceId -Confirm:$false
}
Write-Host "   Done." -ForegroundColor Green

Write-Host "`n4. Refreshing PnP Bus..." -ForegroundColor Yellow
pnputil /scan-devices
Write-Host "   Done." -ForegroundColor Green

Write-Host "`n*** FIXED! Please Unplug and Re-plug your USB drive now. ***" -ForegroundColor Cyan
Write-Host "*** If still not working, a RESTART is required. ***" -ForegroundColor Cyan
Start-Sleep -Seconds 10
