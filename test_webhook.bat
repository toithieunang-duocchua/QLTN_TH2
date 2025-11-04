@echo off
chcp 65001 > nul
color 0B
title Test N8n Email Verification Webhooks

echo ╔════════════════════════════════════════════════════════╗
echo ║    TEST N8N EMAIL VERIFICATION WEBHOOKS               ║
echo ╔════════════════════════════════════════════════════════╝
echo.

echo [INFO] Checking PowerShell...
where powershell >nul 2>&1
if %errorlevel% neq 0 (
    echo [ERROR] PowerShell not found!
    echo [INFO] Please install PowerShell
    pause
    exit /b 1
)

echo [OK] PowerShell found
echo.

echo [INFO] Running test script...
echo ────────────────────────────────────────────────────────
echo.

powershell -ExecutionPolicy Bypass -File "%~dp0test_n8n_webhooks.ps1"

echo.
echo ────────────────────────────────────────────────────────
echo [INFO] Test completed!
echo.

pause

