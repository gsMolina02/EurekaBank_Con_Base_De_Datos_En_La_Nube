@echo off
chcp 65001 >nul
title EurekaBank RESTful Java - Cliente Web JSP (GR08)
for %%I in ("%~dp0.") do set "CLIWEB_DIR=%%~fI"

set "TARGET_HOST=localhost:8080"
if exist "%~dp0..\servidor_ip.txt" (
    for /f "tokens=*" %%a in ('type "%~dp0..\servidor_ip.txt"') do (
        set "TARGET_HOST=%%a"
    )
)

set TARGET_HOST=%TARGET_HOST: =%
if "%TARGET_HOST:~0,4%"=="http" (
    set "WEB_URL=%TARGET_HOST%/RestClienteWeb/Login.jsp"
) else (
    set "WEB_URL=http://%TARGET_HOST%/RestClienteWeb/Login.jsp"
)
for /f "usebackq delims=" %%u in (`powershell -NoProfile -ExecutionPolicy Bypass -File "%CLIWEB_DIR%\URL_WEB.ps1" -Archivo servidor_TG23_REST_JAVA.txt -Respaldo "%~dp0..\servidor_ip.txt" -Puerto 8080 -Ruta /RestClienteWeb/Login.jsp`) do set "WEB_URL=%%u"

echo ============================================================================
echo   ABRIENDO BANCA WEB JSP EUREKABANK RESTFUL (GRUPO 08)
echo   URL: %WEB_URL%
echo ============================================================================
echo.
start "" "%WEB_URL%"
timeout /t 2 >nul
