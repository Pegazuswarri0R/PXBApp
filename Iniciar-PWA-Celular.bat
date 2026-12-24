@echo off
title Portal Xbox - Servidor PWA (PC e Celular)
echo ===================================================
echo   Portal Xbox (PXB) - Servidor App Mobile / PWA
echo ===================================================
echo.
echo Iniciando servidor em http://0.0.0.0:5180 ...
echo Abra no navegador do PC: http://localhost:5180
echo Ou abra no celular usando o IP Wi-Fi do seu PC:5180
echo.
cd /d "%~dp0PXB.Web"
if exist "%~dp0PXB.Web\bin\Release\net10.0\PXB.Web.exe" (
    "%~dp0PXB.Web\bin\Release\net10.0\PXB.Web.exe" --urls http://0.0.0.0:5180
) else (
    dotnet run -c Release --urls http://0.0.0.0:5180
)
pause
