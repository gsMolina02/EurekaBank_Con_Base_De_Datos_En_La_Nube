@echo off
chcp 65001 >nul
title EurekaBank RESTful .NET - Servidor ASP.NET Core (Puerto 5000 -> AWS RDS SQL Server)
set "ROOT=%~dp0"
echo ============================================================================
echo   INICIANDO SERVIDOR RESTFUL .NET EUREKABANK (GRUPO 08)
echo   Puerto Local: 5000 ^| Base de Datos: AWS RDS for SQL Server (eurekabank)
echo   Autores: Gustavo Molina y Daniela Tituana - NRC 36883
echo ============================================================================
echo.

set "PATH_SERVER=%ROOT%WS_EuBank_RESTDOTNET_GR08\WS_EuBank_RESTDOTNET_GR08"
set "APPSETTINGS=%PATH_SERVER%\appsettings.json"

:: 1. Verificar configuracion de AWS RDS SQL Server (variable de entorno o appsettings.json)
echo [1/3] Verificando conexion configurada hacia AWS RDS SQL Server...
powershell -NoProfile -Command "$cs = $env:EUREKABANK_AWS_CONNECTION_STRING; $src = 'variable de entorno EUREKABANK_AWS_CONNECTION_STRING'; if ([string]::IsNullOrWhiteSpace($cs)) { $cs = (Get-Content '%APPSETTINGS%' -Raw | ConvertFrom-Json).ConnectionStrings.EurekaBankDB; $src = 'appsettings.json' }; Write-Host ('      Origen : ' + $src); if ($cs -match 'Server=([^,;]+)(?:,(\d+))?') { $h = $matches[1]; $p = if ($matches[2]) { [int]$matches[2] } else { 1433 }; Write-Host ('      Host   : ' + $h + ':' + $p); if ($cs -match 'TU_PASSWORD_AWS_RDS') { Write-Host '      [AVISO] La contrasena aun es el placeholder TU_PASSWORD_AWS_RDS. Ejecuta CONFIGURAR_AWS_RDS.bat' -ForegroundColor Yellow }; $t = Test-NetConnection -ComputerName $h -Port $p -WarningAction SilentlyContinue; if ($t.TcpTestSucceeded) { Write-Host ('      [OK] Puerto ' + $p + ' accesible en AWS RDS SQL Server.') -ForegroundColor Green } else { Write-Host ('      [AVISO] No responde el puerto ' + $p + ' (revisa Security Group / estado de la instancia RDS).') -ForegroundColor Yellow } } else { Write-Host '      [AVISO] No se encontro una cadena de conexion valida.' -ForegroundColor Yellow }"
echo.

:: 2. Verificar si el servidor REST ya esta activo
echo [2/3] Verificando servicio REST en puerto 5000...
powershell -NoProfile -Command "try { $r = (Invoke-WebRequest -Uri 'http://localhost:5000/' -TimeoutSec 2 -UseBasicParsing).StatusCode; if ($r -eq 200) { exit 0 } else { exit 1 } } catch { exit 1 }" >nul 2>&1
if %errorlevel% equ 0 (
    echo.
    echo ============================================================================
    echo   [OK] EL SERVIDOR REST .NET YA SE ENCUENTRA ACTIVO Y RESPONDIENDO
    echo.
    echo   Base URI REST : http://localhost:5000/api/coreBancario
    echo   Prueba        : http://localhost:5000/api/coreBancario/cuentas
    echo ============================================================================
    echo.
    echo Presione cualquier tecla para cerrar esta ventana.
    pause >nul
    exit /b 0
)

where dotnet >nul 2>&1
if errorlevel 1 (
    echo [ERROR] No se encontro el SDK de .NET ^(dotnet^) en este equipo.
    echo         Instale el SDK de .NET 10: https://dotnet.microsoft.com/download
    pause
    exit /b 1
)

if not exist "%PATH_SERVER%" (
    echo [ERROR] No se encontro la carpeta del servidor REST en:
    echo         "%PATH_SERVER%"
    pause
    exit /b 1
)

:: 3. Compilar e iniciar Kestrel
echo [3/3] Compilando e iniciando ASP.NET Core Web API (Kestrel)...
echo       Ruta del Servicio: %PATH_SERVER%
echo.
echo ============================================================================
echo   - Base URI REST : http://localhost:5000/api/coreBancario
echo   - Prueba        : http://localhost:5000/api/coreBancario/cuentas
echo.
echo   Desde otra laptop de la misma red local, use la IP de este equipo:
powershell -NoProfile -Command "$v = @(Get-NetAdapter | Where-Object { $_.InterfaceDescription -match 'VirtualBox|Hyper-V|VMware|WSL|Loopback' } | ForEach-Object { $_.ifIndex }); Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.AddressState -in 'Preferred','Deprecated' -and $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254.*' -and $_.InterfaceAlias -notlike 'vEthernet*' -and $v -notcontains $_.InterfaceIndex } | ForEach-Object { Write-Host ('   - IP ' + $_.IPAddress + '  ->  http://' + $_.IPAddress + ':5000/api/coreBancario  [' + $_.InterfaceAlias + ']') }"
echo   En consola y escritorio: opcion "Cambiar servidor" y escribir esa IP. En el movil: http://IP:5000
echo   Si no conecta, ejecute 04. Servidor\DESBLOQUEAR_FIREWALL.bat como administrador.
echo   No cierres esta ventana mientras uses el sistema (Ctrl+C para detener).
echo ============================================================================
echo.

:: Abrir el endpoint de prueba en el navegador cuando Kestrel responda
start "" /b powershell -NoProfile -WindowStyle Hidden -Command "for ($i = 0; $i -lt 30; $i++) { try { $r = Invoke-WebRequest 'http://localhost:5000/' -UseBasicParsing -TimeoutSec 2; if ($r.StatusCode -eq 200) { Start-Process 'http://localhost:5000/api/coreBancario/cuentas'; exit 0 } } catch {}; Start-Sleep -Seconds 2 }"

pushd "%PATH_SERVER%"
dotnet run
popd
pause
