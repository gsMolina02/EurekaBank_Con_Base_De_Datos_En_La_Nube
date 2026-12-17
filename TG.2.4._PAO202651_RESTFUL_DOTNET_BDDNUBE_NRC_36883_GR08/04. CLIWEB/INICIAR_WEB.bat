@echo off
chcp 65001 >nul
title EurekaBank RESTful .NET - Portal Web ASP.NET Core MVC (GR08)
echo ============================================================================
echo   INICIANDO PORTAL WEB EUREKABANK RESTFUL .NET (GRUPO 08)
echo   Puerto: 5250 ^| Acceso: http://localhost:5250
echo   API REST consumida: ver RestServices:BaseUrl en appsettings.json
echo ============================================================================
echo.

:: Liberar puerto 5250 si ya habia una instancia abierta
for /f "tokens=5" %%a in ('netstat -ano ^| findstr :5250 ^| findstr LISTENING') do (
    echo Liberando instancia anterior en puerto 5250 PID %%a...
    taskkill /F /PID %%a >nul 2>&1
)

set "WEB_DIR=%~dp0CLIWEB_EuBank_RESTDOTNET_GR08\CLIWEB_EuBank_RESTDOTNET_GR08"
if not exist "%WEB_DIR%" (
    echo [ERROR] No se encontro la carpeta del proyecto Web en:
    echo         "%WEB_DIR%"
    pause
    exit /b 1
)

cd /d "%WEB_DIR%"
echo Iniciando servidor web Kestrel...
echo.
echo   Desde otra laptop de la misma red local, use la IP de este equipo:
powershell -NoProfile -Command "$v = @(Get-NetAdapter | Where-Object { $_.InterfaceDescription -match 'VirtualBox|Hyper-V|VMware|WSL|Loopback' } | ForEach-Object { $_.ifIndex }); Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.AddressState -in 'Preferred','Deprecated' -and $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254.*' -and $_.InterfaceAlias -notlike 'vEthernet*' -and $v -notcontains $_.InterfaceIndex } | ForEach-Object { Write-Host ('   - IP ' + $_.IPAddress + '  ->  http://' + $_.IPAddress + ':5250/  [' + $_.InterfaceAlias + ']') }"
echo   El portal web y los QR del MASHUP en el celular usan este puerto 5250.
echo   Si no conecta, ejecute 04. Servidor\DESBLOQUEAR_FIREWALL.bat como administrador.
echo.
start "" "http://localhost:5250"
dotnet run
pause
