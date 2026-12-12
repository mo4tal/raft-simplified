@echo off
setlocal
title Raft Simplified - Windows Kaldirma Yardimcisi
chcp 65001 >nul
set "PS_SCRIPT=%~dp0install-windows.ps1"
if not exist "%PS_SCRIPT%" (
    echo.
    echo +----------------------------------------------------------------+
    echo ^|  [HATA] install-windows.ps1 bulunamadi!                        ^|
    echo +----------------------------------------------------------------+
    echo ^|  Bu dosyayi dogrudan ZIP penceresinin icinden calistirmis      ^|
    echo ^|  olabilirsiniz. Lutfen su adimlari izleyin:                    ^|
    echo ^|                                                                ^|
    echo ^|  1. ZIP dosyasina sag tiklayip "Tumunu Ayikla..." secin.       ^|
    echo ^|  2. Cikarilan klasoru acin.                                    ^|
    echo ^|  3. KALDIR-WINDOWS.bat dosyasini o klasorden calistirin.       ^|
    echo +----------------------------------------------------------------+
    echo.
    pause
    exit /b 1
)
set "PS_EXE=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
if not exist "%PS_EXE%" set "PS_EXE=powershell"
"%PS_EXE%" -NoProfile -ExecutionPolicy Bypass -File "%PS_SCRIPT%" -Uninstall %*
exit /b %ERRORLEVEL%
