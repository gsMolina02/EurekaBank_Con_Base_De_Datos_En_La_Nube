@echo off
chcp 65001 >nul
title EurekaBank SOAP .NET - Servidor WCF (Puerto 62278 -> AWS RDS)
echo ============================================================================
echo   INICIANDO SERVIDOR SOAP WCF EUREKABANK (GRUPO 08)
echo   Puerto Local: 62278 ^| Base de Datos: AWS RDS for MySQL 8.0 (eurekabank)
echo ============================================================================
echo.

:: 1. Verificar configuracion de AWS RDS en Web.config
echo [1/2] Verificando conexion configurada hacia AWS RDS MySQL...
set "WEBCONFIG=%~dp0WS_EuBank_SOAPDOTNET_GR08\WS_EuBank_SOAPDOTNET_GR08\Web.config"
powershell -NoProfile -Command "$cfg = Get-Content '%WEBCONFIG%' -Raw; if ($cfg -match 'Server=([^;]+);') { $h = $matches[1]; Write-Host ('      Host RDS: ' + $h); if ($h -like 'PENDIENTE*') { Write-Host '      [AVISO] Aun no has configurado el endpoint real de AWS RDS. Ejecuta CONFIGURAR_AWS_RDS.bat' -ForegroundColor Yellow } else { $t = Test-NetConnection -ComputerName $h -Port 3306 -WarningAction SilentlyContinue; if ($t.TcpTestSucceeded) { Write-Host '      [OK] Puerto 3306 accesible en AWS RDS.' -ForegroundColor Green } else { Write-Host '      [AVISO] No responde el puerto 3306 en AWS RDS (revisa Security Group / estado de la instancia).' -ForegroundColor Yellow } } }"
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

"%IISEXPRESS%" /path:"%PATH_SERVER%" /port:62278
pause
