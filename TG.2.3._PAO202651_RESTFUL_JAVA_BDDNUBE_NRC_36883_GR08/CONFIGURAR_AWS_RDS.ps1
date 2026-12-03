param(
    [Parameter(Mandatory=$false)][string]$Endpoint = "",
    [Parameter(Mandatory=$false)][string]$Port = "3306",
    [Parameter(Mandatory=$false)][string]$Database = "eurekabank",
    [Parameter(Mandatory=$false)][string]$User = "admin",
    [Parameter(Mandatory=$false)][string]$Password = ""
)

$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "  CONFIGURACION DE AWS RDS MySQL - RESTFUL JAVA (GRUPO 08)" -ForegroundColor Cyan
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

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

# Actualizar AccesoDB.java
$accesoDb = Join-Path $RootDir "04. Servidor\WS_EurekaBank\src\java\ec\edu\monster\db\AccesoDB.java"
if (Test-Path $accesoDb) {
    $java = [System.IO.File]::ReadAllText($accesoDb, [System.Text.Encoding]::UTF8)
    $java = [regex]::Replace($java, '(DEFAULT_HOST\s*=\s*")[^"]+(";)', "`${1}$Endpoint`${2}")
    $java = [regex]::Replace($java, '(DEFAULT_PORT\s*=\s*")[^"]+(";)', "`${1}$Port`${2}")
    $java = [regex]::Replace($java, '(DEFAULT_DB\s*=\s*")[^"]+(";)', "`${1}$Database`${2}")
    $java = [regex]::Replace($java, '(DEFAULT_USER\s*=\s*")[^"]+(";)', "`${1}$User`${2}")
    $java = [regex]::Replace($java, '(DEFAULT_PASS\s*=\s*")[^"]+(";)', "`${1}$Password`${2}")
    [System.IO.File]::WriteAllText($accesoDb, $java, $utf8NoBom)
    Write-Host "[OK] AccesoDB.java actualizado." -ForegroundColor Green
    Write-Host "     Recuerda recompilar WS_EurekaBank (Clean and Build en NetBeans) antes de redesplegar en Payara." -ForegroundColor Yellow
}

# Prueba rapida de conectividad TCP al puerto RDS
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
