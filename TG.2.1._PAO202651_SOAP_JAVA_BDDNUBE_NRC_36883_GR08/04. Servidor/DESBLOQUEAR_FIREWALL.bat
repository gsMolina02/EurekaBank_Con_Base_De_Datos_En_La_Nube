@echo off
chcp 65001 >nul
title Desbloquear Red y Firewall - EurekaBank SOAP Java (GR08)

:: Verificar permisos de Administrador
fltmc >nul 2>&1
if %errorlevel% neq 0 (
    cls
    echo ============================================================================
    echo   [!] ATENCION: SE REQUIEREN PERMISOS DE ADMINISTRADOR
    echo ============================================================================
    echo.
    echo   Para abrir los puertos de red en Windows correctamente:
    echo.
    echo   1. Cierre esta ventana.
    echo   2. Haga CLIC DERECHO sobre este archivo:
    echo      DESBLOQUEAR_FIREWALL.bat
    echo   3. Seleccione: "Ejecutar como administrador"
    echo.
    echo ============================================================================
    pause
    exit /b
)

echo ============================================================================
echo   DESBLOQUEANDO CONEXION POR RED LOCAL PARA OTRAS COMPUTADORAS (GRUPO 08)
echo ============================================================================
echo.

:: IP de la tarjeta Wi-Fi; si no hay, la primera IPv4 privada
set "LOCAL_IP="
for /f "tokens=*" %%a in ('powershell -NoProfile -Command "$ip = (Get-NetIPAddress -InterfaceAlias 'Wi-Fi' -AddressFamily IPv4 -ErrorAction SilentlyContinue | Select-Object -First 1).IPAddress; if (-not $ip) { $ip = (Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -match '^(10\.|192\.168\.|172\.(1[6-9]|2[0-9]|3[01])\.)' } | Select-Object -First 1).IPAddress }; $ip"') do (
    set "LOCAL_IP=%%a"
)
if "%LOCAL_IP%"=="" set "LOCAL_IP=localhost"

echo [1/3] Direccion IP de este servidor: %LOCAL_IP%
echo.

echo [2/3] Abriendo en el Firewall los puertos 8080 (SOAP / Web) y 3306 (MySQL)...
powershell -NoProfile -Command "Get-NetConnectionProfile | Set-NetConnectionProfile -NetworkCategory Private" >nul 2>&1
netsh advfirewall firewall delete rule name="EurekaBank_SOAP_8080" >nul 2>&1
netsh advfirewall firewall add rule name="EurekaBank_SOAP_8080" dir=in action=allow protocol=TCP localport=8080 profile=any >nul 2>&1
netsh advfirewall firewall delete rule name="EurekaBank_MySQL_3306" >nul 2>&1
netsh advfirewall firewall add rule name="EurekaBank_MySQL_3306" dir=in action=allow protocol=TCP localport=3306 profile=any >nul 2>&1
echo       [OK] Puertos 8080 y 3306 habilitados correctamente.
echo.

echo [3/3] Configurando clientes locales...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\CONFIGURAR_IP_CLIENTES.ps1" -NuevaIP "%LOCAL_IP%"

echo.
echo ============================================================================
echo   LISTO: EL SERVIDOR YA ES VISIBLE POR IP EN LA RED LOCAL
echo.
echo   Tu IP de Servidor es: %LOCAL_IP%
echo.
echo   EN LA OTRA LAPTOP:
echo   1. Navegador : http://%LOCAL_IP%:8080/SoapClienteWeb/Login.jsp
echo   2. WSDL      : http://%LOCAL_IP%:8080/WS_EurekaBank_SOAP/WSEurekaBank?wsdl
echo   3. Escritorio / Consola: ejecuta CAMBIAR_IP_SERVIDOR.bat %LOCAL_IP%
echo ============================================================================
echo.
pause
