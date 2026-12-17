@echo off
chcp 65001 >nul
title EurekaBank RESTful .NET - Portal Web ASP.NET Core MVC (GR08)
for %%I in ("%~dp0.") do set "CLIWEB_DIR=%%~fI"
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
for /f "usebackq delims=" %%u in (`powershell -NoProfile -ExecutionPolicy Bypass -File "%CLIWEB_DIR%\URL_WEB.ps1" -Archivo servidor_TG24_REST_DOTNET.txt -PuertoFijo 5250 -Ruta /`) do set "WEB_URL=%%u"
for /f "usebackq delims=" %%o in (`powershell -NoProfile -ExecutionPolicy Bypass -File "%CLIWEB_DIR%\URL_WEB.ps1" -Archivo servidor_TG24_REST_DOTNET.txt -Origen`) do set "ORIGEN_WEB=%%o"
if /i "%ORIGEN_WEB%"=="REMOTO" (
    echo   El servidor configurado es OTRO equipo: se abre su portal web y no se inicia uno aqui.
    echo   Abriendo en el navegador: %WEB_URL%
    echo   Para cambiarlo: "Cambiar servidor" en consola/escritorio o la opcion [8] del menu.
    start "" "%WEB_URL%"
    timeout /t 3 >nul
    exit /b 0
)
echo   Abriendo en el navegador: %WEB_URL%
echo.
start "" /b powershell -NoProfile -WindowStyle Hidden -Command "for($i=0;$i -lt 60;$i++){ try { if((Invoke-WebRequest '%WEB_URL%' -UseBasicParsing -TimeoutSec 3).StatusCode -eq 200){ break } } catch {}; Start-Sleep -Seconds 1 }; Start-Process '%WEB_URL%'"
dotnet run
pause
