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

La dirección del servidor se guarda **por usuario de Windows**, fuera del repositorio, en `%APPDATA%\EurekaBankGR08\`. Así cada laptop tiene su propia configuración y `git pull` no la cambia.

| Archivo en `%APPDATA%\EurekaBankGR08\` | Lo usa | Lo escribe |
|---|---|---|
| `servidor_TG24_REST_DOTNET.txt` | Consola y escritorio | "Cambiar servidor" o `CAMBIAR_IP_SERVIDOR.bat` (opción `[8]`) |
| `portal_TG24_REST_DOTNET.json` | Portal web (puerto `5250`): a qué API reenvía | `CAMBIAR_IP_SERVIDOR.bat` (opción `[8]`) |

- **Prioridad en consola y escritorio:** variable de entorno `EUREKABANK_API_URL` → IP guardada en `%APPDATA%` → `servidor_ip.txt` del proyecto → `http://localhost:5000`.
- **Cambiar servidor:** la consola muestra el menú *1. Iniciar sesión / 2. Cambiar servidor / 3. Salir* antes del login; el escritorio tiene el enlace **⚙ Cambiar servidor** debajo del botón *Ingresar*. Los dos muestran el servidor actual y su origen, piden la IP (por ejemplo `192.168.100.10`), la validan, prueban la conexión (`GET /api/coreBancario/cuentas`) y la guardan. Con solo la IP se usa el puerto `5000`. También aceptan `IP:puerto` o una URL completa (`https://xxx.trycloudflare.com`). La opción *Borrar IP guardada* vuelve a `servidor_ip.txt`.
- **`CAMBIAR_IP_SERVIDOR.bat <IP o URL>` (opción `[8]`)** escribe los dos archivos de la tabla y ya no modifica archivos versionados. Con `localhost` borra el `.json` y el portal vuelve a `appsettings.json` (`http://localhost:5000`).
- **Portal web:** reenvía `/api/coreBancario` y `/api/mashup` a la API (`RestServices:ProxyTarget`). Por eso una sola URL del portal o del túnel Cloudflare (opción `[7]`) sirve para la web, la app móvil y los clientes de otra laptop.
- **App móvil:** el campo *Servidor* del login se guarda en el celular (`Preferences`) cuando el servidor responde, y se vuelve a cargar al abrir la app. Acepta `http://IP:5000`. Para mostrar los QR del MASHUP, la app cambia el puerto `5000` por `5250`, así que el portal web debe estar abierto en el equipo servidor.
- En el celular por USB o Wi-Fi, `INICIAR_MOVIL.bat` y `CONECTAR_CELULAR_WIFI.bat` redirigen los puertos con `adb reverse`, así la app funciona con `http://localhost:5000`.

## Trabajar en la misma red local (sin túnel)

Cualquiera de las dos laptops puede ser el servidor. Las dos deben estar en la misma red Wi-Fi.

### En el equipo servidor

1. Ejecutar `04. Servidor/DESBLOQUEAR_FIREWALL.bat` **como administrador** (una sola vez). Abre los puertos `5000`, `5250` y `1433`, deja este equipo apuntando a su propia IP y muestra la IPv4 del equipo (también aparece con `ipconfig`, en *Dirección IPv4*, por ejemplo `192.168.100.10`).
2. Iniciar la API: `04. Servidor/INICIAR_SERVIDOR_REST.bat` (opción `[0]`). Escucha en `0.0.0.0:5000`.
3. Si se va a usar el portal web o el QR desde el celular, iniciar también el portal: `04. CLIWEB/INICIAR_WEB.bat` (escucha en `0.0.0.0:5250`).
4. Pasarle la IPv4 al compañero.

### En el equipo cliente

1. **Consola o escritorio:** abrir el cliente, elegir **Cambiar servidor**, escribir la IP del servidor (por ejemplo `192.168.100.10`) y aceptar. Si la prueba de conexión es correcta, se guarda y la próxima vez ya no hay que escribirla.
   - Alternativa: `CAMBIAR_IP_SERVIDOR.bat 192.168.100.10` (opción `[8]`), que además configura el portal web de este equipo.
2. **Portal web en el equipo cliente (opcional):** después de la opción `[8]`, `INICIAR_WEB.bat` abre `http://localhost:5250` y reenvía las llamadas a la API del otro equipo.
3. **App móvil:** en el login, escribir `http://192.168.100.10:5000` en el campo *Servidor* (el celular debe estar en la misma Wi-Fi).
4. Para volver a usar el servidor propio: *Cambiar servidor → Borrar IP guardada*, o `CAMBIAR_IP_SERVIDOR.bat localhost`.

Si la conexión falla: comprobar que la API esté abierta en el equipo servidor, que se haya ejecutado `DESBLOQUEAR_FIREWALL.bat`, que la IP sea la actual (puede cambiar al reconectarse a la Wi-Fi) y que la variable de entorno `EUREKABANK_API_URL` no esté definida (tiene prioridad sobre la IP guardada).

## Usuarios de prueba

| Usuario | Clave |
|---------|-------|
| MONSTER | MONSTER9 |
| stiven | stiven123 |
| daniela | daniela123 |

## MASHUP (taller MASHUP EurekaBank DOTNET_SQL)

Integra tres servicios externos en el **portal web** y en la **app móvil** (los clientes de consola y escritorio no cambian; ver "MASHUP en la app móvil"):

1. **Conversión de divisas** con [Frankfurter API v2](https://api.frankfurter.dev) (`/v2/rate/{origen}/{destino}`). Es informativa: no modifica saldos ni registra movimientos.
2. **Pagos con QR dinámico**: el establecimiento genera una solicitud con token aleatorio de 64 caracteres, importe y vencimiento de 10 minutos; el cliente escanea el QR (html5-qrcode), confirma con una de sus cuentas y obtiene un comprobante. Débito y crédito se hacen en una sola transacción SQL Server (`READ COMMITTED`) con bloqueo pesimista `WITH (UPDLOCK, ROWLOCK, HOLDLOCK)` (cuentas bloqueadas en orden ascendente), clave de idempotencia y movimientos `011` (Pago QR - Salida) / `012` (Pago QR - Ingreso).
3. **Encuentra tu agencia**: mapa Leaflet + geolocalización del navegador, agencia más conveniente con **OSRM Table** y rutas alternativas con **OSRM Route** (`alternatives=3&steps=true`, la recomendada en verde). Si OSRM no responde, se ordena por distancia en línea recta y se avisa al usuario.

### Base de datos

Ejecutar en este orden con SSMS o `sqlcmd` (los tres son T-SQL para SQL Server 2019; el tercero es aditivo e idempotente y no modifica tablas existentes):

1. `03. BDD/Crea_BD.sql`
2. `03. BDD/Carga_Datos.sql`
3. `03. BDD/MASHUP_DOTNET_Tablas.sql` — crea `establecimientos`, `solicitudes_pago_qr`, `pagos_qr` y `agencias` solo si no existen (`IF OBJECT_ID … IS NULL`; IDs `BIGINT IDENTITY`, fechas `*_utc` en `DATETIME2`, `pagada` `BIT`, `referencia` `UNIQUEIDENTIFIER`, FK `ON DELETE NO ACTION`) y carga con `IF NOT EXISTS` los tipos `011`/`012`, el comercio de prueba (cliente `00009`, cuenta `00300001`, establecimiento `1` "Supermercado Los Andes", RUC `1799999999001`) y 6 agencias (`AGE006` inactiva).

   Ejemplo: `sqlcmd -S <servidor> -U admin -P <clave> -f 65001 -i "03. BDD\MASHUP_DOTNET_Tablas.sql"`

### Servidor (`/api/mashup`, Entity Framework Core 10 + `Microsoft.EntityFrameworkCore.SqlServer`)

El core bancario sigue con ADO.NET (`Microsoft.Data.SqlClient`); el MASHUP usa EF Core (`Microsoft.EntityFrameworkCore.SqlServer` 10.0.15, que exige `Microsoft.Data.SqlClient` ≥ 6.1.7) con la misma cadena de conexión que `AccesoDB` (`EUREKABANK_AWS_CONNECTION_STRING` → `appsettings.json` → respaldo). No hay migraciones: el esquema lo crea el script anterior. Una clave de idempotencia repetida se detecta por la violación de `UNIQUE` de SQL Server (`SqlException.Number` 2627/2601).

| Método | Ruta | Rol | Descripción |
|--------|------|-----|-------------|
| GET | `/perfil/{usuario}` | — | Rol del usuario (Administrador / Cliente) |
| GET | `/cuentas/{usuario}` | Cliente | Cuentas propias con saldo |
| GET / POST | `/establecimientos` | Admin | Listar / registrar comercio (RUC de 13 dígitos, cuenta receptora activa) |
| PUT | `/establecimientos/{id}/estado` | Admin | Activar o desactivar |
| POST / GET | `/solicitudes` | Admin | Generar QR dinámico / últimas 50 solicitudes |
| GET | `/solicitudes/{token}?usuario=` | Cliente | Resolver el QR escaneado (no debita) |
| POST | `/solicitudes/{token}/cancelacion` | Admin | Cancelar una solicitud pendiente |
| POST | `/pagos` | Cliente | `{ usuario, token, cuentaOrigen, idempotencyKey }` (el importe lo pone el servidor) |
| GET | `/pagos/{referencia}?usuario=` | Dueño / Admin | Comprobante |
| GET | `/pagos?usuario=&cuenta=` | Cliente | Historial de pagos QR |
| GET | `/agencias` | — | Agencias activas con coordenadas |

Errores: `400` regla de negocio, `403` acceso denegado, `404` no encontrado, `500` error interno, siempre como `{ "mensaje": "..." }`.

### Portal web (menú **🌐 MASHUP**)

| Página | Rol |
|--------|-----|
| `/Divisas/Index` | Usuario con sesión: convertir una cantidad o el saldo de una cuenta propia |
| `/Agencias/Index` | Cualquier usuario con sesión |
| `/PagosQR/Escanear`, `/PagosQR/Resolver/{token}`, `/PagosQR/Historial` | Cliente |
| `/PagosQR/Comprobante?referencia=` | Cliente dueño del pago o Administrador |
| `/PagosQR/Crear`, `/PagosQR/Solicitudes`, `/Establecimientos/Index` | Administrador |

- **Roles:** es **Administrador** quien tiene el permiso activo del módulo 2 ("Tablas"); es **Cliente** el usuario cuyo empleado tiene los mismos nombres que un registro de `Cliente`. Se usa la sesión del login existente.
- **Estilos:** Tailwind (igual que el resto del portal) en lugar del Bootstrap de los ejemplos del taller.
- **Cámara y geolocalización** requieren un contexto seguro: `http://localhost` o HTTPS (por ejemplo el túnel Cloudflare). Sin cámara se puede subir una foto del QR o pegar la URL; sin GPS existe el botón "Usar ubicación de prueba (ESPE Sangolquí)".
- La URL del QR se arma con el host desde el que se abrió el portal: para pagar desde el celular, genere el QR entrando por la URL pública.
- Variables de entorno: `EUREKABANK_AWS_CONNECTION_STRING` (servidor) y `EUREKABANK_API_URL` (portal → API).

### Usuarios de prueba del MASHUP

| Usuario | Rol | Cuenta |
|---------|-----|--------|
| MONSTER / MONSTER9 | Administrador (sin cuentas de cliente) | — |
| stiven / stiven123 | Cliente `00006` | `00200001` |
| daniela / daniela123 | Cliente `00007` | `00200002` |
| — | Comercio "Supermercado Los Andes" (cliente `00009`) | `00300001` (receptora) |

## MASHUP en la app móvil

La app MAUI `CLIMOV_EurekaBank_RESTDOTNET_GR08` consume las mismas rutas de `/api/mashup` (no se agregó nada al servidor). Al iniciar sesión, el menú lateral agrega la sección **MASHUP** según el rol que devuelve `/perfil/{usuario}`:

| Rol | Opciones |
|-----|----------|
| Cliente | Pagar con QR, Historial de pagos QR, Divisas, Agencias |
| Administrador (`MONSTER`) | Establecimientos (registrar, activar/desactivar), Generar QR, Solicitudes (ver QR, cancelar, ver comprobante), Divisas, Agencias |

- **Pagar con QR:** cámara (`ZXing.Net.Maui`) o, como respaldo, pegar/escribir la URL `/PagosQR/Resolver/{token}` o el token de 64 caracteres. La pantalla de confirmación muestra el comercio y el **importe que fija el servidor**; el cliente solo elige la cuenta origen. La app genera una clave de idempotencia (`Guid`) por solicitud y la **reutiliza si se reintenta** el pago, así un doble toque o un corte de red no cobra dos veces. Luego muestra el comprobante; el historial se puede filtrar por cuenta.
- **Generar QR (admin):** importe entre 0.01 y 100000; muestra la imagen del QR (`QRCoder`), el token y la URL del portal web (puerto `5250`), con botón para copiarla.
- **Divisas:** Frankfurter v2 se llama directamente desde la app (cantidad manual o saldo de una cuenta propia). Es informativa: no modifica saldos.
- **Agencias:** `WebView` con `Resources/Raw/agencias_movil.html` (Leaflet + **OSRM Table** para la agencia más conveniente + **OSRM Route** con rutas alternativas, la misma lógica que el portal), con la ubicación GPS del celular o la ubicación de prueba de la ESPE.
- **Paquetes NuGet nuevos:** `ZXing.Net.Maui.Controls` 0.10.4 y `QRCoder` 1.9.0. `MauiProgram.cs` registra `.UseBarcodeReader()`.
- **Permisos (`Platforms/Android/AndroidManifest.xml`):** `CAMERA`, `ACCESS_FINE_LOCATION` y `ACCESS_COARSE_LOCATION`; cámara y GPS se declaran como no obligatorios. Se piden en tiempo de ejecución la primera vez que se usan.
- **Conexión:** no cambia. `INICIAR_MOVIL.bat` ya redirige con `adb reverse` los puertos `5000` (servidor) y `5250` (portal). El mapa, OSRM y Frankfurter necesitan internet en el celular.
- **Emulador con poco espacio:** el APK Debug es grande; para instalarlo en un emulador x64 conviene compilar en Release solo para esa arquitectura (unos 28 MB):
  `dotnet build -c Release -f net10.0-android -p:RuntimeIdentifiers=android-x64 -p:AndroidPackageFormats=apk`
