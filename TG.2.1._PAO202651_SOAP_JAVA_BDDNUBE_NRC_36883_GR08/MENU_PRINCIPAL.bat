@echo off
chcp 65001 >nul
title EurekaBank SOAP Java + AWS RDS - Panel Principal (GR08)
set "ROOT=%~dp0"

:menu
cls
echo ============================================================================
echo   EUREKABANK SOAP JAVA + AWS RDS MySQL - PANEL PRINCIPAL (GRUPO 08)
echo ============================================================================
echo.
echo   [0] SERVIDOR   : Iniciar Payara 7 + servicio SOAP -^> AWS RDS (04. Servidor)
echo   [1] ESCRITORIO : Iniciar Cliente Swing (04. CLIESC)
echo   [2] CONSOLA    : Iniciar Cliente de Consola (04. CLIECONSO)
echo   [3] WEB        : Abrir Portal Web JSP (04. CLIWEB)
echo   [4] MOVIL      : Gestionar Cliente Android ksoap2 (04. CLIEMOV)
echo   [5] FIREWALL   : Desbloquear Puertos LAN para otra Laptop (04. Servidor)
echo   [6] CELULAR    : Conectar Celular Inalambrico Wi-Fi (04. CLIEMOV)
echo   [7] TUNEL      : Iniciar Puente Cloudflare con Web (04. Servidor)
echo   [8] CONFIG IP  : Cambiar IP / URL del Servidor en los clientes
echo   [A] AWS RDS    : Configurar Endpoint y Credenciales de AWS RDS MySQL
echo   [9] Salir
echo.
set "op="
set /p op="Seleccione una opcion (0-9, A): "

if /i "%op%"=="0" ( start "EurekaBank SOAP - Servidor Payara" "%ROOT%04. Servidor\INICIAR_SERVIDOR_SOAP.bat" & goto menu )
if /i "%op%"=="1" ( start "EurekaBank SOAP - Escritorio Swing" "%ROOT%04. CLIESC\INICIAR_ESCRITORIO.bat" & goto menu )
if /i "%op%"=="2" ( start "EurekaBank SOAP - Consola" "%ROOT%04. CLIECONSO\INICIAR_CONSOLA.bat" & goto menu )
if /i "%op%"=="3" ( start "EurekaBank SOAP - Web JSP" "%ROOT%04. CLIWEB\INICIAR_WEB.bat" & goto menu )
if /i "%op%"=="4" ( start "EurekaBank SOAP - Movil" "%ROOT%04. CLIEMOV\INICIAR_MOVIL.bat" & goto menu )
if /i "%op%"=="5" ( call "%ROOT%04. Servidor\DESBLOQUEAR_FIREWALL.bat" & goto menu )
if /i "%op%"=="6" ( call "%ROOT%04. CLIEMOV\CONECTAR_CELULAR_WIFI.bat" & goto menu )
if /i "%op%"=="7" ( start "EurekaBank SOAP - Tunel Cloudflare" "%ROOT%04. Servidor\INICIAR_TUNEL_CLOUD.bat" & goto menu )
if /i "%op%"=="8" ( call "%ROOT%CAMBIAR_IP_SERVIDOR.bat" & goto menu )
if /i "%op%"=="A" ( call "%ROOT%CONFIGURAR_AWS_RDS.bat" & goto menu )
if /i "%op%"=="9" ( exit /b )
goto menu
