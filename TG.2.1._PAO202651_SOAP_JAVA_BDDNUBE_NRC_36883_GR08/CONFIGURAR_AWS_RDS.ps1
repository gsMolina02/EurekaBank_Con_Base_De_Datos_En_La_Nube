param(
    [Parameter(Mandatory=$false)][string]$Endpoint = "",
    [Parameter(Mandatory=$false)][string]$Port = "3306",
    [Parameter(Mandatory=$false)][string]$Database = "eurekabank",
    [Parameter(Mandatory=$false)][string]$User = "admin",
    [Parameter(Mandatory=$false)][string]$Password = ""
)

$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "  CONFIGURACION DE AWS RDS MySQL - SOAP JAVA (GRUPO 08)" -ForegroundColor Cyan
Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "  Tambien puede usar variables de entorno sin tocar el codigo:" -ForegroundColor Gray
Write-Host "  EUREKABANK_RDS_HOST / _PORT / _DB / _USER / _PASS (antes de iniciar Payara)" -ForegroundColor Gray
Write-Host ""

if ([string]::IsNullOrWhiteSpace($Endpoint)) {
    $Endpoint = Read-Host "Endpoint de AWS RDS (ej. eurekabank-db.xxxx.us-east-2.rds.amazonaws.com)"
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
# Escapar  y " para que la clave sea un literal Java valido
$PassJava = $Password.Replace([string][char]92, [string][char]92 + [char]92).Replace([string][char]34, [string][char]92 + [char]34)
$proyecto = Join-Path $RootDir "04. Servidor\WS_EurekaBank_SOAP"

# Actualizar las constantes DEFAULT_* de AccesoDB.java
$accesoDb = Join-Path $proyecto "src\java\ec\edu\monster\db\AccesoDB.java"
if (Test-Path -LiteralPath $accesoDb) {
    $java = [System.IO.File]::ReadAllText($accesoDb, [System.Text.Encoding]::UTF8)
    $java = [regex]::Replace($java, '(DEFAULT_HOST\s*=\s*")[^"]*(";)', { param($m) $m.Groups[1].Value + $Endpoint + $m.Groups[2].Value })
    $java = [regex]::Replace($java, '(DEFAULT_PORT\s*=\s*")[^"]*(";)', { param($m) $m.Groups[1].Value + $Port + $m.Groups[2].Value })
    $java = [regex]::Replace($java, '(DEFAULT_DB\s*=\s*")[^"]*(";)', { param($m) $m.Groups[1].Value + $Database + $m.Groups[2].Value })
    $java = [regex]::Replace($java, '(DEFAULT_USER\s*=\s*")[^"]*(";)', { param($m) $m.Groups[1].Value + $User + $m.Groups[2].Value })
    $java = [regex]::Replace($java, '(DEFAULT_PASS\s*=\s*")[^"]*(";)', { param($m) $m.Groups[1].Value + $PassJava + $m.Groups[2].Value })
    [System.IO.File]::WriteAllText($accesoDb, $java, $utf8NoBom)
    Write-Host "[OK] AccesoDB.java actualizado." -ForegroundColor Green

    # Se borra el WAR anterior: INICIAR_SERVIDOR_SOAP.bat lo vuelve a compilar con los datos nuevos
    $war = Join-Path $proyecto "dist\WS_EurekaBank_SOAP.war"
    if (Test-Path -LiteralPath $war) { Remove-Item -LiteralPath $war -Force }
    Write-Host "     Ejecute INICIAR_SERVIDOR_SOAP.bat (recompila y redespliega el servicio)" -ForegroundColor Yellow
    Write-Host "     o haga Clean and Build en NetBeans y vuelva a desplegar." -ForegroundColor Yellow
} else {
    Write-Host "[ERROR] No se encontro $accesoDb" -ForegroundColor Red
}

# Prueba rapida de conectividad TCP
Write-Host ""
Write-Host "Probando conectividad TCP a ${Endpoint}:${Port} ..." -ForegroundColor Yellow
$test = Test-NetConnection -ComputerName $Endpoint -Port ([int]$Port) -WarningAction SilentlyContinue
if ($test.TcpTestSucceeded) {
    Write-Host "[OK] Conexion TCP exitosa hacia AWS RDS (${Endpoint}:${Port})." -ForegroundColor Green
} else {
    Write-Host "[AVISO] No se pudo abrir el puerto ${Port} en ${Endpoint}." -ForegroundColor Yellow
    Write-Host "        Verifique en AWS Console -> RDS -> Connectivity & security:" -ForegroundColor Gray
    Write-Host "        1) Public access = Yes" -ForegroundColor Gray
    Write-Host "        2) VPC Security Group -> Inbound rule: MYSQL/Aurora TCP 3306 permitida" -ForegroundColor Gray
}
