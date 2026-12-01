# EurekaBankMashup (Java 21 + Jakarta EE + Hibernate ORM + MySQL + APIs REST)

Proyecto web Maven completo que implementa las **3 partes prácticas** del taller *Mashup Web EurekaBank*:

1. **Parte 1 — Core Bancario + Conversión Monetaria:** Autenticación con BCrypt, gestión de cuentas, saldos, depósitos/retiros con bloqueo pesimista (`PESSIMISTIC_WRITE`), historial de movimientos y conversión de divisas consumiendo **Frankfurter API** (`https://api.frankfurter.dev/v2/rate/`).
2. **Parte 2 — Módulo de Pagos mediante Códigos QR:** Administración de establecimientos, generación de QR PNG con **ZXing**, escaneo por cámara (**html5-qrcode**) o ingreso manual, confirmación con CSRF e idempotencia, débito/crédito atómico ACID, comprobante electrónico e historial de pagos.
3. **Parte 3 — Localizador de Agencias y Mejor Ruta:** API REST `/api/agencias` con Hibernate/JPA + Gson, mapa interactivo con **Leaflet + OpenStreetMap**, ubicación del cliente con **Geolocation API** (y selección manual/clic en mapa) y cálculo/comparación de rutas alternativas con **OSRM**.

---

## Credenciales de prueba
| Rol | Usuario | Contraseña |
|---|---|---|
| Cliente | `monster` | `eureka123` |
| Administrador | `admin` | `admin123` |

## URLs principales (en Payara Server)
- Inicio / Login: `http://localhost:8080/EurekaBankMashup/`
- Dashboard: `http://localhost:8080/EurekaBankMashup/dashboard`
- Mis Cuentas (Depósitos / Retiros): `http://localhost:8080/EurekaBankMashup/cuentas`
- Movimientos: `http://localhost:8080/EurekaBankMashup/movimientos`
- Conversión Monetaria (Frankfurter API): `http://localhost:8080/EurekaBankMashup/conversion`
- Pagos QR: `http://localhost:8080/EurekaBankMashup/pago-qr`
- Historial de Pagos QR: `http://localhost:8080/EurekaBankMashup/pagos/historial`
- Panel Admin QR (requiere rol `ADMIN`): `http://localhost:8080/EurekaBankMashup/admin/qr`
- Localizador de Agencias y Rutas (Leaflet + OSRM): `http://localhost:8080/EurekaBankMashup/agencias.jsp`
- API REST de Agencias (JSON): `http://localhost:8080/EurekaBankMashup/api/agencias`

---

## Cómo migrar de MySQL local (Docker) a Amazon RDS (AWS)

1. Crea tu instancia **Amazon RDS for MySQL 8.0** (`eurekabank-mysql`) con acceso público habilitado y regla de entrada en el Security Group para el puerto `3306` desde tu IP.
2. Conéctate desde **MySQL Workbench** al endpoint de AWS RDS y ejecuta el script completo [sql/eurekabank_schema.sql](sql/eurekabank_schema.sql).
3. Edita el archivo [src/main/resources/db.properties](src/main/resources/db.properties) con tus datos de AWS RDS:
   ```properties
   db.host=eurekabank-mysql.xxxxx.us-east-1.rds.amazonaws.com
   db.port=3306
   db.name=eurekabank_db
   db.user=admin_eureka
   db.password=TU_CONTRASEÑA_AWS
   db.ssl=true
   ```
   *(Opcionalmente también puedes definir las variables de entorno `EUREKA_DB_HOST`, `EUREKA_DB_PORT`, `EUREKA_DB_NAME`, `EUREKA_DB_USER`, `EUREKA_DB_PASSWORD` y `EUREKA_DB_SSL=true` sin tocar archivos).*
4. Ejecuta **Clean and Build** y despliega nuevamente en Payara Server (desde NetBeans o con `asadmin deploy --force target/EurekaBankMashup.war`).

## Cómo abrir en Apache NetBeans
1. En NetBeans: `File -> Open Project` y selecciona la carpeta `EurekaBankMashup`.
2. Registra **Payara Server** en la pestaña `Services -> Servers -> Add Server`.
3. Haz clic derecho sobre el proyecto -> **Clean and Build** -> **Run**.
