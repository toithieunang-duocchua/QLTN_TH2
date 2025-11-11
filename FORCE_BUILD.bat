@echo off
echo Dang dong tat ca process...
taskkill /F /IM QLTN.exe >nul 2>&1
taskkill /F /IM msvsmon.exe >nul 2>&1
taskkill /F /FI "IMAGENAME eq vgc.exe" >nul 2>&1

echo Doi 3 giay...
timeout /t 3 /nobreak >nul

echo Xoa file cu...
del /F /Q "bin\Debug\QLTN.exe" >nul 2>&1
del /F /Q "bin\Debug\*.pdb" >nul 2>&1

echo Doi them 2 giay...
timeout /t 2 /nobreak >nul

echo Dang build...
"C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" QLTN.sln /p:Configuration=Debug /t:Build /v:minimal /nologo

if %ERRORLEVEL% EQU 0 (
    echo.
    echo [THANH CONG] Build hoan tat!
    echo.
    echo Chay app: bin\Debug\QLTN.exe
) else (
    echo.
    echo [LOI] Build that bai!
    echo Vui long dong Visual Studio va thu lai.
)

pause

