@echo off
chcp 65001 >nul
title EurekaBank RESTful .NET - Cliente Movil MAUI (GR08)
echo ============================================================================
echo   EUREKABANK RESTFUL .NET - CLIENTE MOVIL .NET MAUI (GRUPO 08)
echo   API REST: puerto 5000 ^| Portal Web: puerto 5250
echo ============================================================================
echo.

if exist "%LOCALAPPDATA%\Android\Sdk" (
    set "ANDROID_SDK_ROOT=%LOCALAPPDATA%\Android\Sdk"
    set "PATH=%LOCALAPPDATA%\Android\Sdk\platform-tools;%PATH%"
)

set "MAUI_SLN_DIR=%~dp0CLIMOV_EurekaBank_RESTDOTNET_GR08"
set "MAUI_DIR=%MAUI_SLN_DIR%\CLIMOV_EurekaBank_RESTDOTNET_GR08"
if not exist "%MAUI_DIR%" (
    echo [ERROR] No se encontro la carpeta del cliente MAUI en:
    echo         "%MAUI_DIR%"
    pause
    exit /b 1
)
cd /d "%MAUI_DIR%"

:: 1. Detectar dispositivos ADB y redirigir puertos (localhost del celular -> esta PC)
echo [1/2] Detectando dispositivos Android...
where adb >nul 2>&1
if %errorlevel% equ 0 (
    adb devices
    adb reverse tcp:5000 tcp:5000 >nul 2>&1
    adb reverse tcp:5250 tcp:5250 >nul 2>&1
    echo       Puertos 5000 ^(API REST^) y 5250 ^(Web^) redirigidos con adb reverse.
) else (
    echo       [AVISO] adb no esta en el PATH o no se detecto Android SDK.
)
echo.
echo [2/2] Servidor configurado en la app: ver BaseUrl en Services\EurekaBankClient.cs
echo       ^(con adb reverse funciona http://localhost:5000^)
echo.

echo ============================================================================
echo   OPCIONES DISPONIBLES:
echo   [1] Compilar y ejecutar en celular conectado (dotnet build -t:Run)
echo   [2] Compilar APK Release (dotnet publish)
echo   [3] Abrir solucion en Visual Studio
echo   [4] Configurar IP / URL del servidor
echo   [5] Conectar celular inalambrico por Wi-Fi
echo ============================================================================
echo.
set /p op="Seleccione una opcion (1-5): "

if "%op%"=="1" (
    echo.
    echo Compilando y ejecutando en dispositivo Android...
    dotnet build -t:Run -f net10.0-android
    pause
    goto :fin
)

if "%op%"=="2" (
    echo.
    echo Generando APK...
    dotnet publish -f net10.0-android -c Release
    echo.
    echo APK generado en la carpeta de salida indicada arriba ^(%%TEMP%%\EurekaMaui\REST\bin^).
    pause
    goto :fin
)

if "%op%"=="3" (
    start "" "%MAUI_SLN_DIR%\CLIMOV_EurekaBank_RESTDOTNET_GR08.sln"
    goto :fin
)

if "%op%"=="4" (
    call "%~dp0..\CAMBIAR_IP_SERVIDOR.bat"
    goto :fin
)

if "%op%"=="5" (
    call "%~dp0CONECTAR_CELULAR_WIFI.bat"
    goto :fin
)

:fin
