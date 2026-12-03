@echo off
chcp 65001 >nul
title EurekaBank SOAP Java - Iniciar Servidor (Payara -> AWS RDS)
set "ROOT=%~dp0"
set "PROY=%ROOT%WS_EurekaBank_SOAP"
set "WEBPROY=%ROOT%..\04. CLIWEB\SoapClienteWeb"
set "WSDL_URL=http://localhost:8080/WS_EurekaBank_SOAP/WSEurekaBank?wsdl"

echo ============================================================================
echo   INICIANDO SERVIDOR SOAP JAVA EUREKABANK (GRUPO 08)
echo   Puerto HTTP Local: 8080 ^| Base de Datos: AWS RDS for MySQL 8.0 (3306)
echo   Autores: Gustavo Molina y Daniela Tituana - NRC 36883
echo ============================================================================
echo.

set "PAYARA_HOME="
if exist "C:\payara-7.2026.9\payara7\bin\asadmin.bat" set "PAYARA_HOME=C:\payara-7.2026.9\payara7"
if exist "C:\Program Files\payara-7.2026.9\payara7\bin\asadmin.bat" set "PAYARA_HOME=C:\Program Files\payara-7.2026.9\payara7"
if exist "C:\payara7\bin\asadmin.bat" set "PAYARA_HOME=C:\payara7"
if defined PAYARA_HOME goto :payara_ok

echo ============================================================================
echo   [AVISO IMPORTANTE - ROL DE ESTA COMPUTADORA]
echo ============================================================================
echo   No se encontro Payara Server 7 instalado en este equipo.
echo   Esta computadora esta configurada para actuar como CLIENTE.
echo.
echo   - El SERVIDOR SOAP debe ejecutarse en la COMPUTADORA 1
echo   - Para conectar esta computadora al servidor remoto, regresa al menu
echo     y elige CONFIG IP para ingresar la IP o URL del servidor.
echo ============================================================================
echo.
pause
exit /b

:payara_ok
set "ASADMIN_EXE=%PAYARA_HOME%\bin\asadmin.bat"
set "MODS=%PAYARA_HOME%\glassfish\modules"

echo [1/4] Verificando conexion configurada hacia AWS RDS MySQL...
set "ACCESODB=%PROY%\src\java\ec\edu\monster\db\AccesoDB.java"
powershell -NoProfile -Command "$h = $env:EUREKABANK_RDS_HOST; if (-not $h) { $src = Get-Content -LiteralPath '%ACCESODB%' -Raw; $q = [char]34; if ($src -match ('DEFAULT_HOST\s*=\s*' + $q + '([^' + $q + ']+)' + $q)) { $h = $matches[1] } }; Write-Host ('      Host BD: ' + $h); if (-not $h -or $h -like 'PENDIENTE*') { Write-Host '      [AVISO] Aun no has configurado el endpoint de AWS RDS. Ejecuta CONFIGURAR_AWS_RDS.bat' -ForegroundColor Yellow } else { $t = Test-NetConnection -ComputerName $h -Port 3306 -WarningAction SilentlyContinue; if ($t.TcpTestSucceeded) { Write-Host '      [OK] Puerto 3306 accesible.' -ForegroundColor Green } else { Write-Host '      [AVISO] No responde el puerto 3306 (revisa Security Group / estado de la instancia).' -ForegroundColor Yellow } }"
echo.

echo [2/4] Verificando que existan los WAR (si faltan se compilan con javac)...
call :buscar_java
if not exist "%PROY%\dist\WS_EurekaBank_SOAP.war" call :compilar_servidor
if not exist "%WEBPROY%\dist\SoapClienteWeb.war" call :compilar_web
echo.

echo [3/4] Verificando servidor de aplicaciones Payara Server 7...
netstat -ano | findstr :8080 | findstr LISTENING >nul 2>&1
if errorlevel 1 (
    echo       Iniciando dominio domain1 en Payara Server 7...
    call "%ASADMIN_EXE%" start-domain domain1
) else (
    echo       Payara Server 7 ya se encuentra en ejecucion en el puerto 8080.
)
echo.

echo [4/4] Desplegando servicio SOAP y Cliente Web...
if exist "%PROY%\dist\WS_EurekaBank_SOAP.war" (
    call "%ASADMIN_EXE%" deploy --force=true --contextroot /WS_EurekaBank_SOAP --name WS_EurekaBank_SOAP "%PROY%\dist\WS_EurekaBank_SOAP.war"
) else (
    echo       [ERROR] No se pudo generar WS_EurekaBank_SOAP.war. Compilelo en NetBeans ^(Clean and Build^).
)
if exist "%WEBPROY%\dist\SoapClienteWeb.war" (
    call "%ASADMIN_EXE%" deploy --force=true --contextroot /SoapClienteWeb --name SoapClienteWeb "%WEBPROY%\dist\SoapClienteWeb.war"
) else (
    echo       [AVISO] No se pudo generar SoapClienteWeb.war. Compilelo en NetBeans ^(Clean and Build^).
)
powershell -NoProfile -Command "for($i=0;$i -lt 20;$i++){ try { $r=Invoke-WebRequest '%WSDL_URL%' -UseBasicParsing -TimeoutSec 3; if($r.StatusCode -eq 200){ Write-Host '      [OK] WSDL publicado y activo.' -ForegroundColor Green; exit 0 } } catch {}; Start-Sleep -Seconds 2 }; Write-Host '      [AVISO] El WSDL aun no responde. Revise el log de Payara.' -ForegroundColor Yellow"

echo.
echo ============================================================================
echo   SERVIDOR SOAP INICIADO
echo   - WSDL         : %WSDL_URL%
echo   - Endpoint     : http://localhost:8080/WS_EurekaBank_SOAP/WSEurekaBank
echo   - Cliente Web  : http://localhost:8080/SoapClienteWeb/Login.jsp
echo   - Admin Console: http://localhost:4848
echo ============================================================================
echo Abriendo el WSDL en el navegador...
start "" "%WSDL_URL%"
echo Servidor en ejecucion. No cierres esta ventana mientras uses el sistema.
pause
exit /b 0

:: ---------------------------------------------------------------------------
:buscar_java
set "JAVAC_CMD="
set "JAR_CMD="
where javac >nul 2>&1
if not errorlevel 1 (
    set "JAVAC_CMD=javac"
    set "JAR_CMD=jar"
    goto :eof
)
if defined JAVA_HOME if exist "%JAVA_HOME%\bin\javac.exe" (
    set "JAVAC_CMD=%JAVA_HOME%\bin\javac.exe"
    set "JAR_CMD=%JAVA_HOME%\bin\jar.exe"
    goto :eof
)
for /d %%i in ("%ProgramFiles%\Eclipse Adoptium\jdk-21*" "%ProgramFiles%\Java\jdk-21*" "%ProgramFiles%\Eclipse Adoptium\jdk*" "%ProgramFiles%\Java\jdk*") do (
    if not defined JAVAC_CMD if exist "%%~i\bin\javac.exe" (
        set "JAVAC_CMD=%%~i\bin\javac.exe"
        set "JAR_CMD=%%~i\bin\jar.exe"
    )
)
goto :eof

:compilar_servidor
echo       Compilando WS_EurekaBank_SOAP.war...
if not defined JAVAC_CMD (
    echo       [ERROR] No se encontro javac ^(JDK 21^).
    goto :eof
)
pushd "%PROY%"
if exist build\web rmdir /s /q build\web
mkdir build\web\WEB-INF\classes >nul 2>&1
if not exist dist mkdir dist
xcopy /e /i /q /y web build\web >nul
rem MASHUP: Hibernate/JPA lee META-INF\persistence.xml desde WEB-INF\classes
mkdir build\web\WEB-INF\classes\META-INF >nul 2>&1
copy /y src\conf\persistence.xml build\web\WEB-INF\classes\META-INF\ >nul
powershell -NoProfile -Command "Get-ChildItem src\java -Recurse -Filter *.java | ForEach-Object { [char]34 + ($_.FullName -replace '\\','/') + [char]34 } | Set-Content -Encoding ascii build\fuentes.txt"
"%JAVAC_CMD%" -encoding UTF-8 --release 21 -cp "%MODS%\jakarta.jws-api.jar;%MODS%\jakarta.xml.ws-api.jar;%MODS%\jakarta.xml.bind-api.jar;%MODS%\jakarta.persistence-api.jar;web\WEB-INF\lib\*" -d build\web\WEB-INF\classes @build\fuentes.txt
if errorlevel 1 (
    echo       [ERROR] Fallo la compilacion del servidor.
    popd
    goto :eof
)
"%JAR_CMD%" cf dist\WS_EurekaBank_SOAP.war -C build\web .
popd
echo       [OK] dist\WS_EurekaBank_SOAP.war generado.
goto :eof

:compilar_web
echo       Compilando SoapClienteWeb.war...
if not defined JAVAC_CMD (
    echo       [ERROR] No se encontro javac ^(JDK 21^).
    goto :eof
)
pushd "%WEBPROY%"
if exist build\web rmdir /s /q build\web
mkdir build\web\WEB-INF\classes >nul 2>&1
if not exist dist mkdir dist
xcopy /e /i /q /y web build\web >nul
powershell -NoProfile -Command "Get-ChildItem src\java -Recurse -Filter *.java | ForEach-Object { [char]34 + ($_.FullName -replace '\\','/') + [char]34 } | Set-Content -Encoding ascii build\fuentes.txt"
"%JAVAC_CMD%" -encoding UTF-8 --release 21 -cp "%MODS%\jakarta.servlet-api.jar;web\WEB-INF\lib\*" -d build\web\WEB-INF\classes @build\fuentes.txt
if errorlevel 1 (
    echo       [ERROR] Fallo la compilacion del cliente web.
    popd
    goto :eof
)
"%JAR_CMD%" cf dist\SoapClienteWeb.war -C build\web .
popd
echo       [OK] dist\SoapClienteWeb.war generado.
goto :eof
