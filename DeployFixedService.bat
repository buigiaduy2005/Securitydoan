@echo off
echo ========================================================
echo   DEPLOY FIXED USB BLOCKING SERVICE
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
echo [2/3] Deploying new Service files...
xcopy /Y /E "C:\SECURITY\Installer\Service\*.*" "C:\Program Files\UsbBlocking\Service\"
echo [OK] Files deployed.

echo.
echo [3/3] Starting Service...
net start UsbBlockingService
echo [OK] Service started.

echo.
echo ========================================================
echo   DEPLOYMENT COMPLETE!
echo   Now plug your USB to test.
echo ========================================================
echo.
echo Checking Service status in 5 seconds...
timeout /t 5

echo.
echo Service Status:
sc query UsbBlockingService

echo.
echo Latest Service Log (last 10 lines):
powershell "Get-Content 'C:\ProgramData\UsbBlockingService\logs\service-*.log' | Select-Object -Last 10"

echo.
pause
