# TG.2.4 - EurekaBank RESTful .NET con Base de Datos en la Nube (AWS RDS for SQL Server)

- **Universidad:** Universidad de las Fuerzas Armadas ESPE
- **Asignatura:** Arquitectura de Software — NRC 36883 (PAO 202651)
- **Grupo:** GR08 (Gustavo Molina, Daniela Tituaña)
- **Arquitectura:** API RESTful ASP.NET Core Web API (.NET 10, Kestrel, puerto local `5000`) + Base de Datos **Microsoft SQL Server 2019 Express en Amazon RDS** (puerto `1433`) + 4 Clientes (Consola .NET, Escritorio WinForms, Web ASP.NET Core MVC en el puerto `5250`, Móvil .NET MAUI).

## Estructura del Proyecto

- `01. UML/` — ERS, ECUD y diagramas UML
- `02. MER/` — Modelos conceptual, lógico y físico (PowerDesigner)
- `03. BDD/` — `Crea_BD.sql` (T-SQL adaptado para AWS RDS for SQL Server) y `Carga_Datos.sql`
- `04. Servidor/` — API RESTful ASP.NET Core (`WS_EuBank_RESTDOTNET_GR08`, `Microsoft.Data.SqlClient`)
- `04. CLIECONSO/` — Cliente Consola .NET (`CLICON_EuBank_RESTDOTNET_GR08`)
- `04. CLIESC/` — Cliente Escritorio Windows Forms (`CLIESC_EuBank_RESTDOTNET_GR08`)
- `04. CLIWEB/` — Cliente Web ASP.NET Core MVC (`CLIWEB_EuBank_RESTDOTNET_GR08`)
- `04. CLIEMOV/` — Cliente Móvil .NET MAUI Android (`CLIMOV_EurekaBank_RESTDOTNET_GR08`)
- `05. Documentacion/` — Diccionario de datos, capturas AWS RDS SQL Server (`CAPTURAS_AWS_RDS_SQLSERVER/`), manual técnico y presentación

## Endpoints de la API (`http://localhost:5000/api/coreBancario`)

| Método | Ruta | Descripción |
|--------|------|-------------|
| POST | `/login` | `{ "usuario", "clave" }` → `{ success, message }` |
| GET | `/cuentas` | Lista de cuentas con cliente, saldo, moneda, estado y número de movimientos |
| GET | `/cuenta/{cuenta}` | Datos de una cuenta (404 si no existe) |
| GET | `/movimientos/{cuenta}` | Movimientos de la cuenta |
| POST | `/deposito` | `{ "cuenta", "importe", "codEmp" }` (tipo `003`) |
| POST | `/retiro` | `{ "cuenta", "importe", "codEmp" }` (tipo `004`, valida saldo) |
| POST | `/transferencia` | `{ "cuentaOrigen", "cuentaDestino", "importe", "codEmp" }` (tipos `009` / `008`) |

Las operaciones se ejecutan en una transacción ACID (`WITH (UPDLOCK, ROWLOCK)`, commit y rollback).

## Requisitos

- .NET SDK 10
- Workload de .NET MAUI y Android SDK (solo para el cliente móvil)
- `cloudflared` (opcional, solo para el túnel público)

## Configuración rápida de AWS RDS (SQL Server)

1. En **SQL Server Management Studio (SSMS)**, conéctate al endpoint de tu instancia **AWS RDS for SQL Server** (`<endpoint>,1433`, SQL Server Authentication, `Trust server certificate`) y ejecuta:
   - `03. BDD/Crea_BD.sql`
   - `03. BDD/Carga_Datos.sql`
2. Ejecuta `CONFIGURAR_AWS_RDS.bat` (o la opción `[A]` en `MENU_PRINCIPAL.bat`) e ingresa tu endpoint, puerto `1433`, usuario y contraseña de AWS RDS.
   - Como alternativa sin tocar archivos, define la variable de entorno `EUREKABANK_AWS_CONNECTION_STRING` con la cadena de conexión completa; tiene prioridad sobre `appsettings.json`.
   - No subas la contraseña real al repositorio: el valor versionado es el marcador `TU_PASSWORD_AWS_RDS`.
3. Inicia la API con `04. Servidor/INICIAR_SERVIDOR_REST.bat` (opción `[0]` del menú) y prueba los 4 clientes desde `MENU_PRINCIPAL.bat`.

## Configuración de los clientes

- Los clientes de consola y escritorio leen la URL del servidor desde `servidor_ip.txt` (por defecto `http://localhost:5000`). La variable de entorno `EUREKABANK_API_URL` tiene prioridad.
- `CAMBIAR_IP_SERVIDOR.bat <IP o URL>` (opción `[8]`) actualiza los 4 clientes: `servidor_ip.txt`, `appsettings.json` del portal web y la URL por defecto de la app móvil.
- El portal web (puerto `5250`) reenvía `/api/coreBancario` a la API (`RestServices:ProxyTarget`). Por eso una sola URL pública del túnel Cloudflare (opción `[7]`) sirve para la web, la app móvil y los clientes de otra laptop.
- Para usar el servidor desde otra laptop de la red local, ejecuta `04. Servidor/DESBLOQUEAR_FIREWALL.bat` como administrador (abre los puertos 5000, 5250 y 1433).
- En el celular por USB o Wi-Fi, `INICIAR_MOVIL.bat` y `CONECTAR_CELULAR_WIFI.bat` redirigen los puertos con `adb reverse`, así la app funciona con `http://localhost:5000`.

## Usuarios de prueba

| Usuario | Clave |
|---------|-------|
| MONSTER | MONSTER9 |
| stiven | stiven123 |
| daniela | daniela123 |
