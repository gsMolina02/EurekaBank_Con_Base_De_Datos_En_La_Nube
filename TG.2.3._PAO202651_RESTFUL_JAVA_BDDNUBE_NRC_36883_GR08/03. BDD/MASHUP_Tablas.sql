-- =============================================================================
-- Universidad de las Fuerzas Armadas ESPE - Arquitectura de Software
-- NRC 36883 - Grupo 08 (Gustavo Molina, Daniela Tituaña)
-- Archivo: MASHUP_Tablas.sql
-- Taller "MASHUP EUREKABANK JAVA_MySQL": tablas de Pagos QR y Agencias.
-- Ejecutar DESPUÉS de Crea_BD.sql y Carga_Datos.sql (MySQL 8.0 / AWS RDS).
--
-- Adaptación al esquema eurekabank: las cuentas se identifican con
-- Cuenta.chr_cuencodigo CHAR(8) y los clientes con Cliente.chr_cliecodigo CHAR(5)
-- (en el taller son BIGINT). El resto de columnas sigue el taller.
-- =============================================================================

SET NAMES utf8mb4;
USE eurekabank;

DROP TABLE IF EXISTS pagos;
DROP TABLE IF EXISTS codigos_qr;
DROP TABLE IF EXISTS establecimientos;
DROP TABLE IF EXISTS agencias;

-- -----------------------------------------------------------------------------
-- PARTE 2: PAGOS MEDIANTE CÓDIGOS QR
-- -----------------------------------------------------------------------------

CREATE TABLE establecimientos (
    id_establecimiento   BIGINT AUTO_INCREMENT PRIMARY KEY,
    nombre               VARCHAR(120) NOT NULL,
    ruc                  VARCHAR(20) NOT NULL UNIQUE,
    direccion            VARCHAR(200),
    telefono             VARCHAR(20),
    correo               VARCHAR(120),
    id_cuenta_receptora  CHAR(8) NOT NULL,
    estado               VARCHAR(20) NOT NULL DEFAULT 'ACTIVO',
    fecha_registro       TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_establecimiento_cuenta
        FOREIGN KEY (id_cuenta_receptora) REFERENCES Cuenta (chr_cuencodigo),
    CONSTRAINT uq_cuenta_comercio UNIQUE (id_cuenta_receptora)
) ENGINE = INNODB;

CREATE TABLE codigos_qr (
    id_qr                BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_establecimiento   BIGINT NOT NULL,
    token                CHAR(36) NOT NULL UNIQUE,
    estado               VARCHAR(20) NOT NULL DEFAULT 'ACTIVO',
    fecha_creacion       TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    fecha_expiracion     DATETIME NULL,
    CONSTRAINT fk_qr_establecimiento
        FOREIGN KEY (id_establecimiento) REFERENCES establecimientos (id_establecimiento)
) ENGINE = INNODB;

CREATE TABLE pagos (
    id_pago              BIGINT AUTO_INCREMENT PRIMARY KEY,
    referencia           VARCHAR(50) NOT NULL UNIQUE,
    id_cliente           CHAR(5) NOT NULL,
    id_cuenta_origen     CHAR(8) NOT NULL,
    id_establecimiento   BIGINT NOT NULL,
    id_qr                BIGINT NOT NULL,
    importe              DECIMAL(15,2) NOT NULL,
    moneda               CHAR(3) NOT NULL DEFAULT 'USD',
    estado               VARCHAR(20) NOT NULL DEFAULT 'PENDIENTE',
    clave_idempotencia   VARCHAR(64) NOT NULL UNIQUE,
    fecha_pago           TIMESTAMP NULL,
    fecha_creacion       TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_pago_cliente
        FOREIGN KEY (id_cliente) REFERENCES Cliente (chr_cliecodigo),
    CONSTRAINT fk_pago_cuenta
        FOREIGN KEY (id_cuenta_origen) REFERENCES Cuenta (chr_cuencodigo),
    CONSTRAINT fk_pago_establecimiento
        FOREIGN KEY (id_establecimiento) REFERENCES establecimientos (id_establecimiento),
    CONSTRAINT fk_pago_qr
        FOREIGN KEY (id_qr) REFERENCES codigos_qr (id_qr),
    CONSTRAINT chk_pago_importe CHECK (importe > 0)
) ENGINE = INNODB;

-- Tipos de movimiento del pago QR (equivalen a PAGO_QR_SALIDA / PAGO_QR_ENTRADA del taller)
-- y de su anulación autorizada (RF21).
INSERT IGNORE INTO TipoMovimiento VALUES ('011', 'Pago QR - Salida', 'SALIDA', 'ACTIVO');
INSERT IGNORE INTO TipoMovimiento VALUES ('012', 'Pago QR - Ingreso', 'INGRESO', 'ACTIVO');
INSERT IGNORE INTO TipoMovimiento VALUES ('013', 'Anulacion Pago QR - Ingreso', 'INGRESO', 'ACTIVO');
INSERT IGNORE INTO TipoMovimiento VALUES ('014', 'Anulacion Pago QR - Salida', 'SALIDA', 'ACTIVO');

-- Establecimiento de prueba: titular comercial registrado en Cliente con su cuenta receptora
-- (saldo inicial USD 1.000,00 como en la prueba integral del taller).
INSERT IGNORE INTO Cliente VALUES ('00009', 'LOS ANDES', 'S.A.', 'SUPERMERCADO', '17999999', 'QUITO',
    'AV. PRINCIPAL Y CALLE CENTRAL', '022345678', 'pagos@losandes.example');
INSERT IGNORE INTO Cuenta VALUES ('00300001', '02', '001', '0001', '00009', 1000.00, CURDATE(), 'ACTIVO', 1, '123456');
INSERT IGNORE INTO Movimiento VALUES ('00300001', 1, CURDATE(), '0001', '001', 1000.00, NULL);

INSERT INTO establecimientos (nombre, ruc, direccion, telefono, correo, id_cuenta_receptora)
VALUES ('Supermercado Los Andes', '1799999999001', 'Av. Principal y Calle Central',
        '022345678', 'pagos@losandes.example', '00300001');

-- Código QR activo del establecimiento (contenido del QR: EUREKABANK|PAY|<token>)
INSERT INTO codigos_qr (id_establecimiento, token, estado)
VALUES (1, 'a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0', 'ACTIVO');

-- -----------------------------------------------------------------------------
-- PARTE 3: AGENCIAS (Leaflet + OpenStreetMap + OSRM)
-- -----------------------------------------------------------------------------

CREATE TABLE agencias (
    id_agencia       BIGINT AUTO_INCREMENT PRIMARY KEY,
    codigo           VARCHAR(15) NOT NULL UNIQUE,
    nombre           VARCHAR(100) NOT NULL,
    direccion        VARCHAR(200) NOT NULL,
    ciudad           VARCHAR(80) NOT NULL,
    provincia        VARCHAR(80) NOT NULL,
    telefono         VARCHAR(20),
    correo           VARCHAR(120),
    latitud          DECIMAL(10,7) NOT NULL,
    longitud         DECIMAL(10,7) NOT NULL,
    horario          VARCHAR(150),
    servicios        VARCHAR(500),
    estado           ENUM('ACTIVA','INACTIVA') NOT NULL DEFAULT 'ACTIVA',
    fecha_registro   TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_agencia_estado (estado)
) ENGINE = INNODB;

-- Datos ilustrativos (al menos cinco agencias con coordenadas válidas).
-- AGE006 está INACTIVA para la prueba MAP04 (no debe aparecer en el mapa).
INSERT INTO agencias
    (codigo, nombre, direccion, ciudad, provincia, telefono, correo, latitud, longitud, horario, servicios, estado)
VALUES
    ('AGE001', 'Agencia EurekaBank Centro', 'Centro de Quito', 'Quito', 'Pichincha',
     '022345678', 'centro@eurekabank.com', -0.220164, -78.512327,
     'Lunes a viernes 09:00-17:00', 'Cajeros, depósitos, retiros, créditos', 'ACTIVA'),
    ('AGE002', 'Agencia EurekaBank Norte', 'Sector norte de Quito', 'Quito', 'Pichincha',
     '022345679', 'norte@eurekabank.com', -0.151820, -78.484120,
     'Lunes a viernes 09:00-17:00', 'Cajeros, depósitos, retiros, atención al cliente', 'ACTIVA'),
    ('AGE003', 'Agencia EurekaBank Valle', 'Sector del Valle de Los Chillos', 'Quito', 'Pichincha',
     '022345680', 'valle@eurekabank.com', -0.292000, -78.459000,
     'Lunes a viernes 09:00-17:00', 'Cajeros, depósitos, retiros, créditos', 'ACTIVA'),
    ('AGE004', 'Agencia EurekaBank Sangolquí', 'Av. General Rumiñahui, junto a la ESPE', 'Sangolquí', 'Pichincha',
     '022345681', 'sangolqui@eurekabank.com', -0.312500, -78.445300,
     'Lunes a sábado 09:00-14:00', 'Cajeros, depósitos, retiros', 'ACTIVA'),
    ('AGE005', 'Agencia EurekaBank Sur', 'Sector Quitumbe, sur de Quito', 'Quito', 'Pichincha',
     '022345682', 'sur@eurekabank.com', -0.296300, -78.556000,
     'Lunes a viernes 09:00-17:00', 'Cajeros, depósitos, retiros, atención al cliente', 'ACTIVA'),
    ('AGE006', 'Agencia EurekaBank Cumbayá', 'Parroquia Cumbayá', 'Quito', 'Pichincha',
     '022345683', 'cumbaya@eurekabank.com', -0.201000, -78.430500,
     'Temporalmente cerrada', 'Cajeros', 'INACTIVA');

-- Verificación
SELECT id_establecimiento, nombre, ruc, id_cuenta_receptora, estado FROM establecimientos;
SELECT id_qr, id_establecimiento, token, estado FROM codigos_qr;
SELECT id_agencia, codigo, nombre, latitud, longitud, estado FROM agencias;
