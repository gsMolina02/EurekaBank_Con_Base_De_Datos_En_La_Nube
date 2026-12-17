@echo off
chcp 65001 >nul
set "TARGET_IP=%~1"
if "%TARGET_IP%"=="" set /p TARGET_IP="Ingrese la IP o URL del Servidor SOAP Java (ej. 192.168.100.15, 192.168.100.15:8080 o localhost): "
if "%TARGET_IP%"=="" set "TARGET_IP=localhost"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0CONFIGURAR_IP_CLIENTES.ps1" -NuevaIP "%TARGET_IP%"
pause
