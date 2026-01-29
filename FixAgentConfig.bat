@echo off
echo ========================================================
echo   FIX AGENT CONFIGURATION
echo ========================================================
echo.

:: Check Admin Rights
net session >nul 2>&1
if %errorLevel% == 0 (
    echo [OK] Running with Administrator privileges.
) else (
    echo [ERROR] Ban phai chay file nay voi quyen Admin!
    echo Chuot phai -^> Run as Administrator
    pause
    exit
)

echo.
echo [1/3] Stopping Service...
net stop UsbBlockingService
echo [OK] Service stopped.

echo.
echo [2/3] Copying new configuration...
copy /Y "C:\SECURITY\Installer\Service\appsettings.json" "C:\Program Files\UsbBlocking\Service\appsettings.json"
echo [OK] Configuration updated.

echo.
echo [3/3] Starting Service...
net start UsbBlockingService
echo [OK] Service started.

echo.
echo ========================================================
echo   DONE! Now plug your USB to test.
echo ========================================================
timeout /t 10
