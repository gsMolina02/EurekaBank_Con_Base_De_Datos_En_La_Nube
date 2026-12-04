@echo off
chcp 65001 >nul
title Desbloquear Red y Firewall - EurekaBank RESTful .NET (GR08)

:: Verificar si tiene permisos de Administrador de forma segura sin bucles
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

:: Detectar IP real de la tarjeta Wi-Fi (si no hay Wi-Fi, la primera IPv4 privada)
set "LOCAL_IP="
for /f "tokens=*" %%a in ('powershell -NoProfile -Command "$ip=(Get-NetIPAddress -InterfaceAlias 'Wi-Fi' -AddressFamily IPv4 -ErrorAction SilentlyContinue).IPAddress; if(-not $ip){$ip=(Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -match '^(192\.168|10\.|172\.(1[6-9]|2[0-9]|3[01]))' } | Select-Object -First 1).IPAddress}; $ip"') do (
    set "LOCAL_IP=%%a"
)
if "%LOCAL_IP%"=="" set "LOCAL_IP=192.168.100.15"

echo [1/3] Direccion IP de este servidor: %LOCAL_IP%
echo.

echo [2/3] Configurando perfil de red y reglas del Firewall de Windows...
powershell -NoProfile -Command "Get-NetConnectionProfile | Set-NetConnectionProfile -NetworkCategory Private" >nul 2>&1

netsh advfirewall firewall delete rule name="EurekaBank_REST_5000" >nul 2>&1
netsh advfirewall firewall add rule name="EurekaBank_REST_5000" dir=in action=allow protocol=TCP localport=5000 profile=any >nul 2>&1
netsh advfirewall firewall delete rule name="EurekaBank_CLIWEB_5250" >nul 2>&1
netsh advfirewall firewall add rule name="EurekaBank_CLIWEB_5250" dir=in action=allow protocol=TCP localport=5250 profile=any >nul 2>&1
netsh advfirewall firewall delete rule name="EurekaBank_SQLServer_1433" >nul 2>&1
netsh advfirewall firewall add rule name="EurekaBank_SQLServer_1433" dir=in action=allow protocol=TCP localport=1433 profile=any >nul 2>&1
echo       [OK] Puertos 5000 (API REST), 5250 (Web) y 1433 (SQL Server) habilitados.
echo.

echo [3/3] Configurando clientes locales...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\CONFIGURAR_IP_CLIENTES.ps1" -NuevaIP "%LOCAL_IP%" >nul 2>&1

echo.
echo ============================================================================
echo   LISTO: EL SERVIDOR RESTFUL .NET YA ES VISIBLE POR IP EN LA RED LOCAL
echo.
echo   Tu IP de Servidor es: %LOCAL_IP%
echo.
echo   EN LA OTRA LAPTOP:
echo   1. Abre el navegador y entra a:
echo      http://%LOCAL_IP%:5250/
echo      (API REST: http://%LOCAL_IP%:5000/api/coreBancario/cuentas)
echo.
echo   2. Para Escritorio / Consola en la otra laptop:
echo      Ejecuta: CAMBIAR_IP_SERVIDOR.bat %LOCAL_IP%
echo ============================================================================
echo.
pause
