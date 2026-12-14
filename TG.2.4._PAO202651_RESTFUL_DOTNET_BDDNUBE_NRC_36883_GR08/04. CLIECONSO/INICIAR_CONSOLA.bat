@echo off
chcp 65001 >nul
title EurekaBank RESTful .NET - Cliente de Consola (GR08)
set "PROJ=%~dp0CLICON_EuBank_RESTDOTNET_GR08\CLICON_EuBank_RESTDOTNET_GR08"
set "APP_DIR=%PROJ%\bin\Debug\net10.0"

echo ============================================================================
echo   EUREKABANK RESTFUL .NET - CLIENTE DE CONSOLA (GRUPO 08)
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
if not errorlevel 1 (
    echo [INFO] Compilando Cliente de Consola ^(solo lo que cambio^)...
    dotnet build "%~dp0CLICON_EuBank_RESTDOTNET_GR08\CLICON_EuBank_RESTDOTNET_GR08.sln" -v q -nologo
)

if exist "%APP_DIR%\CLICON_EuBank_RESTDOTNET_GR08.exe" (
    cd /d "%APP_DIR%"
    "CLICON_EuBank_RESTDOTNET_GR08.exe"
    pause
) else (
    echo [ERROR] No se encontro el ejecutable en: "%APP_DIR%\CLICON_EuBank_RESTDOTNET_GR08.exe"
    pause
)
