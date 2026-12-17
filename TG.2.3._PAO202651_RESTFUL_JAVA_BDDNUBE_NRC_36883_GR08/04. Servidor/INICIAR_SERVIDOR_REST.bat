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
for %%I in ("%ASADMIN_EXE%") do set "PAYARA_DOMAIN=%%~dpI..\glassfish\domains\domain1"
call :asegurar_app "http://localhost:8080/Rest_EurekaBank/webresources/coreBancario/cuentas" Rest_EurekaBank "%ROOT%WS_EurekaBank\dist\Rest_EurekaBank.war" "Servicio REST"
call :asegurar_app "http://localhost:8080/RestClienteWeb/Login.jsp" RestClienteWeb "%ROOT%..\04. CLIWEB\RestClienteWeb\dist\RestClienteWeb.war" "Cliente Web"

echo.
echo ============================================================================
echo   SERVIDOR INICIADO CORRECTAMENTE
echo   - Base URI REST : http://localhost:8080/Rest_EurekaBank/webresources/coreBancario
echo   - Cliente Web   : http://localhost:8080/RestClienteWeb/Login.jsp
echo   - Admin Console : http://localhost:4848
echo.
echo   Desde otra laptop de la misma red local, use la IP de este equipo:
powershell -NoProfile -Command "$v = @(Get-NetAdapter | Where-Object { $_.InterfaceDescription -match 'VirtualBox|Hyper-V|VMware|WSL|Loopback' } | ForEach-Object { $_.ifIndex }); Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.AddressState -in 'Preferred','Deprecated' -and $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254.*' -and $_.InterfaceAlias -notlike 'vEthernet*' -and $v -notcontains $_.InterfaceIndex } | ForEach-Object { Write-Host ('   - IP ' + $_.IPAddress + '  ->  http://' + $_.IPAddress + ':8080/RestClienteWeb/Login.jsp  [' + $_.InterfaceAlias + ']') }"
echo   En consola y escritorio: opcion "Cambiar servidor" y escribir esa IP.
echo   Si no conecta, ejecute 04. Servidor\DESBLOQUEAR_FIREWALL.bat como administrador.
echo ============================================================================
echo Abriendo endpoint de prueba en el navegador...
start "" "http://localhost:8080/Rest_EurekaBank/webresources/coreBancario/movimientos/00100001"
echo Servidor en ejecucion. No cierres esta ventana mientras uses el sistema.
pause
exit /b 0
if not exist "%~3" (
    echo       [AVISO] %~4 no responde y no se encontro %~3
    goto :eof
)
echo       [AVISO] %~4 no responde todavia. Redesplegando %~2...
call "%ASADMIN_EXE%" deploy --force=true --contextroot /%~2 --name %~2 "%~3"
powershell -NoProfile -Command "for($i=0;$i -lt 15;$i++){ try { $r=Invoke-WebRequest '%~1' -UseBasicParsing -TimeoutSec 5; if($r.StatusCode -eq 200){ Write-Host '      [OK] %~4 activo.' -ForegroundColor Green; exit 0 } } catch {}; Start-Sleep -Seconds 2 }; Write-Host '      [AVISO] %~4 sigue sin responder. Revise el log de Payara.' -ForegroundColor Yellow"
goto :eof

:: ---------------------------------------------------------------------------
:: Deja una aplicacion desplegada y respondiendo, sin redesplegar si no hace falta.
:: %1 = URL de prueba, %2 = nombre/contexto, %3 = ruta del .war, %4 = descripcion
:: En Windows, redesplegar con --force puede dejar .jar bloqueados en
:: domain1\applications\<app>; Payara los toma como "stale", no copia los .jsp
:: y la aplicacion responde 404. Por eso se limpian esos restos antes de desplegar.
:asegurar_app
set "APP_DIR=%PAYARA_DOMAIN%\applications\%~2"
if not exist "%~3" (
    echo       [AVISO] No se encontro %~3
    goto :eof
)
powershell -NoProfile -Command "$d='%APP_DIR%'; $w='%~3'; if (-not (Test-Path $d)) { exit 1 }; if ((Get-Item $w).LastWriteTime -gt (Get-Item $d).LastWriteTime) { exit 1 }; if (-not (Get-ChildItem $d -Recurse -File | Where-Object { $_.FullName -notlike '*\WEB-INF\*' })) { exit 1 }; for($i=0;$i -lt 5;$i++){ try { if((Invoke-WebRequest '%~1' -UseBasicParsing -TimeoutSec 5).StatusCode -eq 200){ exit 0 } } catch {}; Start-Sleep -Seconds 2 }; exit 1"
if not errorlevel 1 (
    echo       [OK] %~4 ya activo, sin cambios en el .war.
    goto :eof
)
echo       Desplegando %~4 ^(%~2^)...
call "%ASADMIN_EXE%" undeploy %~2 >nul 2>&1
if exist "%APP_DIR%" rmdir /s /q "%APP_DIR%" >nul 2>&1
if exist "%APP_DIR%" (
    echo       Hay archivos bloqueados de una version anterior. Reiniciando Payara para liberarlos...
    call "%ASADMIN_EXE%" stop-domain domain1
    rmdir /s /q "%APP_DIR%" >nul 2>&1
    call "%ASADMIN_EXE%" start-domain domain1
)
call "%ASADMIN_EXE%" deploy --contextroot /%~2 --name %~2 "%~3"
powershell -NoProfile -Command "for($i=0;$i -lt 15;$i++){ try { if((Invoke-WebRequest '%~1' -UseBasicParsing -TimeoutSec 5).StatusCode -eq 200){ Write-Host '      [OK] %~4 activo.' -ForegroundColor Green; exit 0 } } catch {}; Start-Sleep -Seconds 2 }; Write-Host '      [AVISO] %~4 no responde. Revise el log de Payara.' -ForegroundColor Yellow"
goto :eof
