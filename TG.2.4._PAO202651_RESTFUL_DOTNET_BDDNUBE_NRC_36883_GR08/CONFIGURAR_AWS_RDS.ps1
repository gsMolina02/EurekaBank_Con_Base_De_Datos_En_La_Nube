param(
    [Parameter(Mandatory=$false)][string]$Endpoint = "",
    [Parameter(Mandatory=$false)][string]$Port = "3306",
    [Parameter(Mandatory=$false)][string]$Database = "eurekabank",
    [Parameter(Mandatory=$false)][string]$User = "admin",
    [Parameter(Mandatory=$false)][string]$Password = ""
)

$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "  CONFIGURACION DE AWS RDS MySQL - RESTFUL .NET (GRUPO 08)" -ForegroundColor Cyan
Write-Host "======================================================================" -ForegroundColor Cyan

if ([string]::IsNullOrWhiteSpace($Endpoint)) {
    $Endpoint = Read-Host "Endpoint de AWS RDS (ej. eurekabank-db.xxxx.us-east-1.rds.amazonaws.com)"
}
$Endpoint = $Endpoint.Trim()

if ([string]::IsNullOrWhiteSpace($Endpoint)) {
    Write-Host "[ERROR] Debe ingresar un endpoint valido." -ForegroundColor Red
    exit 1
}

$pInput = Read-Host "Puerto MySQL [Enter para $Port]"
if (-not [string]::IsNullOrWhiteSpace($pInput)) { $Port = $pInput.Trim() }

$dbInput = Read-Host "Base de datos [Enter para $Database]"
if (-not [string]::IsNullOrWhiteSpace($dbInput)) { $Database = $dbInput.Trim() }

$uInput = Read-Host "Usuario maestro RDS [Enter para $User]"
if (-not [string]::IsNullOrWhiteSpace($uInput)) { $User = $uInput.Trim() }

if ([string]::IsNullOrWhiteSpace($Password)) {
    $secPwd = Read-Host "Contrasena de AWS RDS" -AsSecureString
    $bstr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($secPwd)
    $Password = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr)
    [System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
}

$connStr = "Server=$Endpoint;Port=$Port;Database=$Database;Uid=$User;Pwd=$Password;CharSet=utf8mb4;SslMode=Required;ConnectionTimeout=30;"
# Escapar \ y " para insertarla tanto en JSON como en un literal de cadena C#
$connStrEscapada = $connStr.Replace('\', '\\').Replace('"', '\"')
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

$ServerDir = Join-Path $RootDir "04. Servidor\WS_EuBank_RESTDOTNET_GR08\WS_EuBank_RESTDOTNET_GR08"

# 1. Actualizar appsettings.json (ConnectionStrings:EurekaBankDB)
$appSettings = Join-Path $ServerDir "appsettings.json"
if (Test-Path $appSettings) {
    $json = [System.IO.File]::ReadAllText($appSettings, [System.Text.Encoding]::UTF8)
    # MatchEvaluator: evita que un '$' de la contrasena se interprete como referencia de grupo
    $json = [regex]::Replace($json, '("EurekaBankDB"\s*:\s*")(?:[^"\\]|\\.)*(")', { param($m) $m.Groups[1].Value + $connStrEscapada + $m.Groups[2].Value })
    [System.IO.File]::WriteAllText($appSettings, $json, $utf8NoBom)
    Write-Host "[OK] appsettings.json actualizado." -ForegroundColor Green
}

# 2. Actualizar AccesoDB.cs (cadena de respaldo)
$accesoDb = Join-Path $ServerDir "DB\AccesoDB.cs"
if (Test-Path $accesoDb) {
    $cs = [System.IO.File]::ReadAllText($accesoDb, [System.Text.Encoding]::UTF8)
    $cs = [regex]::Replace($cs, '(DefaultConnectionString\s*=\s*\r?\n\s*")(?:[^"\\]|\\.)*(";)', { param($m) $m.Groups[1].Value + $connStrEscapada + $m.Groups[2].Value })
    [System.IO.File]::WriteAllText($accesoDb, $cs, $utf8NoBom)
    Write-Host "[OK] AccesoDB.cs actualizado." -ForegroundColor Green
}

# 3. Prueba rapida de conectividad TCP al puerto RDS
Write-Host ""
Write-Host "Probando conectividad TCP a ${Endpoint}:${Port} ..." -ForegroundColor Yellow
$test = Test-NetConnection -ComputerName $Endpoint -Port ([int]$Port) -WarningAction SilentlyContinue
if ($test.TcpTestSucceeded) {
    Write-Host "[OK] Conexion TCP exitosa hacia AWS RDS (${Endpoint}:${Port})!" -ForegroundColor Green
} else {
    Write-Host "[AVISO] No se pudo abrir el puerto ${Port} en ${Endpoint}." -ForegroundColor Yellow
    Write-Host "        Verifica en AWS Console -> RDS -> Connectivity & security:" -ForegroundColor Gray
    Write-Host "        1) Public access = Yes" -ForegroundColor Gray
    Write-Host "        2) VPC Security Group -> Inbound rule: MYSQL/Aurora TCP 3306 permitida" -ForegroundColor Gray
}

Write-Host ""
Write-Host "IMPORTANTE: appsettings.json y AccesoDB.cs ahora contienen la contrasena de RDS." -ForegroundColor Magenta
Write-Host "            No hagas commit de esos cambios. Alternativa sin tocar archivos:" -ForegroundColor Magenta
Write-Host "            definir la variable de entorno EUREKABANK_AWS_CONNECTION_STRING." -ForegroundColor Magenta
Write-Host ""
Write-Host "Reinicia el servidor (04. Servidor\INICIAR_SERVIDOR_REST.bat) para aplicar los cambios." -ForegroundColor Cyan
