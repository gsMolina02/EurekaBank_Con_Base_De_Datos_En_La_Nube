@echo off
chcp 65001 >nul
title EurekaBank RESTful .NET - Cliente de Escritorio (GR08)
set "PROJ=%~dp0CLIESC_EuBank_RESTDOTNET_GR08"
set "APP_DIR=%PROJ%\bin\Debug\net10.0-windows"

echo ============================================================================
echo   EUREKABANK RESTFUL .NET - CLIENTE DE ESCRITORIO WINDOWS FORMS (GRUPO 08)
if exist "%~dp0..\servidor_ip.txt" (
    for /f "usebackq tokens=*" %%a in ("%~dp0..\servidor_ip.txt") do echo   Servidor REST: %%a
)
echo ============================================================================
echo.

if not exist "%APP_DIR%\CLIESC_EuBank_RESTDOTNET_GR08.exe" (
    where dotnet >nul 2>&1
    if errorlevel 1 (
        echo [ERROR] No se encontro el SDK de .NET 10 ^(dotnet^) para compilar el cliente.
        pause
        exit /b 1
    )
    echo [INFO] Compilando Cliente de Escritorio con dotnet build...
    dotnet build "%PROJ%\CLIESC_EuBank_RESTDOTNET_GR08.sln"
)

if exist "%APP_DIR%\CLIESC_EuBank_RESTDOTNET_GR08.exe" (
    cd /d "%APP_DIR%"
    start "" "CLIESC_EuBank_RESTDOTNET_GR08.exe"
) else (
    echo [ERROR] No se encontro el ejecutable en: "%APP_DIR%\CLIESC_EuBank_RESTDOTNET_GR08.exe"
    pause
)
