# TG.2.2 - EurekaBank SOAP .NET con Base de Datos en la Nube (AWS RDS for SQL Server)

- **Universidad:** Universidad de las Fuerzas Armadas ESPE
- **Asignatura:** Arquitectura de Software — NRC 36883 (PAO 202651)
- **Grupo:** GR08 (Gustavo Molina, Daniela Tituaña)
- **Arquitectura:** Servidor WCF SOAP (.NET Framework 4.7.2, puerto local `62278`) + Base de Datos **Microsoft SQL Server 2019 Express en Amazon RDS** (puerto `1433`) + 4 Clientes (Consola, Escritorio WinForms, Web ASP.NET Core MVC en puerto `5150`, Móvil .NET MAUI).

## Estructura del Proyecto

- `01. UML/` — ERS, ECUD y diagramas UML
- `02. MER/` — Modelos conceptual, lógico y físico (PowerDesigner)
- `03. BDD/` — `Crea_BD.sql` (T-SQL adaptado para AWS RDS for SQL Server) y `Carga_Datos.sql`
- `04. Servidor/` — Servicio WCF SOAP (`WS_EuBank_SOAPDOTNET_GR08`, `System.Data.SqlClient`)
- `04. CLIECONSO/` — Cliente Consola .NET
- `04. CLIESC/` — Cliente Escritorio Windows Forms
- `04. CLIWEB/` — Cliente Web ASP.NET Core MVC
- `04. CLIEMOV/` — Cliente Móvil .NET MAUI (Android)
- `05. Documentacion/` — Diccionario de datos, capturas AWS RDS SQL Server (`CAPTURAS_AWS_RDS_SQLSERVER/`), manual técnico y presentación

## Configuración rápida de AWS RDS (SQL Server)

1. En **SQL Server Management Studio (SSMS)**, conéctate al endpoint de tu instancia **AWS RDS for SQL Server** (`<endpoint>,1433`, SQL Server Authentication, `Trust server certificate`) y ejecuta:
   - `03. BDD/Crea_BD.sql`
   - `03. BDD/Carga_Datos.sql`
2. Ejecuta `CONFIGURAR_AWS_RDS.bat` (o la opción `[A]` en `MENU_PRINCIPAL.bat`) e ingresa tu endpoint, puerto `1433`, usuario y contraseña de AWS RDS.
3. Compila/inicia el servidor con `04. Servidor/INICIAR_SERVIDOR_SOAP.bat` y prueba los 4 clientes desde `MENU_PRINCIPAL.bat`.

## Trabajar en la misma red local (Cambiar servidor)

- **Cambiar servidor (red local, sin túnel):** la consola muestra *1. Iniciar sesión / 2. Cambiar servidor / 3. Salir* antes del login; el escritorio tiene el enlace **⚙ Cambiar servidor** debajo del botón *Ingresar*. Muestran el servidor actual y su origen, piden la IP del equipo servidor (por ejemplo `192.168.100.10`), la validan, prueban la conexión y la guardan para la próxima vez. Con solo la IP se usa el puerto `5150`; también aceptan `IP:puerto` o una URL completa. *Borrar IP guardada* vuelve a la configuración del proyecto.
- **Dónde se guarda:** por usuario de Windows en `%APPDATA%\EurekaBankGR08\servidor_TG22_SOAP_DOTNET.txt`, fuera del repositorio (cada laptop tiene la suya). La opción `[8]` (`CAMBIAR_IP_SERVIDOR.bat`) también lo escribe. Prioridad: IP guardada → `App.config` del cliente.
- **Equipo servidor:** ejecutar `04. Servidor/DESBLOQUEAR_FIREWALL.bat` como administrador (muestra la IPv4; también aparece con `ipconfig`) e iniciar `INICIAR_SERVIDOR_SOAP.bat` **y** `04. CLIWEB/INICIAR_WEB.bat`: con solo la IP los clientes usan el portal web (puerto `5150`), que reenvía `/Services/*` a IIS Express (`localhost:62278`). Con `localhost` se usa directamente el puerto `62278`.
- **Equipo cliente:** abrir la consola o el escritorio, elegir **Cambiar servidor** y escribir la IP del equipo servidor.

## MASHUP (taller MASHUP EurekaBank DOTNET_SQL)

Integra tres servicios externos en el **cliente web** y en la **app móvil** (consola y escritorio no cambian; ver "MASHUP en la app móvil") sin modificar los servicios `LoginService` y `MovimientosService`:

1. **Conversión de divisas** con [Frankfurter API v2](https://api.frankfurter.dev) (`/v2/rate/{origen}/{destino}`). Es informativa: no modifica saldos ni registra movimientos.
2. **Pagos con QR dinámico**: el establecimiento genera una solicitud con token aleatorio de 64 caracteres, importe y vencimiento de 10 minutos; el cliente escanea el QR (html5-qrcode), confirma con una de sus cuentas y obtiene un comprobante. Débito y crédito se hacen en una sola transacción SQL Server (`READ COMMITTED`) con bloqueo pesimista `WITH (UPDLOCK, ROWLOCK, HOLDLOCK)` (cuentas bloqueadas en orden ascendente), clave de idempotencia y movimientos `011` (Pago QR - Salida) / `012` (Pago QR - Ingreso).
3. **Encuentra tu agencia**: mapa Leaflet + geolocalización del navegador, agencia más conveniente con **OSRM Table** y rutas alternativas con **OSRM Route** (`alternatives=3&steps=true`, la recomendada en verde). Si OSRM no responde, se ordena por distancia en línea recta y se avisa al usuario.

### Base de datos

Ejecutar en este orden con SSMS o `sqlcmd` (los tres son T-SQL para SQL Server 2019; el tercero es aditivo e idempotente y no modifica tablas existentes):

1. `03. BDD/Crea_BD.sql`
2. `03. BDD/Carga_Datos.sql`
3. `03. BDD/MASHUP_DOTNET_Tablas.sql` — crea `establecimientos`, `solicitudes_pago_qr`, `pagos_qr` y `agencias` solo si no existen (`IF OBJECT_ID … IS NULL`; IDs `BIGINT IDENTITY`, fechas `*_utc` en `DATETIME2`, `pagada` `BIT`, `referencia` `UNIQUEIDENTIFIER`, FK `ON DELETE NO ACTION`) y carga con `IF NOT EXISTS` los tipos `011`/`012`, el comercio de prueba (cliente `00009`, cuenta `00300001`, establecimiento `1` "Supermercado Los Andes", RUC `1799999999001`) y 6 agencias (`AGE006` inactiva).

   Ejemplo: `sqlcmd -S <servidor> -U admin -P <clave> -f 65001 -i "03. BDD\MASHUP_DOTNET_Tablas.sql"`

### Servidor: `Services/MashupService.svc` (Entity Framework 6 + proveedor SQL Server de EF6)

Usa `EntityFramework.SqlServer`, que ya viene en el paquete `EntityFramework` 6.5.1 (no se agregan paquetes NuGet), y `System.Data.SqlClient` con la misma cadena de conexión que `ConexionBD` (`EUREKABANK_AWS_CONNECTION_STRING` → `EurekaBankDB` de `Web.config` → respaldo); `Web.config` solo agrega la activación del servicio. No hay migraciones: el esquema lo crea el script anterior. Una clave de idempotencia repetida se detecta por la violación de `UNIQUE` de SQL Server (`SqlException.Number` 2627/2601).

| Operación | Rol | Descripción |
|-----------|-----|-------------|
| `ObtenerPerfil(usuario)` | — | Rol del usuario (Administrador / Cliente) |
| `CuentasCliente(usuario)` | Cliente | Cuentas propias con saldo |
| `ListarEstablecimientos`, `RegistrarEstablecimiento`, `CambiarEstadoEstablecimiento` | Admin | Comercios (RUC de 13 dígitos, cuenta receptora activa) |
| `CrearSolicitud`, `ListarSolicitudes`, `CancelarSolicitud` | Admin | QR dinámico y sus estados |
| `ResolverSolicitud(usuario, token)` | Cliente | Datos del QR escaneado (no debita) |
| `PagarQR(usuario, token, cuentaOrigen, idempotencyKey)` | Cliente | Pago transaccional (el importe lo pone el servidor) |
| `ObtenerComprobante`, `HistorialPagos` | Dueño / Admin | Comprobante e historial |
| `ListarAgencias()` | — | Agencias activas con coordenadas |

Las reglas de negocio responden con el SOAP Fault tipado `MashupFault { Codigo, Mensaje }` (`400` regla de negocio, `403` acceso denegado, `404` no encontrado, `500` error interno).

Notas de compilación y ejecución:

- EF6: `DbSet.SqlQuery` ignora `[Column]`, por eso las filas se bloquean con `Database.SqlQuery<id>("… WITH (UPDLOCK, ROWLOCK, HOLDLOCK) …")` y luego se leen con LINQ.
- Si `nuget restore` falla con "ruta demasiado larga", compile desde una ruta corta (por ejemplo `subst Z: "<ruta>\04. Servidor"`, luego `MSBuild -t:restore -p:RestorePackagesConfig=true` y `MSBuild`; al terminar `subst Z: /D`) o habilite las rutas largas de Windows.
- El proxy del cliente web está en `Connected Services/MashupServiceRef` y se regenera con:
  `dotnet-svcutil http://localhost:62278/Services/MashupService.svc --outputDir "Connected Services/MashupServiceRef" --outputFile Reference.cs --namespace "*,MashupServiceRef" --targetFramework net10.0 --collectionType System.Array`
  (si la herramienta pide .NET 9, anteponga `DOTNET_ROLL_FORWARD=Major`).

### Cliente web (puerto `5150`, menú **🌐 MASHUP**)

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
- Variables de entorno: `EUREKABANK_AWS_CONNECTION_STRING` (servidor) y `EUREKABANK_SOAP_URL` (cliente web → servidor SOAP).

### Usuarios de prueba del MASHUP

| Usuario | Rol | Cuenta |
|---------|-----|--------|
| MONSTER / MONSTER9 | Administrador (sin cuentas de cliente) | — |
| stiven / stiven123 | Cliente `00006` | `00200001` |
| daniela / daniela123 | Cliente `00007` | `00200002` |
| — | Comercio "Supermercado Los Andes" (cliente `00009`) | `00300001` (receptora) |

## MASHUP en la app móvil

La app MAUI `CLIMOV_EurekaBank_SOAPDOTNET_GR08` consume `Services/MashupService.svc` con un proxy WCF generado por `dotnet-svcutil` (`Connected Services/MashupServiceRef`), sin cambios en el servidor ni en los servicios existentes. Al iniciar sesión, el menú lateral agrega la sección **MASHUP** según el rol que devuelve `Perfil`:

| Rol | Opciones |
|-----|----------|
| Cliente | Pagar con QR, Historial de pagos QR, Divisas, Agencias |
| Administrador (`MONSTER`) | Establecimientos (registrar, activar/desactivar), Generar QR, Solicitudes (ver QR, cancelar, ver comprobante), Divisas, Agencias |

- **Pagar con QR:** cámara (`ZXing.Net.Maui`) o, como respaldo, pegar/escribir la URL `/PagosQR/Resolver/{token}` o el token de 64 caracteres. La pantalla de confirmación muestra el comercio y el **importe que fija el servidor**; el cliente solo elige la cuenta origen. La app genera una clave de idempotencia (`Guid`) por solicitud y la **reutiliza si se reintenta** el pago, así un doble toque o un corte de red no cobra dos veces. Luego muestra el comprobante; el historial se puede filtrar por cuenta.
- **Generar QR (admin):** importe entre 0.01 y 100000; muestra la imagen del QR (`QRCoder`), el token y la URL del portal web (puerto `5150`), con botón para copiarla.
- **Divisas:** Frankfurter v2 se llama directamente desde la app (cantidad manual o saldo de una cuenta propia). Es informativa: no modifica saldos.
- **Agencias:** `WebView` con `Resources/Raw/agencias_movil.html` (Leaflet + **OSRM Table** para la agencia más conveniente + **OSRM Route** con rutas alternativas, la misma lógica que el portal), con la ubicación GPS del celular o la ubicación de prueba de la ESPE.
- **Paquetes NuGet nuevos:** `ZXing.Net.Maui.Controls` 0.6.0 (última versión compatible con net9) y `QRCoder` 1.9.0. `MauiProgram.cs` registra `.UseBarcodeReader()`.
- **Permisos (`Platforms/Android/AndroidManifest.xml`):** `CAMERA`, `ACCESS_FINE_LOCATION` y `ACCESS_COARSE_LOCATION`; cámara y GPS se declaran como no obligatorios. Se piden en tiempo de ejecución la primera vez que se usan.
- **Conexión:** no cambia. `INICIAR_MOVIL.bat` ya redirige con `adb reverse` los puertos `62278` (servidor) y `5150` (portal). El mapa, OSRM y Frankfurter necesitan internet en el celular.
- **Emulador con poco espacio:** el APK Debug es grande; para instalarlo en un emulador x64 conviene compilar en Release solo para esa arquitectura (unos 28 MB):
  `dotnet build -c Release -f net9.0-android -p:RuntimeIdentifiers=android-x64 -p:AndroidPackageFormats=apk`
- Los `FaultException<MashupFault>` del servicio se muestran con el mismo título que en el portal (operación no válida, acceso denegado, no encontrado, servidor no disponible).
