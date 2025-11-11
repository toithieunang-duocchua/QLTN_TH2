@echo off
setlocal
echo ============================================
echo  QLTN - Release Build and Packaging Script
echo ============================================
echo.

REM Resolve repository root (folder of this script)
set "REPO_DIR=%~dp0"
pushd "%REPO_DIR%" >nul

REM Ensure dist directory exists
set "DIST_DIR=%REPO_DIR%dist"
if not exist "%DIST_DIR%" (
    mkdir "%DIST_DIR%"
)

REM Locate MSBuild executable
echo [1/4] Dang tim MSBuild...
set "MSBUILD="
if exist "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" (
    set "MSBUILD=C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
)
if not defined MSBUILD if exist "C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe" (
    set "MSBUILD=C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe"
)
if not defined MSBUILD if exist "C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe" (
    set "MSBUILD=C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe"
)

if not defined MSBUILD (
    echo       ✗ Khong tim thay MSBuild!
    echo.
    echo Vui long cai Visual Studio (hoac cai rieng MSBuild) roi chay lai script nay.
    popd >nul
    exit /b 1
)
echo       ✓ Tim thay MSBuild: %MSBUILD%

REM Build Release configuration
echo.
echo [2/4] Dang build Release...
"%MSBUILD%" "QLTN.csproj" /t:Rebuild /p:Configuration=Release /v:minimal /nologo
if errorlevel 1 (
    echo       ✗ BUILD Release that bai. Vui long xem loi phia tren.
    popd >nul
    exit /b 1
)
echo       ✓ BUILD Release thanh cong.

REM Generate timestamp for package name
echo.
echo [3/4] Dang tao thu muc dong goi...
for /f %%I in ('powershell -NoProfile -Command "(Get-Date).ToString(\"yyyyMMdd_HHmmss\")"') do set "STAMP=%%I"
set "PACKAGE_NAME=QLTN_%STAMP%"
set "PACKAGE_DIR=%DIST_DIR%\%PACKAGE_NAME%"

if exist "%PACKAGE_DIR%" (
    rmdir /s /q "%PACKAGE_DIR%" >nul 2>&1
)
mkdir "%PACKAGE_DIR%"

REM Copy Release artifacts
robocopy "bin\Release" "%PACKAGE_DIR%\Release" /E >nul
set "ROBOCODE=%ERRORLEVEL%"
if %ROBOCODE% GEQ 8 (
    echo       ✗ Khong the copy file tu bin\Release sang %PACKAGE_DIR%.
    popd >nul
    exit /b 1
)
echo       ✓ Da copy file Release vao %PACKAGE_DIR%.

REM Create zip archive
echo.
echo [4/4] Dang tao file ZIP...
set "ZIP_PATH=%DIST_DIR%\%PACKAGE_NAME%.zip"
powershell -NoProfile -Command "Compress-Archive -Path '%PACKAGE_DIR%\Release\*' -DestinationPath '%ZIP_PATH%' -Force" >nul
if errorlevel 1 (
    echo       ✗ Khong the tao file ZIP.
    popd >nul
    exit /b 1
)
echo       ✓ Da tao goi dong goi: %ZIP_PATH%

echo.
echo ============================================
echo  ✓ HOAN TAT DONG GOI RELEASE
echo ============================================
echo.
echo Noi dung phat hanh nam trong:
echo    %PACKAGE_DIR%
echo Va file zip tai:
echo    %ZIP_PATH%
echo.
pause
popd >nul
exit /b 0
