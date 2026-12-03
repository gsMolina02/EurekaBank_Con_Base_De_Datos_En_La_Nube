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

Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "  ACTUALIZANDO SERVIDOR RESTFUL .NET EN LOS 4 CLIENTES (GR08)" -ForegroundColor Cyan
Write-Host "  Destino API REST: $TargetUrl/api/coreBancario" -ForegroundColor Yellow
Write-Host "======================================================================" -ForegroundColor Cyan

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

# 1 y 2. CLIECONSO y CLIESC leen servidor_ip.txt (buscado hacia arriba desde el .exe)
[System.IO.File]::WriteAllText((Join-Path $RootDir "servidor_ip.txt"), $TargetUrl, $utf8NoBom)
Write-Host "[OK] servidor_ip.txt (Consola y Escritorio): $TargetUrl" -ForegroundColor Green

# 3. CLIWEB appsettings.json (BaseUrl = API consumida por el portal, ProxyTarget = destino de /api/coreBancario)
if ($OmitirWeb) {
    Write-Host "[--] CLIWEB sin cambios (el portal local es el origen del tunel y sigue usando localhost)." -ForegroundColor DarkGray
} else {
    $webDir = Join-Path $RootDir "04. CLIWEB\CLIWEB_EuBank_RESTDOTNET_GR08\CLIWEB_EuBank_RESTDOTNET_GR08"
    $cliwebConfigs = @(
        (Join-Path $webDir "appsettings.json"),
        (Join-Path $webDir "appsettings.Development.json"),
        (Join-Path $webDir "bin\Debug\net10.0\appsettings.json"),
        (Join-Path $webDir "bin\Debug\net10.0\appsettings.Development.json")
    )
    foreach ($cfg in $cliwebConfigs) {
        if (Test-Path $cfg) {
            $c = [System.IO.File]::ReadAllText($cfg, [System.Text.Encoding]::UTF8)
            $c = $c -replace '"BaseUrl":\s*"https?://[^"]+"', ('"BaseUrl": "' + $TargetUrl + '/"')
            $c = $c -replace '"ProxyTarget":\s*"https?://[^"]+"', ('"ProxyTarget": "' + $TargetUrl + '"')
            [System.IO.File]::WriteAllText($cfg, $c, $utf8NoBom)
            Write-Host "[OK] Actualizado CLIWEB: $cfg" -ForegroundColor Green
        }
    }
}

# 4. CLIEMOV EurekaBankClient.cs (valor por defecto del campo Servidor de la app)
$climovFile = Join-Path $RootDir "04. CLIEMOV\CLIMOV_EurekaBank_RESTDOTNET_GR08\CLIMOV_EurekaBank_RESTDOTNET_GR08\Services\EurekaBankClient.cs"
if (Test-Path $climovFile) {
    $c = [System.IO.File]::ReadAllText($climovFile, [System.Text.Encoding]::UTF8)
    $c = $c -replace 'BaseUrl\s*\{\s*get;\s*set;\s*\}\s*=\s*"[^"]+";', ('BaseUrl { get; set; } = "' + $TargetUrl + '";')
    [System.IO.File]::WriteAllText($climovFile, $c, $utf8NoBom)
    Write-Host "[OK] Actualizado CLIMOV: $climovFile (recompile la app para aplicarlo)" -ForegroundColor Green
}

Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "  Todos los clientes RESTful .NET apuntan ahora a: $TargetUrl" -ForegroundColor Green
Write-Host "  (La variable de entorno EUREKABANK_API_URL, si existe, tiene prioridad)" -ForegroundColor Gray
Write-Host "======================================================================" -ForegroundColor Cyan
