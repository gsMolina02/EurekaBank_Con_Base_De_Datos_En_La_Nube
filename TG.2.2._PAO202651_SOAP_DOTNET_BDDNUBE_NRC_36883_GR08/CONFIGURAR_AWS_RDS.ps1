param(
    [Parameter(Mandatory=$false)][string]$Endpoint = "",
    [Parameter(Mandatory=$false)][string]$Port = "1433",
    [Parameter(Mandatory=$false)][string]$Database = "eurekabank",
    [Parameter(Mandatory=$false)][string]$User = "admin",
    [Parameter(Mandatory=$false)][string]$Password = ""
)

$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "  CONFIGURACION DE AWS RDS SQL SERVER - SOAP .NET (GRUPO 08)" -ForegroundColor Cyan
Write-Host "======================================================================" -ForegroundColor Cyan

if ([string]::IsNullOrWhiteSpace($Endpoint)) {
    $Endpoint = Read-Host "Endpoint de AWS RDS SQL Server (ej. eurekabank-sqlserver.xxxx.us-east-2.rds.amazonaws.com)"
}
$Endpoint = $Endpoint.Trim()

if ([string]::IsNullOrWhiteSpace($Endpoint)) {
    Write-Host "[ERROR] Debe ingresar un endpoint valido." -ForegroundColor Red
    exit 1
}

$pInput = Read-Host "Puerto SQL Server [Enter para $Port]"
if (-not [string]::IsNullOrWhiteSpace($pInput)) { $Port = $pInput.Trim() }

$dbInput = Read-Host "Base de datos [Enter para $Database]"
if (-not [string]::IsNullOrWhiteSpace($dbInput)) { $Database = $dbInput.Trim() }

$uInput = Read-Host "Usuario maestro RDS [Enter para $User]"
if (-not [string]::IsNullOrWhiteSpace($uInput)) { $User = $uInput.Trim() }

if ([string]::IsNullOrWhiteSpace($Password)) {
    $secPwd = Read-Host "Contrasena de AWS RDS SQL Server" -AsSecureString
    $bstr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($secPwd)
    $Password = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr)
    [System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
}

$connStr = "Server=$Endpoint,$Port;Database=$Database;User Id=$User;Password=$Password;Encrypt=True;TrustServerCertificate=True;Connection Timeout=30;"
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

# 1. Actualizar Web.config
$webConfig = Join-Path $RootDir "04. Servidor\WS_EuBank_SOAPDOTNET_GR08\WS_EuBank_SOAPDOTNET_GR08\Web.config"
if (Test-Path $webConfig) {
    $xml = [System.IO.File]::ReadAllText($webConfig, [System.Text.Encoding]::UTF8)
    $xml = [regex]::Replace($xml, '(<add\s+name="EurekaBankDB"\s+connectionString=")[^"]+(")', { param($m) $m.Groups[1].Value + $connStr + $m.Groups[2].Value })
    [System.IO.File]::WriteAllText($webConfig, $xml, $utf8NoBom)
    Write-Host "[OK] Web.config actualizado." -ForegroundColor Green
}

# 2. Actualizar ConexionBD.cs (cadena de respaldo)
$conexionCs = Join-Path $RootDir "04. Servidor\WS_EuBank_SOAPDOTNET_GR08\WS_EuBank_SOAPDOTNET_GR08\DB\ConexionBD.cs"
if (Test-Path $conexionCs) {
    $cs = [System.IO.File]::ReadAllText($conexionCs, [System.Text.Encoding]::UTF8)
    $cs = [regex]::Replace($cs, '(DefaultConnectionString\s*=\s*\r?\n\s*")[^"]+(";)', { param($m) $m.Groups[1].Value + $connStr + $m.Groups[2].Value })
    [System.IO.File]::WriteAllText($conexionCs, $cs, $utf8NoBom)
    Write-Host "[OK] ConexionBD.cs actualizado." -ForegroundColor Green
}

# 3. Prueba rapida de conectividad TCP al puerto RDS
Write-Host ""
Write-Host "Probando conectividad TCP a ${Endpoint}:${Port} ..." -ForegroundColor Yellow
$test = Test-NetConnection -ComputerName $Endpoint -Port ([int]$Port) -WarningAction SilentlyContinue
if ($test.TcpTestSucceeded) {
    Write-Host "[OK] Conexion TCP exitosa hacia AWS RDS SQL Server (${Endpoint}:${Port})!" -ForegroundColor Green
} else {
    Write-Host "[AVISO] No se pudo abrir el puerto ${Port} en ${Endpoint}." -ForegroundColor Yellow
    Write-Host "        Verifica en AWS Console -> RDS -> Connectivity & security:" -ForegroundColor Gray
    Write-Host "        1) Public access = Yes" -ForegroundColor Gray
    Write-Host "        2) VPC Security Group -> Inbound rule: MSSQL TCP 1433 permitida" -ForegroundColor Gray
}
