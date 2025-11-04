@echo off
echo ============================================
echo  QLTN - Clean Build Script
echo ============================================
echo.

REM Kill all QLTN processes
echo [1/4] Dang tat tat ca process QLTN...
taskkill /F /IM QLTN.exe 2>nul
if %errorlevel% equ 0 (
    echo       ✓ Da tat QLTN.exe
    timeout /t 1 /nobreak >nul
) else (
    echo       - Khong co process QLTN nao dang chay
)

REM Delete bin and obj folders
echo.
echo [2/4] Dang xoa thu muc bin va obj...
if exist "bin" (
    rmdir /s /q "bin" 2>nul
    echo       ✓ Da xoa thu muc bin
)
if exist "obj" (
    rmdir /s /q "obj" 2>nul
    echo       ✓ Da xoa thu muc obj
)

REM Find MSBuild
echo.
echo [3/4] Dang tim MSBuild...
set MSBUILD=""

REM Try Visual Studio 2022
if exist "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" (
    set MSBUILD="C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
    echo       ✓ Tim thay MSBuild (VS 2022 Community^)
    goto :build
)

if exist "C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe" (
    set MSBUILD="C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe"
    echo       ✓ Tim thay MSBuild (VS 2022 Professional^)
    goto :build
)

REM Try Visual Studio 2019
if exist "C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe" (
    set MSBUILD="C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe"
    echo       ✓ Tim thay MSBuild (VS 2019^)
    goto :build
)

echo       ✗ Khong tim thay MSBuild!
echo.
echo HUONG DAN:
echo 1. Mo Visual Studio
echo 2. Chon Build -^> Clean Solution
echo 3. Chon Build -^> Rebuild Solution
echo 4. Nhan F5 de chay
echo.
pause
exit /b 1

:build
echo.
echo [4/4] Dang build project...
%MSBUILD% "QLTN.csproj" /t:Rebuild /p:Configuration=Debug /v:minimal /nologo

if %errorlevel% equ 0 (
    echo.
    echo ============================================
    echo  ✓ BUILD THANH CONG!
    echo ============================================
    echo.
    echo Dang khoi dong ung dung...
    timeout /t 1 /nobreak >nul
    start "" "bin\Debug\QLTN.exe"
    echo.
    echo ✓ Da khoi dong QLTN.exe
) else (
    echo.
    echo ============================================
    echo  ✗ BUILD THAT BAI!
    echo ============================================
    echo.
    echo Vui long kiem tra loi ben tren va sua code.
)

echo.
pause

