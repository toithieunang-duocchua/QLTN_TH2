@echo off
echo Dang build QLTN...
echo.

"C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" QLTN.sln /p:Configuration=Debug /v:minimal /t:Build

if %errorlevel% equ 0 (
    echo.
    echo BUILD THANH CONG!
    echo.
    echo Chay app:
    start "" "bin\Debug\QLTN.exe"
) else (
    echo.
    echo BUILD THAT BAI!
    echo Vui long dong Visual Studio neu dang mo, roi chay lai.
)

pause

