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

## MASHUP (taller "TALLER MASHUP EUREKABANK JAVA_MySQL")

El MASHUP integra tres servicios externos con EurekaBank sobre la misma base `eurekabank`, con los mismos usuarios y cuentas:

1. **Conversión monetaria:** saldo de la cuenta + tasas de [Frankfurter](https://frankfurter.dev) (cálculo con `BigDecimal`).
2. **Pagos con código QR:** el cliente escanea el QR del comercio (cámara con `html5-qrcode` o imagen) y el servidor debita y acredita en una sola transacción ACID, con clave de idempotencia.
3. **Localizador de agencias:** mapa Leaflet/OpenStreetMap, geolocalización del navegador y rutas con OSRM.

La lógica (entidades JPA, repositorios y transacciones) vive en el servidor REST, con **Hibernate 7 + JPA** (jars en `WEB-INF/lib`, `persistence.xml` con la unidad `EurekaBankPU`). Lo que ya existía con JDBC no cambió. El cliente web solo tiene Servlets + JSP y llama a Frankfurter, Leaflet y OSRM desde el navegador o el servlet. La interfaz del MASHUP está solo en el cliente web.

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
