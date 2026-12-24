@echo off
title Portal Xbox - PXB Desktop
set EXE=%~dp0PXB.Desktop\bin\Release\net10.0-windows\PXBDesktop.exe
if exist "%EXE%" (
    start "" "%EXE%"
) else (
    cd /d "%~dp0PXB.Desktop"
    dotnet run -c Release
)
