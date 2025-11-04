@echo off
echo Dang tat QLTN.exe...
taskkill /F /IM QLTN.exe 2>nul
if %errorlevel% equ 0 (
    echo ✓ Da tat thanh cong QLTN.exe
) else (
    echo - Khong co process QLTN nao dang chay
)
echo.
echo Ban co the build trong Visual Studio bay gio!
pause

