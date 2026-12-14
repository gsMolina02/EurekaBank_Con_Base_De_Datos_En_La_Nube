@echo off
chcp 65001 >nul
title EurekaBank RESTful .NET - Cliente de Escritorio (GR08)
set "PROJ=%~dp0CLIESC_EuBank_RESTDOTNET_GR08"
set "APP_DIR=%PROJ%\bin\Debug\net10.0-windows"

echo ============================================================================
echo   EUREKABANK RESTFUL .NET - CLIENTE DE ESCRITORIO WINDOWS FORMS (GRUPO 08)
set "SERVIDOR_USUARIO=%APPDATA%\EurekaBankGR08\servidor_TG24_REST_DOTNET.txt"
if exist "%SERVIDOR_USUARIO%" (
    for /f "usebackq tokens=*" %%a in ("%SERVIDOR_USUARIO%") do echo   Servidor REST ^(guardado en este equipo^): %%a
) else if exist "%~dp0..\servidor_ip.txt" (
    for /f "usebackq tokens=*" %%a in ("%~dp0..\servidor_ip.txt") do echo   Servidor REST: %%a
)
echo   Para cambiarlo use la opcion "Cambiar servidor" del cliente.
echo ============================================================================
echo.

rem Compila siempre que exista el SDK: dotnet build es incremental y asi se aplican los cambios de un git pull
where dotnet >nul 2>&1
if errorlevel 1 (
    if not exist "%APP_DIR%\CLIESC_EuBank_RESTDOTNET_GR08.exe" (
        echo [ERROR] No se encontro el SDK de .NET 10 ^(dotnet^) para compilar el cliente.
        pause
        exit /b 1
    )
) else (
    echo [INFO] Compilando Cliente de Escritorio con dotnet build ^(solo lo que cambio^)...
    dotnet build "%PROJ%\CLIESC_EuBank_RESTDOTNET_GR08.sln" -v q -nologo
)

if exist "%APP_DIR%\CLIESC_EuBank_RESTDOTNET_GR08.exe" (
    cd /d "%APP_DIR%"
    start "" "CLIESC_EuBank_RESTDOTNET_GR08.exe"
) else (
    echo [ERROR] No se encontro el ejecutable en: "%APP_DIR%\CLIESC_EuBank_RESTDOTNET_GR08.exe"
    pause
)
