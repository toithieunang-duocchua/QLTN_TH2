@echo off
echo ================================================
echo TAT VGC VA BUILD THANH CONG
echo ================================================
echo.

echo [1/5] Dang dong Visual Studio...
taskkill /F /IM devenv.exe >nul 2>&1

echo [2/5] Dang dong tat ca process lien quan...
taskkill /F /IM QLTN.exe >nul 2>&1
taskkill /F /IM msvsmon.exe >nul 2>&1
taskkill /F /IM ServiceHub.Host.CLR.exe >nul 2>&1
taskkill /F /IM ServiceHub.SettingsHost.exe >nul 2>&1
taskkill /F /IM ServiceHub.IdentityHost.exe >nul 2>&1

echo [3/5] Dang kill vgc.exe (Code Analysis)...
wmic process where "name='vgc.exe'" delete >nul 2>&1

echo [4/5] Doi 3 giay de release file...
timeout /t 3 /nobreak >nul

echo [5/5] Xoa file cu va build lai...
del /F /Q "bin\Debug\QLTN.exe" >nul 2>&1
del /F /Q "bin\Debug\*.pdb" >nul 2>&1
del /F /Q "bin\Debug\*.dll" >nul 2>&1
timeout /t 1 /nobreak >nul

echo.
echo Dang build solution...
echo.
"C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" QLTN.sln /p:Configuration=Debug /t:Clean,Build /v:minimal

if %ERRORLEVEL% EQU 0 (
    echo.
    echo ================================================
    echo [THANH CONG] Build hoan tat!
    echo ================================================
    echo.
    echo Chay app: bin\Debug\QLTN.exe
    echo.
    pause
    start "" "bin\Debug\QLTN.exe"
) else (
    echo.
    echo ================================================
    echo [LOI] Build that bai!
    echo ================================================
    echo.
    echo Giai phap:
    echo 1. Dong TAT CA cua so Visual Studio
    echo 2. Mo Task Manager, tat "vgc.exe" neu con
    echo 3. Chay lai script nay
    echo.
    pause
)

