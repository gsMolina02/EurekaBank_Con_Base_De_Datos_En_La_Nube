@echo off
chcp 65001 >nul
title EurekaBank SOAP Java - Cliente de Escritorio Swing (GR08)
cd /d "%~dp0SoapClienteEscritorio"

echo ============================================================================
echo   EUREKABANK SOAP JAVA - CLIENTE DE ESCRITORIO SWING (GRUPO 08)
echo   Servidor: ver servidor_ip.txt en la carpeta del proyecto principal
echo ============================================================================
echo.

set "JAVA_CMD="
set "JAVAC_CMD="

where java >nul 2>&1
if not errorlevel 1 set "JAVA_CMD=java"
where javac >nul 2>&1
if not errorlevel 1 set "JAVAC_CMD=javac"
if defined JAVA_CMD goto :java_ok

if defined JAVA_HOME (
    if exist "%JAVA_HOME%\bin\java.exe" set "JAVA_CMD=%JAVA_HOME%\bin\java.exe"
    if exist "%JAVA_HOME%\bin\javac.exe" set "JAVAC_CMD=%JAVA_HOME%\bin\javac.exe"
)
if defined JAVA_CMD goto :java_ok

for /d %%i in ("%ProgramFiles%\Eclipse Adoptium\jdk-21*" "%ProgramFiles%\Java\jdk-21*" "%ProgramFiles%\Eclipse Adoptium\jdk*" "%ProgramFiles%\Java\jdk*") do (
    if not defined JAVA_CMD if exist "%%~i\bin\java.exe" (
        set "JAVA_CMD=%%~i\bin\java.exe"
        set "JAVAC_CMD=%%~i\bin\javac.exe"
    )
)
if defined JAVA_CMD goto :java_ok

echo ============================================================================
echo   [ERROR] No se encontro Java instalado ni configurado en el PATH.
echo   Instale el JDK 21 (Eclipse Temurin u Oracle) y vuelva a intentarlo.
echo ============================================================================
pause
exit /b 1

:java_ok
if not exist "dist\SoapClienteEscritorio.jar" goto :compilar
rem Recompila si alguna fuente es mas nueva que el .jar (por ejemplo, despues de un git pull)
powershell -NoProfile -Command "$j=(Get-Item 'dist\SoapClienteEscritorio.jar').LastWriteTime; if (Get-ChildItem src -Recurse -File | Where-Object { $_.LastWriteTime -gt $j }) { exit 1 }" >nul 2>&1
if not errorlevel 1 goto :lanzar
if not defined JAVAC_CMD goto :lanzar
echo [INFO] Hay cambios en el codigo fuente. Recompilando dist\SoapClienteEscritorio.jar...
goto :compilar_ya

:compilar
echo [INFO] No existe dist\SoapClienteEscritorio.jar. Compilando con javac...
:compilar_ya
if not defined JAVAC_CMD (
    echo [ERROR] No se encontro javac. Compile el proyecto en NetBeans ^(Clean and Build^).
    pause
    exit /b 1
)
if exist build\classes rmdir /s /q build\classes
mkdir build\classes >nul 2>&1
if not exist dist mkdir dist
"%JAVAC_CMD%" -encoding UTF-8 -sourcepath src -d build\classes src\ec\edu\monster\soapclienteescritorio\SoapClienteEscritorio.java
if errorlevel 1 (
    echo [ERROR] Fallo la compilacion.
    pause
    exit /b 1
)
xcopy /e /i /q /y src\source build\classes\source >nul
set "JAR_CMD=%JAVAC_CMD:javac.exe=jar.exe%"
if "%JAVAC_CMD%"=="javac" set "JAR_CMD=jar"
"%JAR_CMD%" cfm dist\SoapClienteEscritorio.jar manifest.mf -C build\classes .

:lanzar
set "JAVAW_CMD=%JAVA_CMD:java.exe=javaw.exe%"
if "%JAVA_CMD%"=="java" set "JAVAW_CMD=javaw"
echo [OK] Abriendo el cliente de escritorio con: %JAVAW_CMD%
start "" "%JAVAW_CMD%" -Dfile.encoding=UTF-8 -jar "dist\SoapClienteEscritorio.jar"
exit /b 0
