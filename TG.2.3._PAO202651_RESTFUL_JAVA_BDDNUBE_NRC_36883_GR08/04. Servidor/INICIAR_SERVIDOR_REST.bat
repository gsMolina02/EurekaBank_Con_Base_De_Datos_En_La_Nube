@echo off
chcp 65001 >nul
title EurekaBank RESTful Java - Iniciar Servidor (Payara -> AWS RDS)
set "ROOT=%~dp0"

echo ============================================================================
echo   INICIANDO SERVIDOR RESTFUL JAVA EUREKABANK (GRUPO 08)
echo   Puerto HTTP Local: 8080 ^| Base de Datos: AWS RDS for MySQL 8.0 (3306)
echo   Autores: Gustavo Molina y Daniela Tituana - NRC 36883
echo ============================================================================
echo.

set "ASADMIN_EXE="
if exist "C:\payara-7.2026.9\payara7\bin\asadmin.bat" set "ASADMIN_EXE=C:\payara-7.2026.9\payara7\bin\asadmin.bat"
if exist "C:\payara7\bin\asadmin.bat" set "ASADMIN_EXE=C:\payara7\bin\asadmin.bat"
if exist "C:\Program Files\payara-7.2026.9\payara7\bin\asadmin.bat" set "ASADMIN_EXE=C:\Program Files\payara-7.2026.9\payara7\bin\asadmin.bat"

if defined ASADMIN_EXE goto :payara_ok

echo ============================================================================
echo   [AVISO IMPORTANTE - ROL DE ESTA COMPUTADORA]
echo ============================================================================
echo   No se encontro Payara Server instalado en este equipo.
echo   Esta computadora esta configurada para actuar como CLIENTE.
echo.
echo   - El SERVIDOR backend debe ejecutarse en la COMPUTADORA 1
echo   - Para conectar esta computadora al servidor remoto, regresa al menu
echo     y presiona [8] CONFIG IP para ingresar la IP o URL del Servidor.
echo ============================================================================
echo.
pause
exit /b

:payara_ok

echo [1/3] Verificando conexion configurada hacia AWS RDS MySQL...
set "ACCESODB=%ROOT%WS_EurekaBank\src\java\ec\edu\monster\db\AccesoDB.java"
powershell -NoProfile -Command "$src = Get-Content '%ACCESODB%' -Raw; if ($src -match 'DEFAULT_HOST\s*=\s*\"([^\"]+)\"') { $h = $matches[1]; Write-Host ('      Host RDS: ' + $h); if ($h -like 'PENDIENTE*') { Write-Host '      [AVISO] Aun no has configurado el endpoint real de AWS RDS. Ejecuta CONFIGURAR_AWS_RDS.bat' -ForegroundColor Yellow } else { $t = Test-NetConnection -ComputerName $h -Port 3306 -WarningAction SilentlyContinue; if ($t.TcpTestSucceeded) { Write-Host '      [OK] Puerto 3306 accesible en AWS RDS.' -ForegroundColor Green } else { Write-Host '      [AVISO] No responde el puerto 3306 en AWS RDS (revisa Security Group / estado de la instancia).' -ForegroundColor Yellow } } }"
echo.

echo [2/3] Verificando servidor de aplicaciones Payara Server 7...
netstat -ano | findstr :8080 | findstr LISTENING >nul 2>&1
if errorlevel 1 (
    echo       Iniciando dominio domain1 en Payara Server 7...
    call "%ASADMIN_EXE%" start-domain domain1
    echo       Esperando a que Payara termine de cargar aplicaciones...
    powershell -NoProfile -Command "for($i=0;$i -lt 25;$i++){ try { $r=Invoke-WebRequest 'http://localhost:8080/Rest_EurekaBank/webresources/coreBancario/cuentas' -UseBasicParsing -TimeoutSec 2; if($r.StatusCode -eq 200){ Write-Host '      [OK] Rest_EurekaBank cargado y activo.' -ForegroundColor Green; exit 0 } } catch {}; Start-Sleep -Seconds 2 }"
) else (
    echo       Payara Server 7 ya se encuentra en ejecucion en el puerto 8080.
)
echo.

echo [3/3] Verificando despliegue de servicios RESTful y Cliente Web...
powershell -NoProfile -Command "try { $r=Invoke-WebRequest 'http://localhost:8080/Rest_EurekaBank/webresources/coreBancario/cuentas' -UseBasicParsing -TimeoutSec 3; if($r.StatusCode -eq 200){ exit 0 } else { exit 1 } } catch { exit 1 }"
if errorlevel 1 (
    if exist "%ROOT%WS_EurekaBank\dist\Rest_EurekaBank.war" (
        echo       Desplegando Rest_EurekaBank.war...
        pushd "%ROOT%WS_EurekaBank\dist"
        call "%ASADMIN_EXE%" undeploy Rest_EurekaBank >nul 2>&1
        call "%ASADMIN_EXE%" deploy --force=true --contextroot /Rest_EurekaBank --name Rest_EurekaBank Rest_EurekaBank.war
        popd
    ) else (
        echo       [AVISO] Compila primero WS_EurekaBank en NetBeans para generar dist\Rest_EurekaBank.war
    )
) else (
    echo       [OK] Servicio REST Rest_EurekaBank ya activo en puerto 8080.
)

powershell -NoProfile -Command "try { $r=Invoke-WebRequest 'http://localhost:8080/RestClienteWeb/Login.jsp' -UseBasicParsing -TimeoutSec 3; if($r.StatusCode -eq 200){ exit 0 } else { exit 1 } } catch { exit 1 }"
if errorlevel 1 (
    if exist "%ROOT%..\04. CLIWEB\RestClienteWeb\dist\RestClienteWeb.war" (
        echo       Desplegando RestClienteWeb.war...
        pushd "%ROOT%..\04. CLIWEB\RestClienteWeb\dist"
        call "%ASADMIN_EXE%" undeploy RestClienteWeb >nul 2>&1
        call "%ASADMIN_EXE%" deploy --force=true --contextroot /RestClienteWeb --name RestClienteWeb RestClienteWeb.war
        popd
    )
) else (
    echo       [OK] Cliente Web RestClienteWeb ya activo en puerto 8080.
)

echo.
echo ============================================================================
echo   SERVIDOR INICIADO CORRECTAMENTE
echo   - Base URI REST : http://localhost:8080/Rest_EurekaBank/webresources/coreBancario
echo   - Cliente Web   : http://localhost:8080/RestClienteWeb/Login.jsp
echo   - Admin Console : http://localhost:4848
echo ============================================================================
echo Abriendo endpoint de prueba en el navegador...
start "" "http://localhost:8080/Rest_EurekaBank/webresources/coreBancario/movimientos/00100001"
echo Servidor en ejecucion. No cierres esta ventana mientras uses el sistema.
pause
