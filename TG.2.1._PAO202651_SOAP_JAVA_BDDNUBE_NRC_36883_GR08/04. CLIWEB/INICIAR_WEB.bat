@echo off
chcp 65001 >nul
title EurekaBank SOAP Java - Cliente Web JSP (GR08)
for %%I in ("%~dp0.") do set "CLIWEB_DIR=%%~fI"

set "TARGET_HOST=http://localhost:8080"
if exist "%~dp0..\servidor_ip.txt" (
    for /f "usebackq tokens=*" %%a in ("%~dp0..\servidor_ip.txt") do set "TARGET_HOST=%%a"
)
set "TARGET_HOST=%TARGET_HOST: =%"
if not "%TARGET_HOST:~0,4%"=="http" set "TARGET_HOST=http://%TARGET_HOST%"
set "WEB_URL=%TARGET_HOST%/SoapClienteWeb/Login.jsp"
for /f "usebackq delims=" %%u in (`powershell -NoProfile -ExecutionPolicy Bypass -File "%CLIWEB_DIR%\URL_WEB.ps1" -Archivo servidor_TG21_SOAP_JAVA.txt -Respaldo "%~dp0..\servidor_ip.txt" -Puerto 8080 -Ruta /SoapClienteWeb/Login.jsp`) do set "WEB_URL=%%u"

echo ============================================================================
echo   ABRIENDO BANCA WEB JSP EUREKABANK SOAP (GRUPO 08)
echo   URL: %WEB_URL%
echo ============================================================================
echo.
powershell -NoProfile -Command "try { $r = Invoke-WebRequest '%WEB_URL%' -UseBasicParsing -TimeoutSec 4; exit 0 } catch { exit 1 }"
if errorlevel 1 (
    echo [AVISO] El cliente web no responde en %TARGET_HOST%.
    echo         En el servidor ejecute: 04. Servidor\INICIAR_SERVIDOR_SOAP.bat
    echo         ^(compila si hace falta y despliega WS_EurekaBank_SOAP y SoapClienteWeb en Payara^)
    echo.
)
start "" "%WEB_URL%"
timeout /t 2 >nul
