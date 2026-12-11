@echo off
setlocal
chcp 65001 >nul
set "PS_SCRIPT=%~dp0install-windows.ps1"
if not exist "%PS_SCRIPT%" (
    echo [HATA] install-windows.ps1 bulunamadi!
    echo Lutfen once ZIP dosyasina sag tiklayip "Tumunu Ayikla..." ile klasore cikarin
    echo ve ardindan cikarilan klasordeki KALDIR-WINDOWS.bat dosyasini calistirin.
    pause
    exit /b 1
)
set "PS_EXE=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
if not exist "%PS_EXE%" set "PS_EXE=powershell"
"%PS_EXE%" -NoProfile -ExecutionPolicy Bypass -File "%PS_SCRIPT%" -Uninstall %*
exit /b %ERRORLEVEL%
