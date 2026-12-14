# TG.2.1 - EurekaBank SOAP Java con Base de Datos en la Nube (AWS RDS MySQL)

- **Universidad:** Universidad de las Fuerzas Armadas ESPE
- **Asignatura:** Arquitectura de Software — NRC 36883 (PAO 202651)
- **Grupo:** GR08 (Gustavo Molina, Daniela Tituaña)
- **Arquitectura:** Servicio web SOAP JAX-WS (Jakarta EE 11 en Payara Server 7, puerto local `8080`) + Base de Datos **MySQL 8.0 en Amazon RDS** + 4 clientes (Consola Java, Escritorio Swing, Web JSP/Servlets, Móvil Android con ksoap2).

## Estructura del Proyecto

- `01. UML/`: ERS, ECUD y diagramas UML.
- `02. MER/`: modelos conceptual, lógico y físico.
- `03. BDD/`: `Crea_BD.sql`, `Carga_Datos.sql` y `MASHUP_Tablas.sql`.
- `04. Servidor/`: servicio SOAP `WS_EurekaBank_SOAP` (NetBeans, JDBC con MySQL Connector/J 8.0.33).
- `04. CLIECONSO/`: cliente de consola `SoapClienteConsola`.
- `04. CLIESC/`: cliente de escritorio Swing `SoapClienteEscritorio`.
- `04. CLIWEB/`: cliente web JSP + Servlet `SoapClienteWeb`, desplegado en el mismo Payara.
- `04. CLIEMOV/`: cliente Android `SoapClienteMovil` (ksoap2-android 3.6.4).
- `05. Documentacion/`: diccionario de datos, manual técnico, presentación y capturas de AWS RDS.

## Servicio SOAP

- **WSDL:** `http://localhost:8080/WS_EurekaBank_SOAP/WSEurekaBank?wsdl`
- **Namespace:** `http://ws.monster.edu.ec/`

| Operación | Parámetros | Respuesta |
|-----------|------------|-----------|
| `validarIngreso` | `usuario`, `clave` | `boolean` (usuario con estado `ACTIVO`) |
| `listarCuentas` | — | lista de `CuentaDTO` (cuenta, cliente, saldo, moneda, estado, contMov) |
| `obtenerCuenta` | `cuenta` | `CuentaDTO` |
| `leerMovimientos` | `cuenta` | lista de `Movimiento` (nromov, fecha, tipo, acción, importe) |
| `registrarDeposito` | `cuenta`, `importe`, `codEmp` | `OperationResult` (tipo `003`) |
| `registrarRetiro` | `cuenta`, `importe`, `codEmp` | `OperationResult` (tipo `004`, valida el saldo) |
| `registrarTransferencia` | `cuentaOrigen`, `cuentaDestino`, `importe`, `codEmp` | `OperationResult` (tipos `009` / `008`) |

Cada operación se ejecuta en una transacción ACID: `SELECT … FOR UPDATE`, commit y rollback. Además incrementa `int_cuencontmov` y guarda la cuenta de referencia en las transferencias.

Si la operación no es válida (saldo insuficiente, cuenta inexistente o importe ≤ 0), el servicio devuelve `success=false` con el mensaje. Los errores de base de datos llegan como SOAP Fault.

## Requisitos

- JDK 21 (Eclipse Temurin u Oracle).
- Payara Server 7 en `C:\payara7`.
- NetBeans: opcional, porque los scripts compilan con `javac` si falta el `.war` o el `.jar`.
- Android SDK o Android Studio, solo para el cliente móvil.
- `cloudflared`, opcional, solo para el túnel público.

## Configuración rápida de AWS RDS

1. En **MySQL Workbench**, conéctate al endpoint de la instancia **AWS RDS for MySQL 8.0** y ejecuta:
   - `03. BDD/Crea_BD.sql`
   - `03. BDD/Carga_Datos.sql`
2. Ejecuta `CONFIGURAR_AWS_RDS.bat` (opción `[A]` del menú) e ingresa el endpoint, el usuario y la contraseña.
   - El script actualiza `AccesoDB.java` y borra el `.war` anterior, para que el siguiente inicio lo recompile.
   - Alternativa sin tocar el código: define las variables de entorno `EUREKABANK_RDS_HOST`, `EUREKABANK_RDS_PORT`, `EUREKABANK_RDS_DB`, `EUREKABANK_RDS_USER` y `EUREKABANK_RDS_PASS` antes de iniciar Payara. Tienen prioridad sobre los valores del código.
   - No subas la contraseña real al repositorio: el valor versionado es el marcador `TU_PASSWORD_AWS_RDS`.
3. Ejecuta `04. Servidor/INICIAR_SERVIDOR_SOAP.bat` (opción `[0]`). El script:
   - inicia Payara;
   - compila los `.war` si no existen;
   - despliega `WS_EurekaBank_SOAP` y `SoapClienteWeb`;
   - abre el WSDL.

## Configuración de los clientes

- **Consola y escritorio:** leen la URL del servidor de `servidor_ip.txt` (por defecto `http://localhost:8080`). La variable de entorno `EUREKABANK_SOAP_URL` tiene prioridad.
- **Cambiar de servidor:** `CAMBIAR_IP_SERVIDOR.bat <IP o URL>` (opción `[8]`) actualiza `servidor_ip.txt` el servidor por defecto de la app móvil y la IP guardada de este equipo.
- **Cambiar servidor (red local, sin túnel):** la consola muestra *1. Iniciar sesión / 2. Cambiar servidor / 3. Salir* antes del login; el escritorio tiene el menú **Servidor → Cambiar servidor...** en la ventana de login, y el título muestra el servidor en uso. Muestran el servidor actual y su origen, piden la IP del equipo servidor (por ejemplo `192.168.100.10`), la validan, prueban la conexión y la guardan para la próxima vez. Con solo la IP se usa el puerto `8080`; también aceptan `IP:puerto` o una URL completa. *Borrar IP guardada* vuelve a la configuración del proyecto.
- **Dónde se guarda:** por usuario de Windows en `%APPDATA%\EurekaBankGR08\servidor_TG21_SOAP_JAVA.txt`, fuera del repositorio (cada laptop tiene la suya). La opción `[8]` (`CAMBIAR_IP_SERVIDOR.bat`) también lo escribe. Prioridad: variable de entorno `EUREKABANK_SOAP_URL` → IP guardada → configuración del proyecto → localhost.
- **App móvil:** el servidor también se cambia desde el botón "Configurar Servidor" de la pantalla de inicio.
- **Cliente web:** corre en el mismo Payara que el servicio y usa `localhost:8080` (parámetro `EUREKABANK_SOAP_URL` en `web.xml`). Desde otra laptop se abre `http://<IP>:8080/SoapClienteWeb/Login.jsp`.
- **Otra laptop en la red local:** ejecuta `04. Servidor/DESBLOQUEAR_FIREWALL.bat` como administrador. Abre los puertos 8080 y 3306.
- **Túnel Cloudflare:** opción `[7]`. Publica el puerto 8080, así una sola URL `https://….trycloudflare.com` sirve para la web, el WSDL, la app móvil y los clientes de otra laptop.
- **Celular por USB o Wi-Fi:** `INICIAR_MOVIL.bat` y `CONECTAR_CELULAR_WIFI.bat` redirigen el puerto 8080 con `adb reverse`, así la app funciona con `127.0.0.1:8080`.

## Usuarios de prueba

| Usuario | Clave |
|---------|-------|
| MONSTER | MONSTER9 |
| stiven | stiven123 |
| daniela | daniela123 |

## Menú principal

`MENU_PRINCIPAL.bat` reúne todas las opciones:

| Opción | Acción |
|--------|--------|
| `[0]` | Iniciar el servidor |
| `[1]` | Cliente de escritorio |
| `[2]` | Cliente de consola |
| `[3]` | Cliente web |
| `[4]` | Cliente móvil |
| `[5]` | Desbloquear el firewall |
| `[6]` | Conectar el celular por Wi-Fi |
| `[7]` | Túnel Cloudflare |
| `[8]` | Cambiar la IP del servidor |
| `[A]` | Configurar AWS RDS |

## MASHUP (taller "TALLER MASHUP EUREKABANK JAVA_MySQL")

El MASHUP integra tres servicios externos con EurekaBank sobre la misma base `eurekabank`, con los mismos usuarios y cuentas:

1. **Conversión monetaria:** saldo de la cuenta + tasas de [Frankfurter](https://frankfurter.dev) (cálculo con `BigDecimal`).
2. **Pagos con código QR:** el cliente escanea el QR del comercio (cámara con `html5-qrcode` o imagen) y el servidor debita y acredita en una sola transacción ACID, con clave de idempotencia.
3. **Localizador de agencias:** mapa Leaflet/OpenStreetMap, geolocalización del navegador y rutas con OSRM.

La lógica (entidades JPA, repositorios y transacciones) vive en el servidor SOAP, con **Hibernate 7 + JPA** (jars en `WEB-INF/lib`, `persistence.xml` con la unidad `EurekaBankPU`). Lo que ya existía con JDBC no cambió. El cliente web solo tiene Servlets + JSP y llama a Frankfurter, Leaflet y OSRM desde el navegador o el servlet. La interfaz del MASHUP está en el cliente web y en la app móvil (ver "MASHUP en la app móvil").

### Orden de los scripts SQL

1. `03. BDD/Crea_BD.sql`
2. `03. BDD/Carga_Datos.sql`
3. `03. BDD/MASHUP_Tablas.sql`: crea `establecimientos`, `codigos_qr`, `pagos` y `agencias`; agrega los tipos de movimiento `011`–`014`, el comercio de prueba (cliente `00009`, cuenta `00300001`, QR `a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0`) y 6 agencias (`AGE006` inactiva).

La conexión usa las mismas variables `EUREKABANK_RDS_*` (o los valores de `AccesoDB`) que el resto del servidor.

### Servicio SOAP del MASHUP

Servicio `WSMashup` (WSDL `http://localhost:8080/WS_EurekaBank_SOAP/WSMashup?wsdl`):

| Operación | Uso |
|-----------|-----|
| `perfil`, `cuentasCliente` | Datos del usuario (rol CLIENTE o ADMIN) y sus cuentas activas |
| `identificarComercio` | Establecimiento asociado a un token QR vigente |
| `procesarPago` | Débito al cliente y crédito al comercio (tipos `011`/`012`), idempotente |
| `comprobante`, `historialPagos` | Comprobante y pagos del cliente |
| `listarEstablecimientos`, `registrarEstablecimiento` | RF11 (al registrar se genera su QR) |
| `generarCodigoQR`, `listarCodigosQR`, `contenidoCodigoQR` | RF12 |
| `listarPagos`, `anularPago` | RF21 (reverso con tipos `013`/`014`) |
| `listarAgencias` | Agencias activas con coordenadas |

Las operaciones de administración validan que el usuario tenga el permiso de administrador (como `MONSTER`).

### Páginas del cliente web (`SoapClienteWeb`)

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
| `/Login.jsp?salir=1` | Cerrar sesión (invalida la sesión) | Con sesión |

Los enlaces del MASHUP aparecen en la barra de `index.jsp` después de "Transferencia". `04. Servidor/INICIAR_SERVIDOR_SOAP.bat` compila también el paquete `ec.edu.monster.mashup` y copia `persistence.xml`.

### Usuarios de prueba del MASHUP

| Usuario | Clave | Rol |
|---------|-------|-----|
| stiven | stiven123 | Cliente (`00006`, cuenta `00200001`) |
| daniela | daniela123 | Cliente (cuenta `00200002`) |
| MONSTER | MONSTER9 | Administrador |

Prueba rápida: inicia sesión como `stiven`, abre "Pagar mediante QR" y usa el token `a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0` (Supermercado Los Andes). Luego revisa el comprobante, el historial y, como `MONSTER`, la anulación en "Administración QR".

## MASHUP en la app móvil

La app Android `SoapClienteMovil` consume el servicio `WSMashup` (`/WS_EurekaBank_SOAP/WSMashup`) con ksoap2, sin cambios en el servidor. Al entrar, el menú principal agrega la sección **MASHUP** según el rol que devuelve `perfil`:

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
- **Código:** `ec/edu/monster/ws/MashupApiClient.java` (ksoap2; los SOAP Fault se muestran como mensaje) y el paquete `ec/edu/monster/mashup/` (pantallas). En `MainActivity.kt` solo se agregó la llamada `MashupMenu.agregar(...)`; login, movimientos, depósito, retiro y transferencia no cambiaron.
