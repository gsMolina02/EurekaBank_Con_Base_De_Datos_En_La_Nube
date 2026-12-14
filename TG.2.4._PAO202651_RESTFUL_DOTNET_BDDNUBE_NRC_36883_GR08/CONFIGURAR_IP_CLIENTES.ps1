param(
    [Parameter(Mandatory=$false)]
    [string]$NuevaIP = "localhost",
    # El tunel Cloudflare apunta al portal web local: ese portal debe seguir usando localhost:5000
    [switch]$OmitirWeb
)

$ErrorActionPreference = "SilentlyContinue"
$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path

# Sanitizar entrada (quitar comillas, espacios y la ruta /api/... si la pegaron por error)
$NuevaIP = $NuevaIP.Trim().Trim('"').Trim("'")
$NuevaIP = $NuevaIP -replace '(?i)/api(/.*)?$', ''
$NuevaIP = $NuevaIP.TrimEnd('/')
if ($NuevaIP -eq "") { $NuevaIP = "localhost" }

if ($NuevaIP -match "^https?://") {
    $TargetUrl = $NuevaIP
} elseif ($NuevaIP -match "\.trycloudflare\.com$") {
    $TargetUrl = "https://$NuevaIP"
} else {
    # Solo host o IP: se asume el puerto 5000 de la API REST (Kestrel)
    $HostPort = if ($NuevaIP -match ":\d+$") { $NuevaIP } else { "${NuevaIP}:5000" }
    $TargetUrl = "http://${HostPort}"
}

# Toda la configuracion queda por usuario de Windows, fuera de git (%APPDATA%\EurekaBankGR08): asi un commit
# de un integrante no le cambia el servidor al otro. En el repositorio servidor_ip.txt, appsettings.json y
# EurekaBankClient.cs se quedan con localhost.
$UsuarioDir = Join-Path $env:APPDATA "EurekaBankGR08"
$ArchivoClientes = Join-Path $UsuarioDir "servidor_TG24_REST_DOTNET.txt"
$ArchivoPortal = Join-Path $UsuarioDir "portal_TG24_REST_DOTNET.json"
$EsLocal = $TargetUrl -match '^http://(localhost|127\.0\.0\.1):5000$'

Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "  CONFIGURANDO SERVIDOR RESTFUL .NET PARA ESTE USUARIO (GR08)" -ForegroundColor Cyan
Write-Host "  Destino API REST: $TargetUrl/api/coreBancario" -ForegroundColor Yellow
Write-Host "  Carpeta: $UsuarioDir" -ForegroundColor Yellow
Write-Host "======================================================================" -ForegroundColor Cyan

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
New-Item -ItemType Directory -Force -Path $UsuarioDir | Out-Null

# 1 y 2. CLIECONSO y CLIESC: mismo archivo que escribe su opcion "Cambiar servidor"
#        (prioridad: variable EUREKABANK_API_URL > este archivo > servidor_ip.txt > localhost:5000)
[System.IO.File]::WriteAllText($ArchivoClientes, $TargetUrl, $utf8NoBom)
Write-Host "[OK] Consola y Escritorio: $TargetUrl" -ForegroundColor Green

# 3. CLIWEB: el portal carga este JSON encima de appsettings.json (BaseUrl = API que consume,
#    ProxyTarget = destino de /api/coreBancario y /api/mashup)
if ($OmitirWeb -or $EsLocal) {
    if (Test-Path -LiteralPath $ArchivoPortal) { Remove-Item -LiteralPath $ArchivoPortal -Force }
    Write-Host "[OK] Portal web: usa appsettings.json (http://localhost:5000)." -ForegroundColor Green
} else {
    $json = "{`r`n  ""RestServices"": {`r`n    ""BaseUrl"": ""$TargetUrl/"",`r`n    ""ProxyTarget"": ""$TargetUrl""`r`n  }`r`n}`r`n"
    [System.IO.File]::WriteAllText($ArchivoPortal, $json, $utf8NoBom)
    Write-Host "[OK] Portal web: $TargetUrl (reinicie INICIAR_WEB.bat si estaba abierto)" -ForegroundColor Green
}

# 4. CLIEMOV: el servidor se escribe en el campo "Servidor" del login de la app y la app lo guarda
Write-Host "[--] App movil: escriba $TargetUrl en el campo Servidor del login (la app lo recuerda)." -ForegroundColor Gray

Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "  Clientes RESTful .NET de este usuario apuntando a: $TargetUrl" -ForegroundColor Green
Write-Host "  (La variable de entorno EUREKABANK_API_URL, si existe, tiene prioridad)" -ForegroundColor Gray
Write-Host "======================================================================" -ForegroundColor Cyan
