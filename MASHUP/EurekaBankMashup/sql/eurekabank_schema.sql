-- =============================================================================
-- EUREKABANK MASHUP - Esquema completo MySQL (Partes 1, 2 y 3)
-- Compatible con MySQL 8.0 local (Docker / Workbench) y Amazon RDS for MySQL
-- =============================================================================

CREATE DATABASE IF NOT EXISTS eurekabank_db
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE eurekabank_db;

-- =============================================================================
-- PARTE 1: CORE BANCARIO (clientes, usuarios, cuentas, movimientos)
-- =============================================================================

CREATE TABLE IF NOT EXISTS clientes (
    id_cliente BIGINT AUTO_INCREMENT PRIMARY KEY,
    identificacion VARCHAR(20) NOT NULL UNIQUE,
    nombre VARCHAR(80) NOT NULL,
    apellido VARCHAR(80) NOT NULL,
    correo VARCHAR(120) NOT NULL UNIQUE,
    telefono VARCHAR(20),
    fecha_registro TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS usuarios (
    id_usuario BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_cliente BIGINT NOT NULL UNIQUE,
    username VARCHAR(50) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    rol VARCHAR(20) NOT NULL DEFAULT 'CLIENTE',
    activo BOOLEAN NOT NULL DEFAULT TRUE,
    CONSTRAINT fk_usuario_cliente
        FOREIGN KEY (id_cliente)
        REFERENCES clientes(id_cliente)
);

CREATE TABLE IF NOT EXISTS cuentas (
    id_cuenta BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_cliente BIGINT NOT NULL,
    numero_cuenta VARCHAR(30) NOT NULL UNIQUE,
    tipo VARCHAR(30) NOT NULL,
    saldo DECIMAL(15,2) NOT NULL DEFAULT 0.00,
    moneda CHAR(3) NOT NULL DEFAULT 'USD',
    estado VARCHAR(20) NOT NULL DEFAULT 'ACTIVA',
    CONSTRAINT fk_cuenta_cliente
        FOREIGN KEY (id_cliente)
        REFERENCES clientes(id_cliente)
);

CREATE TABLE IF NOT EXISTS movimientos (
    id_movimiento BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_cuenta BIGINT NOT NULL,
    tipo VARCHAR(20) NOT NULL,
    valor DECIMAL(15,2) NOT NULL,
    fecha TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    descripcion VARCHAR(255),
    saldo_resultante DECIMAL(15,2) NOT NULL,
    CONSTRAINT fk_movimiento_cuenta
        FOREIGN KEY (id_cuenta)
        REFERENCES cuentas(id_cuenta)
);

-- =============================================================================
-- PARTE 2: MÓDULO DE PAGOS QR (establecimientos, codigos_qr, pagos)
-- =============================================================================

CREATE TABLE IF NOT EXISTS establecimientos (
    id_establecimiento BIGINT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(120) NOT NULL,
    ruc VARCHAR(20) NOT NULL UNIQUE,
    direccion VARCHAR(200),
    telefono VARCHAR(20),
    correo VARCHAR(120),
    id_cuenta_receptora BIGINT NOT NULL,
    estado VARCHAR(20) NOT NULL DEFAULT 'ACTIVO',
    fecha_registro TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_establecimiento_cuenta
        FOREIGN KEY (id_cuenta_receptora)
        REFERENCES cuentas(id_cuenta),
    CONSTRAINT uq_cuenta_comercio
        UNIQUE (id_cuenta_receptora)
);

CREATE TABLE IF NOT EXISTS codigos_qr (
    id_qr BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_establecimiento BIGINT NOT NULL,
    token CHAR(36) NOT NULL UNIQUE,
    estado VARCHAR(20) NOT NULL DEFAULT 'ACTIVO',
    fecha_creacion TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    fecha_expiracion DATETIME NULL,
    CONSTRAINT fk_qr_establecimiento
        FOREIGN KEY (id_establecimiento)
        REFERENCES establecimientos(id_establecimiento)
);

CREATE TABLE IF NOT EXISTS pagos (
    id_pago BIGINT AUTO_INCREMENT PRIMARY KEY,
    referencia VARCHAR(50) NOT NULL UNIQUE,
    id_cliente BIGINT NOT NULL,
    id_cuenta_origen BIGINT NOT NULL,
    id_establecimiento BIGINT NOT NULL,
    id_qr BIGINT NOT NULL,
    importe DECIMAL(15,2) NOT NULL,
    moneda CHAR(3) NOT NULL DEFAULT 'USD',
    estado VARCHAR(20) NOT NULL DEFAULT 'PENDIENTE',
    clave_idempotencia VARCHAR(64) NOT NULL UNIQUE,
    fecha_pago TIMESTAMP NULL,
    fecha_creacion TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_pago_cliente
        FOREIGN KEY (id_cliente)
        REFERENCES clientes(id_cliente),
    CONSTRAINT fk_pago_cuenta
        FOREIGN KEY (id_cuenta_origen)
        REFERENCES cuentas(id_cuenta),
    CONSTRAINT fk_pago_establecimiento
        FOREIGN KEY (id_establecimiento)
        REFERENCES establecimientos(id_establecimiento),
    CONSTRAINT fk_pago_qr
        FOREIGN KEY (id_qr)
        REFERENCES codigos_qr(id_qr),
    CONSTRAINT chk_pago_importe
        CHECK (importe > 0)
);

-- =============================================================================
-- PARTE 3: LOCALIZADOR DE AGENCIAS Y MEJOR RUTA (agencias)
-- =============================================================================

CREATE TABLE IF NOT EXISTS agencias (
    id_agencia BIGINT AUTO_INCREMENT PRIMARY KEY,
    codigo VARCHAR(15) NOT NULL UNIQUE,
    nombre VARCHAR(100) NOT NULL,
    direccion VARCHAR(200) NOT NULL,
    ciudad VARCHAR(80) NOT NULL,
    provincia VARCHAR(80) NOT NULL,
    telefono VARCHAR(20),
    correo VARCHAR(120),
    latitud DECIMAL(10,7) NOT NULL,
    longitud DECIMAL(10,7) NOT NULL,
    horario VARCHAR(150),
    servicios VARCHAR(500),
    estado ENUM('ACTIVA','INACTIVA') NOT NULL DEFAULT 'ACTIVA',
    fecha_registro TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_agencia_estado (estado)
);

-- =============================================================================
-- DATOS DE PRUEBA INICIALES
-- Credenciales de acceso (BCrypt costo 12):
--   Cliente:       usuario = monster | contraseña = eureka123
--   Administrador: usuario = admin   | contraseña = admin123
-- =============================================================================

INSERT INTO clientes (id_cliente, identificacion, nombre, apellido, correo, telefono) VALUES
(1, '1712345678', 'Juan', 'Pérez', 'juan@gmail.com', '0991234567'),
(2, '1799999999001', 'Supermercado', 'Los Andes', 'pagos@losandes.example', '022345678'),
(3, '1799999999002', 'Cafetería', 'El Mirador', 'pagos@elmirador.example', '022456789'),
(4, '1700000001', 'Administrador', 'EurekaBank', 'admin@eurekabank.com', '022999000');

INSERT INTO usuarios (id_usuario, id_cliente, username, password_hash, rol, activo) VALUES
(1, 1, 'monster', '$2a$12$Bd2KC7c4FXB1ESK9YbfaVOyA36DVfoovZlgeM/FMZRAtTjBoRo076', 'CLIENTE', TRUE),
(2, 4, 'admin',  '$2a$12$FTJFoNO4wd4owN1Rmt4AneQrksOHuOrxTh/EDGfri4nHaoAzTZAe6', 'ADMIN',   TRUE);

INSERT INTO cuentas (id_cuenta, id_cliente, numero_cuenta, tipo, saldo, moneda, estado) VALUES
(1, 1, '22000012345', 'AHORROS',   2500.00, 'USD', 'ACTIVA'),
(2, 2, '99000012345', 'COMERCIAL', 1000.00, 'USD', 'ACTIVA'),
(3, 3, '99000054321', 'COMERCIAL',  500.00, 'USD', 'ACTIVA'),
(4, 1, '22000067890', 'CORRIENTE',  850.00, 'USD', 'ACTIVA'),
(5, 4, '11000000001', 'AHORROS',   5000.00, 'USD', 'ACTIVA');

INSERT INTO movimientos (id_cuenta, tipo, valor, descripcion, saldo_resultante) VALUES
(1, 'DEPOSITO', 2500.00, 'Depósito inicial de prueba', 2500.00),
(2, 'DEPOSITO', 1000.00, 'Saldo inicial cuenta comercial', 1000.00),
(3, 'DEPOSITO',  500.00, 'Saldo inicial cuenta comercial',  500.00),
(4, 'DEPOSITO',  850.00, 'Apertura cuenta corriente',       850.00),
(5, 'DEPOSITO', 5000.00, 'Saldo inicial cuenta administrador', 5000.00);

INSERT INTO establecimientos (id_establecimiento, nombre, ruc, direccion, telefono, correo, id_cuenta_receptora, estado) VALUES
(1, 'Supermercado Los Andes', '1799999999001', 'Av. Principal y Calle Central, Quito', '022345678', 'pagos@losandes.example', 2, 'ACTIVO'),
(2, 'Cafetería El Mirador',   '1799999999002', 'Av. Amazonas N34-120, Quito',          '022456789', 'pagos@elmirador.example', 3, 'ACTIVO');

INSERT INTO codigos_qr (id_qr, id_establecimiento, token, estado, fecha_expiracion) VALUES
(1, 1, 'a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0', 'ACTIVO', NULL),
(2, 2, 'b7c24e1f-5b32-4a89-9e62-4d8a7c3b02e1', 'ACTIVO', NULL);

INSERT INTO agencias (codigo, nombre, direccion, ciudad, provincia, telefono, correo, latitud, longitud, horario, servicios, estado) VALUES
('AGE001', 'Agencia EurekaBank Centro',      'Plaza Grande, Centro Histórico de Quito',     'Quito', 'Pichincha', '022345678', 'centro@eurekabank.com',      -0.2201640, -78.5123270, 'Lunes a viernes 09:00-17:00', 'Cajeros, depósitos, retiros, créditos', 'ACTIVA'),
('AGE002', 'Agencia EurekaBank Norte',       'Av. Amazonas y Naciones Unidas, Quito',       'Quito', 'Pichincha', '022345679', 'norte@eurekabank.com',       -0.1753400, -78.4856100, 'Lunes a viernes 09:00-17:00', 'Cajeros, depósitos, retiros, atención al cliente', 'ACTIVA'),
('AGE003', 'Agencia EurekaBank Valle',       'Av. General Rumiñahui, Valle de Los Chillos', 'Quito', 'Pichincha', '022345680', 'valle@eurekabank.com',       -0.2920000, -78.4590000, 'Lunes a viernes 09:00-17:00', 'Cajeros, depósitos, retiros, créditos', 'ACTIVA'),
('AGE004', 'Agencia EurekaBank Cumbayá',     'Parque Central de Cumbayá, Quito',            'Quito', 'Pichincha', '022345681', 'cumbaya@eurekabank.com',     -0.2041500, -78.4328900, 'Lunes a viernes 09:00-17:00, Sábados 09:00-13:00', 'Cajeros, depósitos, retiros, inversiones', 'ACTIVA'),
('AGE005', 'Agencia EurekaBank Sur',         'Av. Maldonado y Morán Valverde, Quito',       'Quito', 'Pichincha', '022345682', 'sur@eurekabank.com',         -0.2814500, -78.5457200, 'Lunes a viernes 08:30-16:30', 'Cajeros, depósitos, retiros, pagos de servicios', 'ACTIVA'),
('AGE006', 'Agencia EurekaBank Carcelén',    'Av. Diego de Vásquez (En mantenimiento)',     'Quito', 'Pichincha', '022345683', 'carcelen@eurekabank.com',    -0.0954200, -78.4741200, 'Cerrada temporalmente', 'Sin atención temporal', 'INACTIVA');
