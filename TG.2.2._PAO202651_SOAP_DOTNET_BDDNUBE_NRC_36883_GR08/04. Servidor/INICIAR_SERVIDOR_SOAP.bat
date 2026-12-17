@echo off
chcp 65001 >nul
title EurekaBank SOAP .NET - Servidor WCF (Puerto 62278 -> AWS RDS SQL Server)
echo ============================================================================
echo   INICIANDO SERVIDOR SOAP WCF EUREKABANK (GRUPO 08)
echo   Puerto Local: 62278 ^| Base de Datos: AWS RDS for SQL Server (eurekabank)
echo ============================================================================
echo.

:: 1. Verificar configuracion de AWS RDS SQL Server en Web.config
echo [1/2] Verificando conexion configurada hacia AWS RDS SQL Server...
set "WEBCONFIG=%~dp0WS_EuBank_SOAPDOTNET_GR08\WS_EuBank_SOAPDOTNET_GR08\Web.config"
powershell -NoProfile -Command "$cfg = Get-Content '%WEBCONFIG%' -Raw; if ($cfg -match 'Server=([^,;]+)(?:,(\d+))?;') { $h = $matches[1]; $p = if ($matches[2]) { [int]$matches[2] } else { 1433 }; Write-Host ('      Host RDS: ' + $h + ':' + $p); if ($h -like 'PENDIENTE*') { Write-Host '      [AVISO] Aun no has configurado el endpoint real de AWS RDS. Ejecuta CONFIGURAR_AWS_RDS.bat' -ForegroundColor Yellow } else { $t = Test-NetConnection -ComputerName $h -Port $p -WarningAction SilentlyContinue; if ($t.TcpTestSucceeded) { Write-Host ('      [OK] Puerto ' + $p + ' accesible en AWS RDS SQL Server.') -ForegroundColor Green } else { Write-Host ('      [AVISO] No responde el puerto ' + $p + ' en AWS RDS (revisa Security Group / estado de la instancia).') -ForegroundColor Yellow } } }"
echo.

:: 2. Verificar si IIS Express / WCF ya esta activo
echo [2/2] Verificando servicios WCF SOAP en puerto 62278...
powershell -NoProfile -Command "try { $r = (Invoke-WebRequest -Uri 'http://localhost:62278/Services/LoginService.svc' -TimeoutSec 2 -UseBasicParsing).StatusCode; if ($r -eq 200) { exit 0 } else { exit 1 } } catch { exit 1 }" >nul 2>&1
if %errorlevel% equ 0 (
    echo.
    echo ============================================================================
    echo   [OK] EL SERVIDOR SOAP WCF YA SE ENCUENTRA ACTIVO Y RESPONDIENDO
    echo.
    echo   Servicios disponibles:
    echo   - LoginService       : http://localhost:62278/Services/LoginService.svc
    echo   - MovimientosService : http://localhost:62278/Services/MovimientosService.svc
    echo ============================================================================
    echo.
    echo Presione cualquier tecla para cerrar esta ventana.
    pause >nul
    exit /b 0
)

set "IISEXPRESS="
if exist "%ProgramFiles%\IIS Express\iisexpress.exe" set "IISEXPRESS=%ProgramFiles%\IIS Express\iisexpress.exe"
if exist "%ProgramFiles(x86)%\IIS Express\iisexpress.exe" set "IISEXPRESS=%ProgramFiles(x86)%\IIS Express\iisexpress.exe"
if exist "C:\Program Files\IIS Express\iisexpress.exe" set "IISEXPRESS=C:\Program Files\IIS Express\iisexpress.exe"
if exist "C:\Program Files (x86)\IIS Express\iisexpress.exe" set "IISEXPRESS=C:\Program Files (x86)\IIS Express\iisexpress.exe"

if "%IISEXPRESS%"=="" (
    echo [ERROR] No se encontro IIS Express instalado en el equipo.
    echo         Instale IIS Express o Visual Studio con soporte Web.
    pause
    exit /b 1
)

set "PATH_SERVER=%~dp0WS_EuBank_SOAPDOTNET_GR08\WS_EuBank_SOAPDOTNET_GR08"
if not exist "%PATH_SERVER%" (
    echo [ERROR] No se encontro la carpeta del servidor WCF en:
    echo         "%PATH_SERVER%"
    pause
    exit /b 1
)

echo       Ruta del Servicio: %PATH_SERVER%
echo       Ejecutable: %IISEXPRESS%
echo.

echo.
echo   Desde otra laptop de la misma red local, use la IP de este equipo:
powershell -NoProfile -Command "$v = @(Get-NetAdapter | Where-Object { $_.InterfaceDescription -match 'VirtualBox|Hyper-V|VMware|WSL|Loopback' } | ForEach-Object { $_.ifIndex }); Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.AddressState -in 'Preferred','Deprecated' -and $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254.*' -and $_.InterfaceAlias -notlike 'vEthernet*' -and $v -notcontains $_.InterfaceIndex } | ForEach-Object { Write-Host ('   - IP ' + $_.IPAddress + '  ->  http://' + $_.IPAddress + ':5150/Services/LoginService.svc  [' + $_.InterfaceAlias + ']') }"
echo   En consola y escritorio: opcion "Cambiar servidor" y escribir esa IP ^(se usa el puerto 5150^).
echo   IMPORTANTE: abra tambien el portal web ^(04. CLIWEB\INICIAR_WEB.bat^), que reenvia
echo   /Services al servidor WCF; IIS Express solo atiende a este equipo ^(localhost:62278^).
echo   Si no conecta, ejecute 04. Servidor\DESBLOQUEAR_FIREWALL.bat como administrador.
echo.
"%IISEXPRESS%" /path:"%PATH_SERVER%" /port:62278
pause
