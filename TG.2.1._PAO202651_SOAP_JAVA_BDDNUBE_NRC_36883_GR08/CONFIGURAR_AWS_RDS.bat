@echo off
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0CONFIGURAR_AWS_RDS.ps1" %*
pause
