@echo off
chcp 65001 >nul
title EurekaBank RESTful .NET - Cliente de Consola (GR08)
set "PROJ=%~dp0CLICON_EuBank_RESTDOTNET_GR08\CLICON_EuBank_RESTDOTNET_GR08"
set "APP_DIR=%PROJ%\bin\Debug\net10.0"

echo ============================================================================
echo   EUREKABANK RESTFUL .NET - CLIENTE DE CONSOLA (GRUPO 08)
if exist "%~dp0..\servidor_ip.txt" (
    for /f "usebackq tokens=*" %%a in ("%~dp0..\servidor_ip.txt") do echo   Servidor REST: %%a
)
echo ============================================================================
echo.

if not exist "%APP_DIR%\CLICON_EuBank_RESTDOTNET_GR08.exe" (
    echo [INFO] Compilando Cliente de Consola...
    dotnet build "%~dp0CLICON_EuBank_RESTDOTNET_GR08\CLICON_EuBank_RESTDOTNET_GR08.sln"
)

if exist "%APP_DIR%\CLICON_EuBank_RESTDOTNET_GR08.exe" (
    cd /d "%APP_DIR%"
    "CLICON_EuBank_RESTDOTNET_GR08.exe"
    pause
) else (
    echo [ERROR] No se encontro el ejecutable en: "%APP_DIR%\CLICON_EuBank_RESTDOTNET_GR08.exe"
    pause
)
