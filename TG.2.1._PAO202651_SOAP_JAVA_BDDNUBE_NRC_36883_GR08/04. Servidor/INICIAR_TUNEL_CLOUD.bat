@echo off
chcp 65001 >nul
title EurekaBank SOAP Java - Tunel Cloudflare (Opcional - GR08)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0INICIAR_TUNEL_CLOUD.ps1"
pause
