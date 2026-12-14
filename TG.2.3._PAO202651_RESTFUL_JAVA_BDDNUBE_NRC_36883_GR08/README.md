# TG.2.3 - EurekaBank RESTful Java con Base de Datos en la Nube (AWS RDS MySQL)

- **Universidad:** Universidad de las Fuerzas Armadas ESPE
- **Asignatura:** Arquitectura de Software — NRC 36883 (PAO 202651)
- **Grupo:** GR08 (Gustavo Molina, Daniela Tituaña)
- **Arquitectura:** Servidor JAX-RS RESTful Java (Payara Server 7, puerto local `8080`) + Base de Datos **MySQL 8.0 en Amazon RDS** + 4 Clientes (Consola Java, Escritorio Swing, Web JSP/Servlet, Móvil Android).

## Estructura del Proyecto

- `01. UML/` — ERS, ECUD y diagramas UML
- `02. MER/` — Modelos conceptual, lógico y físico (PowerDesigner)
- `03. BDD/` — `Crea_BD.sql` (adaptado para AWS RDS MySQL 8.0), `Carga_Datos.sql` y `MASHUP_Tablas.sql`
- `04. Servidor/` — Servicio RESTful JAX-RS (`WS_EurekaBank`) y librerías JAR (`mysql-connector-j-8.0.33.jar`, `gson-2.7.jar`, `jsse-2.0.5.jar`)
- `04. CLIECONSO/` — Cliente Consola Java
- `04. CLIESC/` — Cliente Escritorio Java Swing
- `04. CLIWEB/` — Cliente Web JSP / Servlet
- `04. CLIEMOV/` — Cliente Móvil Android (Gradle)
- `05. Documentacion/` — Diccionario de datos, manual técnico y presentación

## Configuración rápida de AWS RDS

1. En **MySQL Workbench**, conéctate al endpoint de tu instancia **AWS RDS for MySQL 8.0** y ejecuta:
   - `03. BDD/Crea_BD.sql`
   - `03. BDD/Carga_Datos.sql`
2. Ejecuta `CONFIGURAR_AWS_RDS.bat` (o la opción `[A]` en `MENU_PRINCIPAL.bat`) e ingresa tu endpoint, usuario y contraseña de AWS RDS.
3. Compila `04. Servidor/WS_EurekaBank` (Clean & Build en NetBeans o `javac`) y despliega en Payara Server 7 usando `04. Servidor/INICIAR_SERVIDOR_REST.bat`.
4. Ejecuta y prueba los 4 clientes desde `MENU_PRINCIPAL.bat`.

## Trabajar en la misma red local (Cambiar servidor)

- **Cambiar servidor (red local, sin túnel):** la consola muestra *1. Iniciar sesión / 2. Cambiar servidor / 3. Salir* antes del login; el escritorio tiene el menú **Servidor → Cambiar servidor...** en la ventana de login, y el título muestra el servidor en uso. Muestran el servidor actual y su origen, piden la IP del equipo servidor (por ejemplo `192.168.100.10`), la validan, prueban la conexión y la guardan para la próxima vez. Con solo la IP se usa el puerto `8080`; también aceptan `IP:puerto` o una URL completa. *Borrar IP guardada* vuelve a la `servidor_ip.txt`.
- **Dónde se guarda:** por usuario de Windows en `%APPDATA%\EurekaBankGR08\servidor_TG23_REST_JAVA.txt`, fuera del repositorio (cada laptop tiene la suya). La opción `[8]` (`CAMBIAR_IP_SERVIDOR.bat`) también lo escribe. Prioridad: variable de entorno `EUREKABANK_REST_URL` → IP guardada → `servidor_ip.txt` → localhost.
- **Equipo servidor:** ejecutar `04. Servidor/DESBLOQUEAR_FIREWALL.bat` como administrador (muestra la IPv4; también aparece con `ipconfig`) e iniciar Payara con `04. Servidor/INICIAR_SERVIDOR_REST.bat` (puerto `8080`).
- **Equipo cliente:** abrir la consola o el escritorio, elegir **Cambiar servidor** y escribir la IP del equipo servidor.

## MASHUP (taller "TALLER MASHUP EUREKABANK JAVA_MySQL")

El MASHUP integra tres servicios externos con EurekaBank sobre la misma base `eurekabank`, con los mismos usuarios y cuentas:

1. **Conversión monetaria:** saldo de la cuenta + tasas de [Frankfurter](https://frankfurter.dev) (cálculo con `BigDecimal`).
2. **Pagos con código QR:** el cliente escanea el QR del comercio (cámara con `html5-qrcode` o imagen) y el servidor debita y acredita en una sola transacción ACID, con clave de idempotencia.
3. **Localizador de agencias:** mapa Leaflet/OpenStreetMap, geolocalización del navegador y rutas con OSRM.

La lógica (entidades JPA, repositorios y transacciones) vive en el servidor REST, con **Hibernate 7 + JPA** (jars en `WEB-INF/lib`, `persistence.xml` con la unidad `EurekaBankPU`). Lo que ya existía con JDBC no cambió. El cliente web solo tiene Servlets + JSP y llama a Frankfurter, Leaflet y OSRM desde el navegador o el servlet. La interfaz del MASHUP está en el cliente web y en la app móvil (ver "MASHUP en la app móvil").

### Orden de los scripts SQL

1. `03. BDD/Crea_BD.sql`
2. `03. BDD/Carga_Datos.sql`
3. `03. BDD/MASHUP_Tablas.sql`: crea `establecimientos`, `codigos_qr`, `pagos` y `agencias`; agrega los tipos de movimiento `011`–`014`, el comercio de prueba (cliente `00009`, cuenta `00300001`, QR `a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0`) y 6 agencias (`AGE006` inactiva).

La conexión usa las mismas variables `EUREKABANK_RDS_*` (o los valores de `AccesoDB`) que el resto del servidor.

### Recurso REST del MASHUP

Recurso `MashupResource` en `http://localhost:8080/Rest_EurekaBank/webresources/mashup`:

| Método | Ruta | Uso |
|--------|------|-----|
| GET | `perfil/{usuario}` | Datos del usuario y rol (CLIENTE o ADMIN) |
| GET | `cuentas/{usuario}` | Cuentas activas del cliente |
| GET | `comercio?usuario=…&token=…` | Establecimiento asociado a un token QR vigente |
| POST | `pagos` | Pago QR: débito y crédito (tipos `011`/`012`), idempotente |
| GET | `pagos/{referencia}?usuario=…` | Comprobante |
| GET | `pagos?usuario=…` | Historial del cliente |
| GET / POST | `admin/establecimientos` | Listar / registrar establecimientos (RF11, genera su QR) |
| POST | `admin/establecimientos/{id}/qr` | Generar un nuevo QR (RF12) |
| GET | `admin/qr`, `admin/qr/{id}` | Códigos QR y su contenido |
| GET | `admin/pagos` | Todos los pagos |
| POST | `admin/pagos/{referencia}/anulacion` | Anular un pago (RF21, tipos `013`/`014`) |
| GET | `agencias` | Agencias activas con coordenadas |

Los cuerpos y respuestas son JSON. Los errores devuelven `400`, `403`, `404` o `500` con `{"mensaje": "…"}`. Las rutas `admin/…` validan que el usuario tenga el permiso de administrador (como `MONSTER`).

### Páginas del cliente web (`RestClienteWeb`)

| Ruta | Página | Acceso |
|------|--------|--------|
| `/conversion` | Conversión monetaria (Frankfurter) | Cliente |
| `/pago-qr` | Escanear o subir el QR del comercio | Cliente |
| `/pago/qr?token=…` → `/pago/confirmar` | Confirmar el pago (CSRF + clave de idempotencia) | Cliente |
| `/pago/comprobante?referencia=…` | Comprobante del pago | Cliente |
| `/pagos/historial` | Historial de pagos QR | Cliente |
| `/agencias` | Mapa de agencias y rutas (Leaflet + OSRM) | Cliente y admin |
| `/api/agencias` | Agencias activas en JSON (lo consume el mapa) | Con sesión |
| `/admin/establecimientos` | Registrar establecimientos (RF11), generar QR (RF12) y anular pagos (RF21) | Admin |
| `/qr/imagen?id=…` | Imagen PNG del QR (ZXing) | Admin |
| `/logout` | Cerrar sesión | Con sesión |

Los enlaces del MASHUP aparecen en la barra de `index.jsp` después de "Transferencia". Compila `WS_EurekaBank` y `RestClienteWeb` en NetBeans (Clean & Build) antes de `04. Servidor/INICIAR_SERVIDOR_REST.bat`, que despliega los `.war` de `dist/`. El cliente web resuelve el servidor igual que `EurekaController`: IP guardada en la sesión, variable `EUREKABANK_REST_URL` o `localhost:8080`.

### Usuarios de prueba del MASHUP

| Usuario | Clave | Rol |
|---------|-------|-----|
| stiven | stiven123 | Cliente (`00006`, cuenta `00200001`) |
| daniela | daniela123 | Cliente (cuenta `00200002`) |
| MONSTER | MONSTER9 | Administrador |

Prueba rápida: inicia sesión como `stiven`, abre "Pagar mediante QR" y usa el token `a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0` (Supermercado Los Andes). Luego revisa el comprobante, el historial y, como `MONSTER`, la anulación en "Administración QR".

## MASHUP en la app móvil

La app Android `RestClienteMovil` consume el recurso `/Rest_EurekaBank/webresources/mashup` (JSON con `HttpURLConnection` + `org.json`), sin cambios en el servidor. Al entrar, el menú principal agrega la sección **MASHUP** según el rol que devuelve `GET mashup/perfil/{usuario}`:

| Rol | Opciones |
|-----|----------|
| Cliente | Pagar con QR, Historial de pagos QR, Conversión de divisas, Agencias (mapa y rutas) |
| Administrador (`MONSTER`) | Establecimientos y QR, Pagos QR (anular), Conversión de divisas, Agencias (mapa y rutas) |

- **Pagar con QR:** cámara (`zxing-android-embedded`) o, como respaldo, pegar/escribir `EUREKABANK|PAY|<token>` o solo el token (UUID). La app muestra los datos del comercio que devuelve el servidor (`identificarComercio`), el cliente elige la cuenta origen y **escribe el importe** (mayor que cero, máximo dos decimales), igual que en el cliente web Java. Cada intento de pago lleva una clave de idempotencia (UUID) que se **reutiliza si se reintenta** (también tras girar la pantalla); si el servidor responde `DUPLICADO`, la app avisa que el pago ya se registró. Luego muestra el comprobante y el historial de pagos QR.
- **Establecimientos y QR (admin):** registrar establecimiento (RUC de 13 dígitos y cuenta receptora; el servidor genera su QR), ver la imagen del QR vigente (`contenidoCodigoQR`, dibujada con ZXing) y generar uno nuevo. **Pagos QR (admin):** lista de pagos y anulación (reverso).
- **Divisas:** Frankfurter v2 se llama directamente desde la app (cantidad manual o saldo de una cuenta propia). Es informativa: no modifica saldos.
- **Agencias:** `WebView` con `assets/agencias_movil.html` (Leaflet + **OSRM Table** para la agencia más conveniente + **OSRM Route** con rutas alternativas), con la ubicación GPS del celular o la ubicación de prueba de la ESPE. Las agencias vienen de `listarAgencias`.
- **Modelo Java vs. .NET:** el servidor Java usa un **QR estático por establecimiento** y el cliente escribe el importe; no tiene solicitudes con vencimiento, ni cancelación, ni activar/desactivar establecimientos. La app refleja exactamente lo que ofrece el servidor y el cliente web Java (no se modificó el servidor).
- **Dependencia nueva (`app/build.gradle`):** `com.journeyapps:zxing-android-embedded:4.3.0`.
- **Permisos (`AndroidManifest.xml`):** se agregó `CAMERA` (cámara declarada como no obligatoria); la ubicación ya estaba declarada. También se declaran las actividades del paquete `ec.edu.monster.mashup` y la `CaptureActivity` del escáner.
- **Conexión:** no cambia. El MASHUP usa el mismo host configurado en el login (`127.0.0.1:8080` con `adb reverse`, IP local o túnel Cloudflare); `INICIAR_MOVIL.bat` ya redirige el puerto 8080. El mapa, OSRM y Frankfurter necesitan internet en el celular.
- **Código:** `ec/edu/monster/ws/MashupApiClient.java` (REST; los errores `{ "mensaje" }` con 400/403/404/500 se muestran al usuario) y el paquete `ec/edu/monster/mashup/` (pantallas). En `MainActivity.kt` solo se agregó la llamada `MashupMenu.agregar(...)`; login, movimientos, depósito, retiro y transferencia no cambiaron.
