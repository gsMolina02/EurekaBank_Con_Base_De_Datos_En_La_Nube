# Calcula la URL del cliente web que se abre en el navegador, con la IPv4 del equipo servidor.
# - Toma el servidor guardado con "Cambiar servidor" (%APPDATA%\EurekaBankGR08\<Archivo>) o, si no hay,
#   el archivo de respaldo del proyecto (servidor_ip.txt).
# - Si el servidor es OTRO equipo, usa su IP. Si es ESTE equipo (o localhost), usa la IPv4 de red de este
#   equipo (Wi-Fi primero), para que la direccion sirva igual desde otra laptop.
param(
    [string]$Archivo = "",
    [string]$Respaldo = "",
    [int]$Puerto = 8080,
    [int]$PuertoFijo = 0,
    [string]$Ruta = "/",
    # Con -Origen solo imprime LOCAL (el servidor es este equipo) o REMOTO (es otro equipo)
    [switch]$Origen
)
$ErrorActionPreference = "SilentlyContinue"
$s = ""
$candidatos = @()
if ($Archivo -and $env:APPDATA) { $candidatos += (Join-Path (Join-Path $env:APPDATA "EurekaBankGR08") $Archivo) }
if ($Respaldo) { $candidatos += $Respaldo }
foreach ($f in $candidatos) {
    if (Test-Path -LiteralPath $f) { $s = ([System.IO.File]::ReadAllText($f)).Trim(); if ($s) { break } }
}
if (-not $s) { $s = "localhost" }
if ($s -notmatch '^https?://') { $s = "http://" + $s }
$esquema = if ($s -match '^https://') { "https" } else { "http" }
$hostPuerto = ($s -replace '^https?://', '') -replace '/.*$', ''
$h = $hostPuerto -replace ':\d+$', ''
$p = if ($hostPuerto -match ':(\d+)$') { [int]$matches[1] } else { $Puerto }
if ($PuertoFijo -gt 0) { $p = $PuertoFijo }

$locales = @(Get-NetIPAddress -AddressFamily IPv4 | ForEach-Object { $_.IPAddress })
$esLocal = ($h -eq "localhost" -or $locales -contains $h)
if ($Origen) { if ($esLocal) { Write-Output "LOCAL" } else { Write-Output "REMOTO" }; exit 0 }
if ($esLocal) {
    $virtuales = @(Get-NetAdapter | Where-Object { $_.InterfaceDescription -match 'VirtualBox|Hyper-V|VMware|WSL|Loopback' } | ForEach-Object { $_.ifIndex })
    $ip = Get-NetIPAddress -AddressFamily IPv4 |
        Where-Object { $_.AddressState -in 'Preferred','Deprecated' -and $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254.*' -and $_.InterfaceAlias -notlike 'vEthernet*' -and $virtuales -notcontains $_.InterfaceIndex } |
        Sort-Object @{ Expression = { $_.InterfaceAlias -notlike 'Wi-Fi*' } }, @{ Expression = { $_.AddressState -ne 'Preferred' } } |
        Select-Object -First 1
    $h = if ($ip) { $ip.IPAddress } else { "localhost" }
}
Write-Output ($esquema + "://" + $h + ":" + $p + $Ruta)
