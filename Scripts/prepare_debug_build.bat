@echo off
setlocal enabledelayedexpansion

set "Processes=QLTN.exe msvsmon.exe"
set "KilledAny=0"

echo [QLTN] Checking for running debug processes...
for %%P in (%Processes%) do (
    tasklist /FI "IMAGENAME eq %%P" | find /I "%%P" >NUL
    if not errorlevel 1 (
        echo  - Stopping %%P ...
        taskkill /F /IM %%P >NUL 2>&1
        set "KilledAny=1"
    )
)

if "%KilledAny%"=="0" (
    echo [QLTN] No QLTN.exe or debugger helpers were running.
) else (
    echo [QLTN] Processes released. You can rebuild/debug now.
)

if /I "%~1"=="--no-pause" goto :eof
echo.
pause

