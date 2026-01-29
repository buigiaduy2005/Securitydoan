@echo off
echo ========================================================
echo   USB SECURITY SYSTEM - CONNECTION FIX TOOL V2
echo ========================================================
echo.

:: 1. Check Admin Rights
net session >nul 2>&1
if %errorLevel% == 0 (
    echo [OK] Running with Administrator privileges.
) else (
    echo [ERROR] Ban phai chay file nay voi quyen Admin!
    echo Chuot phai -> Run as Administrator
    pause
    exit
)

echo.
echo [1/4] Configuring Firewall...
netsh advfirewall firewall add rule name="UsbBlockingApi" dir=in action=allow protocol=TCP localport=5000 profile=any >nul
echo [OK] Port 5000 opened.

echo.
echo [2/4] Updating Service Config...
copy /Y "C:\SECURITY\Installer\Service\appsettings.json" "C:\Program Files\UsbBlocking\Service\appsettings.json"
echo [OK] Config file updated.

echo.
echo [3/4] Restarting USB Blocking Service...
net stop UsbBlockingService
net start UsbBlockingService
echo [OK] Service restarted.

echo.
echo [4/4] Restarting Tray App...
taskkill /F /IM UsbTrayApp.exe >nul 2>&1
start "" "C:\SECURITY\Installer\TrayApp\UsbTrayApp.exe"
echo [OK] Tray App restarted.

echo.
echo ========================================================
echo   DONE! PLEASE RE-PLUG YOUR USB NOW.
echo   Check Dashboard: http://localhost:5173/dashboard
echo ========================================================
timeout /t 15
