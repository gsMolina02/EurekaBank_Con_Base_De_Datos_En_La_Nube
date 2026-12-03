@echo off
chcp 65001 >nul
title Conectar Celular Inalambrico por Wi-Fi (EurekaBank SOAP GR08)
echo ============================================================================
echo   EUREKABANK SOAP JAVA - CONEXION INALAMBRICA WI-FI (GRUPO 08)
echo ============================================================================
echo.

if exist "%LOCALAPPDATA%\Android\Sdk\platform-tools" (
    set "PATH=%LOCALAPPDATA%\Android\Sdk\platform-tools;%PATH%"
)

echo [1/4] Verificando servicio SOAP en Payara...
powershell -NoProfile -Command "try { $r = Invoke-WebRequest -Uri 'http://127.0.0.1:8080/WS_EurekaBank_SOAP/WSEurekaBank?wsdl' -TimeoutSec 3 -UseBasicParsing; Write-Host '      [OK] Servicio SOAP activo (WSDL publicado).' -ForegroundColor Green } catch { Write-Host '      [AVISO] El servicio SOAP en el puerto 8080 no responde. Ejecute INICIAR_SERVIDOR_SOAP.bat' -ForegroundColor Yellow }"

echo.
echo [2/4] Detectando el celular en la red Wi-Fi (debe estar conectado por USB)...
set "PHONE_IP="
for /f "tokens=2 delims= " %%a in ('adb -d shell ip -f inet addr show wlan0 2^>nul ^| findstr "inet"') do (
    for /f "tokens=1 delims=/" %%b in ("%%a") do set "PHONE_IP=%%b"
)
if "%PHONE_IP%"=="" (
    echo       [ERROR] No se detecto un celular por USB con Wi-Fi activo.
    echo       Conecte el celular por cable con la depuracion USB habilitada.
    pause
    exit /b 1
)
echo       IP del celular en la red Wi-Fi: %PHONE_IP%

echo.
echo [3/4] Activando modo inalambrico TCP/IP y redirigiendo el puerto 8080...
adb -d tcpip 5555 >nul 2>&1
timeout /t 2 >nul
adb connect %PHONE_IP%:5555 >nul 2>&1
adb -s %PHONE_IP%:5555 reverse tcp:8080 tcp:8080 >nul 2>&1
echo       [OK] Puerto 8080 enlazado inalambricamente al celular.

echo.
echo [4/4] Abriendo EurekaBank SOAP en el celular...
adb -s %PHONE_IP%:5555 shell am start -n ec.edu.monster.soapeurekaclient/ec.edu.monster.servicio.LoginActivity >nul 2>&1

echo.
echo ============================================================================
echo   CONEXION INALAMBRICA ACTIVA
echo.
echo   En el celular:
echo   - Servidor configurado: 127.0.0.1:8080 (redirigido a esta laptop)
echo   - Ingrese sus credenciales (ej. MONSTER / MONSTER9) y pulse INICIAR SESION.
echo.
echo   YA PUEDE DESCONECTAR EL CABLE USB.
echo ============================================================================
echo.
pause
