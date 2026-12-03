@echo off
set TARGET_IP=%1
if "%TARGET_IP%"=="" set /p TARGET_IP="Ingrese la IP o URL del Servidor REST .NET (ej. 192.168.100.15, localhost o https://xxx.trycloudflare.com): "
if "%TARGET_IP%"=="" set TARGET_IP=localhost
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0CONFIGURAR_IP_CLIENTES.ps1" -NuevaIP "%TARGET_IP%"
pause
