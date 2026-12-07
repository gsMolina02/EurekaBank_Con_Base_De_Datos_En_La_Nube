-- =============================================================================
-- Universidad de las Fuerzas Armadas ESPE - Arquitectura de Software
-- NRC 36883 - Grupo 08 (Gustavo Molina, Daniela Tituaña)
-- Archivo: MASHUP_DOTNET_Tablas.sql
-- Taller "MASHUP EUREKABANK DOTNET_SQL": pagos con QR dinámico y agencias.
-- Motor: Microsoft SQL Server 2019 Express (AWS RDS) - T-SQL.
-- Ejecutar DESPUÉS de Crea_BD.sql y Carga_Datos.sql.
--
-- Script ADITIVO e IDEMPOTENTE: no borra ni modifica las tablas existentes de
-- `eurekabank`; se puede ejecutar varias veces sin duplicar nada.
--   * establecimientos, solicitudes_pago_qr, pagos_qr y agencias se crean solo
--     si no existen (IF OBJECT_ID ... IS NULL).
--   * Los datos de prueba se insertan solo si no existen (IF NOT EXISTS).
--
-- Adaptación al esquema eurekabank: las cuentas se identifican con
-- Cuenta.chr_cuencodigo CHAR(8) y los clientes con Cliente.chr_cliecodigo CHAR(5)
-- (en el taller son INT). El esquema se crea con este script, sin migraciones
-- automáticas de Entity Framework.
-- =============================================================================

USE eurekabank;
GO

SET NOCOUNT ON;
GO

-- -----------------------------------------------------------------------------
-- Establecimientos comerciales
-- NombreComercial -> nombre, IdentificacionTributaria -> ruc (13 dígitos),
-- Activo -> estado = 'ACTIVO', IdCuentaReceptora -> id_cuenta_receptora.
-- -----------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.establecimientos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.establecimientos (
        id_establecimiento   BIGINT IDENTITY(1,1) NOT NULL,
        nombre               VARCHAR(120) NOT NULL,
        ruc                  VARCHAR(20) NOT NULL,
        direccion            VARCHAR(200) NULL,
        telefono             VARCHAR(20) NULL,
        correo               VARCHAR(120) NULL,
        id_cuenta_receptora  CHAR(8) NOT NULL,
        estado               VARCHAR(20) NOT NULL CONSTRAINT DF_establecimientos_estado DEFAULT ('ACTIVO'),
        fecha_registro       DATETIME2 NULL CONSTRAINT DF_establecimientos_fecha_registro DEFAULT (SYSDATETIME()),
        CONSTRAINT PK_establecimientos PRIMARY KEY (id_establecimiento),
        CONSTRAINT uq_establecimiento_ruc UNIQUE (ruc),
        CONSTRAINT uq_cuenta_comercio UNIQUE (id_cuenta_receptora),
        CONSTRAINT fk_establecimiento_cuenta FOREIGN KEY (id_cuenta_receptora)
            REFERENCES dbo.Cuenta (chr_cuencodigo) ON DELETE NO ACTION
    );
END;
GO

-- -----------------------------------------------------------------------------
-- SolicitudPagoQR: QR dinámico generado por el establecimiento.
-- El QR contiene la URL /PagosQR/Resolver/{token}; el token (64 caracteres
-- hexadecimales, aleatorio) identifica la solicitud, pero no autoriza el pago.
-- -----------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.solicitudes_pago_qr', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.solicitudes_pago_qr (
        id_solicitud          BIGINT IDENTITY(1,1) NOT NULL,
        token                 CHAR(64) NOT NULL,
        id_establecimiento    BIGINT NOT NULL,
        importe               DECIMAL(15,2) NOT NULL,
        moneda                CHAR(3) NOT NULL CONSTRAINT DF_solicitudes_pago_qr_moneda DEFAULT ('USD'),
        descripcion           VARCHAR(100) NULL,
        fecha_creacion_utc    DATETIME2 NOT NULL,
        fecha_expiracion_utc  DATETIME2 NOT NULL,
        pagada                BIT NOT NULL CONSTRAINT DF_solicitudes_pago_qr_pagada DEFAULT (0),
        id_pago               BIGINT NULL,
        estado                VARCHAR(20) NOT NULL CONSTRAINT DF_solicitudes_pago_qr_estado DEFAULT ('PENDIENTE'),
        usuario_creacion      VARCHAR(20) NULL,
        CONSTRAINT PK_solicitudes_pago_qr PRIMARY KEY (id_solicitud),
        CONSTRAINT uq_solicitud_token UNIQUE (token),
        CONSTRAINT fk_solicitud_establecimiento FOREIGN KEY (id_establecimiento)
            REFERENCES dbo.establecimientos (id_establecimiento) ON DELETE NO ACTION,
        CONSTRAINT chk_solicitud_importe CHECK (importe > 0),
        CONSTRAINT chk_solicitud_estado
            CHECK (estado IN ('PENDIENTE', 'CONFIRMADO', 'RECHAZADO', 'EXPIRADO', 'CANCELADO'))
    );
    CREATE INDEX idx_solicitud_establecimiento ON dbo.solicitudes_pago_qr (id_establecimiento);
END;
GO

-- -----------------------------------------------------------------------------
-- PagoQR: un único pago por solicitud (id_solicitud UNIQUE) e identificador
-- único por pago (referencia UNIQUEIDENTIFIER). idempotency_key UNIQUE evita el
-- doble cobro cuando el navegador reenvía la confirmación. Los pagos no se
-- eliminan: no existe ninguna operación de borrado y las FK usan NO ACTION.
-- -----------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.pagos_qr', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.pagos_qr (
        id_pago               BIGINT IDENTITY(1,1) NOT NULL,
        referencia            UNIQUEIDENTIFIER NOT NULL,
        id_solicitud          BIGINT NOT NULL,
        id_cliente            CHAR(5) NOT NULL,
        id_cuenta_origen      CHAR(8) NOT NULL,
        id_cuenta_destino     CHAR(8) NOT NULL,
        importe               DECIMAL(15,2) NOT NULL,
        moneda                CHAR(3) NOT NULL CONSTRAINT DF_pagos_qr_moneda DEFAULT ('USD'),
        fecha_pago_utc        DATETIME2 NOT NULL,
        estado                VARCHAR(20) NOT NULL CONSTRAINT DF_pagos_qr_estado DEFAULT ('CONFIRMADO'),
        idempotency_key       VARCHAR(100) NOT NULL,
        CONSTRAINT PK_pagos_qr PRIMARY KEY (id_pago),
        CONSTRAINT uq_pagoqr_referencia UNIQUE (referencia),
        CONSTRAINT uq_pagoqr_solicitud UNIQUE (id_solicitud),
        CONSTRAINT uq_pagoqr_idempotency UNIQUE (idempotency_key),
        CONSTRAINT fk_pagoqr_solicitud FOREIGN KEY (id_solicitud)
            REFERENCES dbo.solicitudes_pago_qr (id_solicitud) ON DELETE NO ACTION,
        CONSTRAINT fk_pagoqr_cliente FOREIGN KEY (id_cliente)
            REFERENCES dbo.Cliente (chr_cliecodigo) ON DELETE NO ACTION,
        CONSTRAINT fk_pagoqr_origen FOREIGN KEY (id_cuenta_origen)
            REFERENCES dbo.Cuenta (chr_cuencodigo) ON DELETE NO ACTION,
        CONSTRAINT fk_pagoqr_destino FOREIGN KEY (id_cuenta_destino)
            REFERENCES dbo.Cuenta (chr_cuencodigo) ON DELETE NO ACTION,
        CONSTRAINT chk_pagoqr_importe CHECK (importe > 0),
        CONSTRAINT chk_pagoqr_estado
            CHECK (estado IN ('PENDIENTE', 'CONFIRMADO', 'RECHAZADO', 'EXPIRADO', 'CANCELADO'))
    );
    CREATE INDEX idx_pagoqr_cliente ON dbo.pagos_qr (id_cliente);
END;
GO

-- -----------------------------------------------------------------------------
-- Agencias: Leaflet + OpenStreetMap + OSRM
-- -----------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.agencias', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.agencias (
        id_agencia       BIGINT IDENTITY(1,1) NOT NULL,
        codigo           VARCHAR(15) NOT NULL,
        nombre           VARCHAR(100) NOT NULL,
        direccion        VARCHAR(200) NOT NULL,
        ciudad           VARCHAR(80) NOT NULL,
        provincia        VARCHAR(80) NOT NULL,
        telefono         VARCHAR(20) NULL,
        correo           VARCHAR(120) NULL,
        latitud          DECIMAL(10,7) NOT NULL,
        longitud         DECIMAL(10,7) NOT NULL,
        horario          VARCHAR(150) NULL,
        servicios        VARCHAR(500) NULL,
        estado           VARCHAR(10) NOT NULL CONSTRAINT DF_agencias_estado DEFAULT ('ACTIVA'),
        fecha_registro   DATETIME2 NULL CONSTRAINT DF_agencias_fecha_registro DEFAULT (SYSDATETIME()),
        CONSTRAINT PK_agencias PRIMARY KEY (id_agencia),
        CONSTRAINT uq_agencia_codigo UNIQUE (codigo),
        CONSTRAINT chk_agencia_estado CHECK (estado IN ('ACTIVA', 'INACTIVA'))
    );
    CREATE INDEX idx_agencia_estado ON dbo.agencias (estado);
END;
GO

-- -----------------------------------------------------------------------------
-- Datos de prueba (IF NOT EXISTS: no duplica lo que ya existe)
-- -----------------------------------------------------------------------------

-- Tipos de movimiento del pago QR (débito al cliente / crédito al comercio)
IF NOT EXISTS (SELECT 1 FROM dbo.TipoMovimiento WHERE chr_tipocodigo = '011')
    INSERT INTO dbo.TipoMovimiento VALUES ('011', 'Pago QR - Salida', 'SALIDA', 'ACTIVO');
IF NOT EXISTS (SELECT 1 FROM dbo.TipoMovimiento WHERE chr_tipocodigo = '012')
    INSERT INTO dbo.TipoMovimiento VALUES ('012', 'Pago QR - Ingreso', 'INGRESO', 'ACTIVO');
GO

-- Comercio de prueba: titular en Cliente y cuenta receptora con USD 1.000,00
IF NOT EXISTS (SELECT 1 FROM dbo.Cliente WHERE chr_cliecodigo = '00009')
    INSERT INTO dbo.Cliente VALUES ('00009', 'LOS ANDES', 'S.A.', 'SUPERMERCADO', '17999999', 'QUITO',
        'AV. PRINCIPAL Y CALLE CENTRAL', '022345678', 'pagos@losandes.example');
IF NOT EXISTS (SELECT 1 FROM dbo.Cuenta WHERE chr_cuencodigo = '00300001')
    INSERT INTO dbo.Cuenta VALUES ('00300001', '02', '001', '0001', '00009', 1000.00,
        CAST(GETDATE() AS DATE), 'ACTIVO', 1, '123456');
IF NOT EXISTS (SELECT 1 FROM dbo.Movimiento WHERE chr_cuencodigo = '00300001' AND int_movinumero = 1)
    INSERT INTO dbo.Movimiento VALUES ('00300001', 1, CAST(GETDATE() AS DATE), '0001', '001', 1000.00, NULL);
GO

-- Establecimiento id 1 (Supermercado Los Andes, cuenta receptora 00300001)
IF NOT EXISTS (SELECT 1 FROM dbo.establecimientos WHERE ruc = '1799999999001')
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.establecimientos WHERE id_establecimiento = 1)
    BEGIN
        SET IDENTITY_INSERT dbo.establecimientos ON;
        INSERT INTO dbo.establecimientos
            (id_establecimiento, nombre, ruc, direccion, telefono, correo, id_cuenta_receptora)
        VALUES (1, 'Supermercado Los Andes', '1799999999001', 'Av. Principal y Calle Central',
                '022345678', 'pagos@losandes.example', '00300001');
        SET IDENTITY_INSERT dbo.establecimientos OFF;
    END
    ELSE
        INSERT INTO dbo.establecimientos (nombre, ruc, direccion, telefono, correo, id_cuenta_receptora)
        VALUES ('Supermercado Los Andes', '1799999999001', 'Av. Principal y Calle Central',
                '022345678', 'pagos@losandes.example', '00300001');
END;
GO

-- Agencias de Quito (AGE006 inactiva: no debe aparecer en el mapa)
INSERT INTO dbo.agencias
    (codigo, nombre, direccion, ciudad, provincia, telefono, correo, latitud, longitud, horario, servicios, estado)
SELECT v.codigo, v.nombre, v.direccion, v.ciudad, v.provincia, v.telefono, v.correo,
       v.latitud, v.longitud, v.horario, v.servicios, v.estado
FROM (VALUES
    ('AGE001', N'Agencia EurekaBank Centro', N'Centro de Quito', N'Quito', N'Pichincha',
     '022345678', 'centro@eurekabank.com', -0.220164, -78.512327,
     N'Lunes a viernes 09:00-17:00', N'Cajeros, depósitos, retiros, créditos', 'ACTIVA'),
    ('AGE002', N'Agencia EurekaBank Norte', N'Sector norte de Quito', N'Quito', N'Pichincha',
     '022345679', 'norte@eurekabank.com', -0.151820, -78.484120,
     N'Lunes a viernes 09:00-17:00', N'Cajeros, depósitos, retiros, atención al cliente', 'ACTIVA'),
    ('AGE003', N'Agencia EurekaBank Valle', N'Sector del Valle de Los Chillos', N'Quito', N'Pichincha',
     '022345680', 'valle@eurekabank.com', -0.292000, -78.459000,
     N'Lunes a viernes 09:00-17:00', N'Cajeros, depósitos, retiros, créditos', 'ACTIVA'),
    ('AGE004', N'Agencia EurekaBank Sangolquí', N'Av. General Rumiñahui, junto a la ESPE', N'Sangolquí', N'Pichincha',
     '022345681', 'sangolqui@eurekabank.com', -0.312500, -78.445300,
     N'Lunes a sábado 09:00-14:00', N'Cajeros, depósitos, retiros', 'ACTIVA'),
    ('AGE005', N'Agencia EurekaBank Sur', N'Sector Quitumbe, sur de Quito', N'Quito', N'Pichincha',
     '022345682', 'sur@eurekabank.com', -0.296300, -78.556000,
     N'Lunes a viernes 09:00-17:00', N'Cajeros, depósitos, retiros, atención al cliente', 'ACTIVA'),
    ('AGE006', N'Agencia EurekaBank Cumbayá', N'Parroquia Cumbayá', N'Quito', N'Pichincha',
     '022345683', 'cumbaya@eurekabank.com', -0.201000, -78.430500,
     N'Temporalmente cerrada', N'Cajeros', 'INACTIVA')
) AS v (codigo, nombre, direccion, ciudad, provincia, telefono, correo, latitud, longitud, horario, servicios, estado)
WHERE NOT EXISTS (SELECT 1 FROM dbo.agencias a WHERE a.codigo = v.codigo);
GO

-- Verificación
SELECT id_establecimiento, nombre, ruc, id_cuenta_receptora, estado FROM dbo.establecimientos;
SELECT COUNT(*) AS solicitudes_pago_qr FROM dbo.solicitudes_pago_qr;
SELECT COUNT(*) AS pagos_qr FROM dbo.pagos_qr;
SELECT codigo, nombre, latitud, longitud, estado FROM dbo.agencias;
GO
