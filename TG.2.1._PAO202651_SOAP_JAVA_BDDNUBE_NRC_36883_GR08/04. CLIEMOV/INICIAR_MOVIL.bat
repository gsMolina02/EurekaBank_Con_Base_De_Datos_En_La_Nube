@echo off
chcp 65001 >nul
title EurekaBank SOAP Java - Cliente Movil Android ksoap2 (GR08)
echo ============================================================================
echo   EUREKABANK SOAP JAVA - CLIENTE MOVIL ANDROID ksoap2 (GRUPO 08)
echo ============================================================================
echo.

if exist "%LOCALAPPDATA%\Android\Sdk" (
    set "ANDROID_SDK_ROOT=%LOCALAPPDATA%\Android\Sdk"
    set "PATH=%LOCALAPPDATA%\Android\Sdk\platform-tools;%PATH%"
)
:: Gradle necesita un JDK: se usa el que trae Android Studio si no hay JAVA_HOME
if not defined JAVA_HOME if exist "C:\Program Files\Android\Android Studio\jbr\bin\java.exe" set "JAVA_HOME=C:\Program Files\Android\Android Studio\jbr"
cd /d "%~dp0SoapClienteMovil"

:: local.properties con la ruta del SDK (Gradle lo necesita fuera de Android Studio)
if not exist local.properties if defined ANDROID_SDK_ROOT (
    powershell -NoProfile -Command "Set-Content -Encoding ascii -Path 'local.properties' -Value ('sdk.dir=' + ($env:ANDROID_SDK_ROOT -replace '\','/' -replace ':','\:'))"
)

echo [1/2] Detectando dispositivos / emuladores conectados...
adb devices
echo.

echo [2/2] Redirigiendo el puerto 8080 del celular hacia esta laptop...
adb reverse tcp:8080 tcp:8080 >nul 2>&1
if %errorlevel% equ 0 (
    echo       [OK] Puerto 8080 redirigido por USB ^(adb reverse tcp:8080 tcp:8080^).
) else (
    echo       [AVISO] No hay dispositivo conectado por USB / emulador encendido.
)

echo.
echo ============================================================================
echo   OPCIONES DISPONIBLES:
echo   [1] Instalar y ejecutar en el dispositivo conectado (installDebug)
echo   [2] Compilar APK Debug (gradlew assembleDebug)
echo   [3] Abrir proyecto en Android Studio
echo   [4] Configurar IP del servidor (IP de la red local)
echo   [5] Conectar celular 100%% inalambrico por Wi-Fi (sin cables)
echo ============================================================================
echo.
set /p op="Seleccione una opcion (1-5): "

if "%op%"=="1" (
    echo.
    echo Compilando e instalando APK en el dispositivo...
    call gradlew.bat installDebug
    echo Iniciando aplicacion en el telefono...
    adb shell am start -n ec.edu.monster.soapeurekaclient/ec.edu.monster.servicio.LoginActivity
    pause
    goto :fin
)
if "%op%"=="2" (
    echo.
    echo Compilando APK Debug...
    call gradlew.bat assembleDebug
    echo.
    echo APK generado en: app\build\outputs\apk\debug\app-debug.apk
    pause
    goto :fin
)
if "%op%"=="3" (
    echo.
    echo Abriendo proyecto en Android Studio...
    start "" "C:\Program Files\Android\Android Studio\bin\studio64.exe" "%~dp0SoapClienteMovil"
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
