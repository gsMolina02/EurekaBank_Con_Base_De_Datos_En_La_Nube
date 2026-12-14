param(
    [Parameter(Mandatory=$false)]
    [string]$NuevaIP = "localhost"
)

$ErrorActionPreference = "SilentlyContinue"
$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path

# Normalizar: "ip", "ip:puerto", "http(s)://..." o URL del WSDL -> http(s)://host:puerto
$v = $NuevaIP.Trim()
if ([string]::IsNullOrWhiteSpace($v)) { $v = "localhost" }
$v = $v -replace '\?wsdl$', ''
$idx = $v.IndexOf("/WS_EurekaBank_SOAP")
if ($idx -ge 0) { $v = $v.Substring(0, $idx) }
$v = $v.TrimEnd('/')
if ($v -notmatch '^https?://') {
    if ($v -match 'trycloudflare\.com') {
        $v = "https://$v"
    } elseif ($v -match ':\d+$') {
        $v = "http://$v"
    } else {
        $v = "http://${v}:8080"
    }
}
$ServidorUrl = $v
$Wsdl = "$ServidorUrl/WS_EurekaBank_SOAP/WSEurekaBank?wsdl"

# Host para la app Android: sin http:// en red local; localhost -> 127.0.0.1 (adb reverse)
$HostMovil = $ServidorUrl
if ($HostMovil -match '^http://(.+)$') { $HostMovil = $matches[1] }
$HostMovil = $HostMovil -replace '^localhost', '127.0.0.1'

Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "  ACTUALIZANDO SERVIDOR SOAP JAVA EN LOS CLIENTES (GR08)" -ForegroundColor Cyan
Write-Host "  Servidor: $ServidorUrl" -ForegroundColor Yellow
Write-Host "  WSDL    : $Wsdl" -ForegroundColor Yellow
Write-Host "======================================================================" -ForegroundColor Cyan

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

# 1. servidor_ip.txt en la raiz: lo leen la consola y el escritorio (buscan hacia arriba)
[System.IO.File]::WriteAllText((Join-Path $RootDir "servidor_ip.txt"), $ServidorUrl, $utf8NoBom)
Write-Host "[OK] servidor_ip.txt -> $ServidorUrl (CLIECONSO y CLIESC)" -ForegroundColor Green

# 1b. Servidor por usuario (%APPDATA%\EurekaBankGR08, fuera de git): tiene prioridad sobre servidor_ip.txt
#     y es el mismo archivo que escribe la opcion "Cambiar servidor" de la consola y del escritorio
$UsuarioDir = Join-Path $env:APPDATA "EurekaBankGR08"
New-Item -ItemType Directory -Force -Path $UsuarioDir | Out-Null
[System.IO.File]::WriteAllText((Join-Path $UsuarioDir "servidor_TG21_SOAP_JAVA.txt"), $ServidorUrl, $utf8NoBom)
Write-Host "[OK] Servidor de este usuario ($UsuarioDir) -> $ServidorUrl" -ForegroundColor Green

# 2. Host por defecto de la app Android (SoapApiClient.java)
$movil = Join-Path $RootDir "04. CLIEMOV\SoapClienteMovil\app\src\main\java\ec\edu\monster\ws\SoapApiClient.java"
if (Test-Path -LiteralPath $movil) {
    $c = [System.IO.File]::ReadAllText($movil, [System.Text.Encoding]::UTF8)
    $c = [regex]::Replace($c, 'activeHost\s*=\s*"[^"]*"', { param($m) 'activeHost = "' + $HostMovil + '"' })
    [System.IO.File]::WriteAllText($movil, $c, $utf8NoBom)
    Write-Host "[OK] CLIEMOV SoapApiClient.java -> $HostMovil (recompile el APK)" -ForegroundColor Green
}

# 3. El cliente web se publica en el mismo Payara del servicio y usa localhost:8080
Write-Host "[--] CLIWEB: se ejecuta junto al servicio en Payara; en otra laptop abra:" -ForegroundColor Gray
Write-Host "     $ServidorUrl/SoapClienteWeb/Login.jsp" -ForegroundColor Gray

Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "  Clientes SOAP apuntando a: $ServidorUrl" -ForegroundColor Green
Write-Host "======================================================================" -ForegroundColor Cyan
