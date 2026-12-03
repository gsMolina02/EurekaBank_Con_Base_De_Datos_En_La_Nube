$ErrorActionPreference = "SilentlyContinue"
$RootDir = Split-Path -Parent $PSScriptRoot

Write-Host "============================================================================" -ForegroundColor Cyan
Write-Host "  EUREKABANK SOAP JAVA - PUENTE / TÚNEL CLOUD (GRUPO 08)" -ForegroundColor Cyan
Write-Host "============================================================================" -ForegroundColor Cyan
Write-Host ""

# 1. Verificar Payara
$listening = Get-NetTCPConnection -LocalPort 8080 -State Listen -ErrorAction SilentlyContinue
if (-not $listening) {
    Write-Host "[AVISO] El servidor Payara 7 en el puerto 8080 no parece estar activo." -ForegroundColor Yellow
    Write-Host "        Inicie primero: INICIAR_SERVIDOR_SOAP.bat" -ForegroundColor Yellow
    Write-Host ""
}

# 2. Localizar cloudflared
$cloudflaredPath = "C:\Program Files (x86)\cloudflared\cloudflared.exe"
if (-not (Test-Path $cloudflaredPath)) {
    $cloudflaredPath = (Get-Command "cloudflared.exe" -ErrorAction SilentlyContinue).Source
}
if (-not $cloudflaredPath -or -not (Test-Path $cloudflaredPath)) {
    Write-Host "[ERROR] No se encontró el ejecutable de cloudflared." -ForegroundColor Red
    Write-Host "        Instálelo con: winget install --id Cloudflare.cloudflared" -ForegroundColor Gray
    exit 1
}

Write-Host "[1/3] Iniciando túnel Cloudflare hacia http://localhost:8080..." -ForegroundColor Green
Write-Host "[2/3] Negociando conexión segura y generando enlace público..." -ForegroundColor Yellow

$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = $cloudflaredPath
$psi.Arguments = "tunnel --url http://localhost:8080"
$psi.UseShellExecute = $false
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true
$psi.CreateNoWindow = $true
$process = [System.Diagnostics.Process]::Start($psi)

$tunnelUrl = $null
$regex = 'https://[a-zA-Z0-9-]+\.trycloudflare\.com'
while (-not $process.HasExited -and -not $tunnelUrl) {
    $line = $process.StandardError.ReadLine()
    if ($line -and $line -match $regex) {
        $tunnelUrl = $matches[0]
    }
}

if ($tunnelUrl) {
    $webUrl  = "$tunnelUrl/SoapClienteWeb/Login.jsp"
    $wsdlUrl = "$tunnelUrl/WS_EurekaBank_SOAP/WSEurekaBank?wsdl"

    Write-Host "[3/3] Actualizando la configuración de los clientes locales..." -ForegroundColor Green
    & "$RootDir\CONFIGURAR_IP_CLIENTES.ps1" -NuevaIP $tunnelUrl | Out-Null

    Set-Clipboard -Value $webUrl -ErrorAction SilentlyContinue
    Start-Process $webUrl

    Write-Host ""
    Write-Host "============================================================================" -ForegroundColor Green
    Write-Host "  ¡TÚNEL Y CLIENTE WEB LISTOS Y EN LÍNEA!" -ForegroundColor Green
    Write-Host "============================================================================" -ForegroundColor Green
    Write-Host ""
    Write-Host "  [WEB]  Cliente Web JSP en la nube:" -ForegroundColor Cyan
    Write-Host "         $webUrl" -ForegroundColor Yellow
    Write-Host "         (Se abrió en el navegador y se copió al portapapeles)" -ForegroundColor Gray
    Write-Host ""
    Write-Host "  [SOAP] WSDL del servicio:" -ForegroundColor Cyan
    Write-Host "         $wsdlUrl" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "  EN CUALQUIER OTRA COMPUTADORA O CELULAR:" -ForegroundColor White
    Write-Host "  1. Web: abre la URL de arriba en cualquier navegador." -ForegroundColor Gray
    Write-Host "  2. Escritorio / Consola: ejecuta CAMBIAR_IP_SERVIDOR.bat $tunnelUrl" -ForegroundColor Gray
    Write-Host "  3. App Android: pega $tunnelUrl en 'Configurar Servidor'." -ForegroundColor Gray
    Write-Host ""
    Write-Host "  IMPORTANTE: mantén esta ventana abierta mientras uses la conexión." -ForegroundColor Magenta
    Write-Host "============================================================================" -ForegroundColor Green
    Write-Host ""

    while (-not $process.HasExited) {
        $l = $process.StandardError.ReadLine()
        if ($l -and -not ($l -match "metrics")) {
            Write-Host $l -ForegroundColor DarkGray
        }
    }
} else {
    Write-Host "[ERROR] No se pudo obtener la URL del túnel Cloudflare." -ForegroundColor Red
}
