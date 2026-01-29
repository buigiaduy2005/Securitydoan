@echo off
echo ========================================================
echo   USB SECURITY SYSTEM - STOP ALL
echo ========================================================

:: Check Admin Rights
net session >nul 2>&1
if %errorLevel% == 0 (
    echo [OK] Admin rights confirmed.
) else (
    echo [ERROR] Run as Administrator required!
    pause
    exit
)

echo.
echo [1/4] Stopping USB Service...
net stop UsbBlockingService
sc query UsbBlockingService | find "STOPPED"
if %errorLevel% == 0 (
    echo [OK] Service stopped.
) else (
    echo [WARN] Could not verify service stop or already stopped.
)

echo.
echo [2/4] Clossing Tray App...
taskkill /F /IM UsbTrayApp.exe >nul 2>&1
echo [OK] Tray App closed.

echo.
echo [3/4] Stopping Dashboard (Node.js)...
taskkill /F /IM node.exe >nul 2>&1
echo [OK] Dashboard stopped.

echo.
echo [4/4] Stopping API Server (Dotnet)...
taskkill /F /IM dotnet.exe >nul 2>&1
echo [OK] API Server stopped.

echo.
echo ========================================================
echo   ALL SYSTEMS STOPPED
echo ========================================================
timeout /t 5
