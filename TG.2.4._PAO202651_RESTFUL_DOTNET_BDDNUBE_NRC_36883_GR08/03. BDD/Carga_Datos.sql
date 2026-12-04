-- =============================================================================
-- Universidad de las Fuerzas Armadas ESPE - Arquitectura de Software
-- NRC 36883 - Grupo 08 (Gustavo Molina, Daniela Tituaña)
-- Esquema: eurekabank (Core Bancario EurekaBank - AWS RDS for SQL Server)
-- Archivo: Carga_Datos.sql (Insercion de Datos Iniciales de Prueba en T-SQL)
-- =============================================================================

USE eurekabank;
GO

SET DATEFORMAT ymd;
GO

-- Tabla: Moneda (Todas las cuentas operan en Dolares USD)
INSERT INTO Moneda VALUES ('01', 'Dolares');
INSERT INTO Moneda VALUES ('02', 'Dolares');

-- Tabla: CargoMantenimiento
INSERT INTO CargoMantenimiento VALUES ('01', 3500.00, 7.00);
INSERT INTO CargoMantenimiento VALUES ('02', 1200.00, 2.50);

-- Tabla: CostoMovimiento
INSERT INTO CostoMovimiento VALUES ('01', 2.00);
INSERT INTO CostoMovimiento VALUES ('02', 0.60);

-- Tabla: InteresMensual
INSERT INTO InteresMensual VALUES ('01', 0.70);
INSERT INTO InteresMensual VALUES ('02', 0.60);

-- Tabla: TipoMovimiento
INSERT INTO TipoMovimiento VALUES ('001', 'Apertura de Cuenta', 'INGRESO', 'ACTIVO');
INSERT INTO TipoMovimiento VALUES ('002', 'Cancelar Cuenta', 'SALIDA', 'ACTIVO');
INSERT INTO TipoMovimiento VALUES ('003', 'Deposito', 'INGRESO', 'ACTIVO');
INSERT INTO TipoMovimiento VALUES ('004', 'Retiro', 'SALIDA', 'ACTIVO');
INSERT INTO TipoMovimiento VALUES ('005', 'Interes', 'INGRESO', 'ACTIVO');
INSERT INTO TipoMovimiento VALUES ('006', 'Mantenimiento', 'SALIDA', 'ACTIVO');
INSERT INTO TipoMovimiento VALUES ('007', 'ITF', 'SALIDA', 'ACTIVO');
INSERT INTO TipoMovimiento VALUES ('008', 'Transferencia - Ingreso', 'INGRESO', 'ACTIVO');
INSERT INTO TipoMovimiento VALUES ('009', 'Transferencia - Salida', 'SALIDA', 'ACTIVO');
INSERT INTO TipoMovimiento VALUES ('010', 'Cargo por Movimiento', 'SALIDA', 'ACTIVO');

-- Tabla: Sucursal
INSERT INTO Sucursal VALUES ('001', 'Sipan', 'Chiclayo', 'Av. Balta 1456', 2);
INSERT INTO Sucursal VALUES ('002', 'Chan Chan', 'Trujillo', 'Jr. Independencia 456', 3);
INSERT INTO Sucursal VALUES ('003', 'Los Olivos', 'Lima', 'Av. Central 1234', 1);
INSERT INTO Sucursal VALUES ('004', 'Pardo', 'Lima', 'Av. Pardo 345 - Miraflores', 0);
INSERT INTO Sucursal VALUES ('005', 'Misti', 'Arequipa', 'Bolivar 546', 0);
INSERT INTO Sucursal VALUES ('006', 'Machupicchu', 'Cusco', 'Calle El Sol 534', 0);
INSERT INTO Sucursal VALUES ('007', 'Grau', 'Piura', 'Av. Grau 1528', 0);

-- Tabla: Empleado
INSERT INTO Empleado VALUES ('9999', 'Internet', 'Internet', 'internet', 'Internet', 'internet');
INSERT INTO Empleado VALUES ('0000', 'Molina', 'Tituaña', 'Monster GR08', 'Quito', 'Av. Gral. Rumiñahui ESPE');
INSERT INTO Empleado VALUES ('0001', 'Romero', 'Castillo', 'Carlos Alberto', 'Trujillo', 'Calle 1 Nro. 456');
INSERT INTO Empleado VALUES ('0002', 'Castro', 'Vargas', 'Lidia', 'Lima', 'Federico Villarreal 456 - SMP');
INSERT INTO Empleado VALUES ('0003', 'Reyes', 'Ortiz', 'Claudia', 'Lima', 'Av. Aviación 3456 - San Borja');
INSERT INTO Empleado VALUES ('0004', 'Ramos', 'Garibay', 'Angelica', 'Chiclayo', 'Calle Barcelona 345');
INSERT INTO Empleado VALUES ('0005', 'Ruiz', 'Zabaleta', 'Claudia', 'Cusco', 'Calle Cruz Verde 364');
INSERT INTO Empleado VALUES ('0006', 'Cruz', 'Tarazona', 'Ricardo', 'Arequipa', 'Calle La Gruta 304');
INSERT INTO Empleado VALUES ('0007', 'Molina', 'Guaico', 'Gustavo Stiven', 'Quito', 'Av. Ruminahui ESPE');
INSERT INTO Empleado VALUES ('0008', 'Tituana', 'Moreno', 'Daniela Lissette', 'Quito', 'Av. Simon Bolivar');

-- Tabla: Usuario (Credenciales activas en AWS RDS for SQL Server)
INSERT INTO Usuario VALUES ('9999', 'internet', 'internet', 'ACTIVO');
INSERT INTO Usuario VALUES ('0001', 'MONSTER', 'MONSTER9', 'ACTIVO');
INSERT INTO Usuario VALUES ('0002', 'cromero', 'chicho', 'ACTIVO');
INSERT INTO Usuario VALUES ('0003', 'lcastillo', 'cajero123', 'ACTIVO');
INSERT INTO Usuario VALUES ('0004', 'aramos', 'china', 'ACTIVO');
INSERT INTO Usuario VALUES ('0007', 'stiven', 'stiven123', 'ACTIVO');
INSERT INTO Usuario VALUES ('0008', 'daniela', 'daniela123', 'ACTIVO');

-- Tabla: Modulo
INSERT INTO Modulo VALUES (1, 'Procesos', 'ACTIVO');
INSERT INTO Modulo VALUES (2, 'Tablas', 'ACTIVO');
INSERT INTO Modulo VALUES (3, 'Consultas', 'ACTIVO');
INSERT INTO Modulo VALUES (4, 'Reportes', 'ACTIVO');
INSERT INTO Modulo VALUES (5, 'Util', 'ACTIVO');
INSERT INTO Modulo VALUES (6, 'Seguridad', 'ACTIVO');

-- Tabla: Permiso
INSERT INTO Permiso VALUES ('0001', 1, 'ACTIVO');
INSERT INTO Permiso VALUES ('0001', 2, 'ACTIVO');
INSERT INTO Permiso VALUES ('0001', 3, 'ACTIVO');
INSERT INTO Permiso VALUES ('0002', 1, 'ACTIVO');
INSERT INTO Permiso VALUES ('0002', 2, 'ACTIVO');
INSERT INTO Permiso VALUES ('0002', 3, 'ACTIVO');

-- Tabla: Asignado
INSERT INTO Asignado VALUES ('000001', '001', '0004', '2024-01-15', NULL);
INSERT INTO Asignado VALUES ('000002', '002', '0001', '2024-01-20', NULL);
INSERT INTO Asignado VALUES ('000003', '003', '0002', '2024-01-28', NULL);

-- Tabla: Parametro
INSERT INTO Parametro VALUES ('001', 'ITF - Impuesto a las Transacciones Financieras', '0.08', 'ACTIVO');
INSERT INTO Parametro VALUES ('002', 'Número de Operaciones Sin Costo', '15', 'ACTIVO');

-- Tabla: Cliente
INSERT INTO Cliente VALUES ('00001', 'CAMPAÑA', 'ORTEGA', 'EDUARDO MAURICIO', '45678912', 'QUITO', 'AV. BRASIL 123', '987654321', 'eduardo.campana@email.com');
INSERT INTO Cliente VALUES ('00002', 'RODRIGUEZ', 'TORRES', 'MARIA FERNANDA', '47891234', 'LIMA', 'AV. PARDO 456', '987654322', 'maria.rodriguez@email.com');
INSERT INTO Cliente VALUES ('00003', 'SOTO', 'VALDEZ', 'CARLOS ALBERTO', '48912345', 'LIMA', 'JR. HUANCAVELICA 789', '987654323', 'carlos.soto@email.com');
INSERT INTO Cliente VALUES ('00004', 'CHAVEZ', 'PEREZ', 'ANA GABRIELA', '49123456', 'LIMA', 'AV. ANGAMOS 321', '987654324', 'ana.chavez@email.com');
INSERT INTO Cliente VALUES ('00005', 'VARGAS', 'DIAZ', 'PEDRO JOSE', '51234567', 'LIMA', 'CALLE LAS FLORES 654', '987654325', 'pedro.vargas@email.com');
INSERT INTO Cliente VALUES ('00006', 'MOLINA', 'GUAICO', 'GUSTAVO STIVEN', '17234567', 'QUITO', 'AV. RUMINAHUI ESPE', '0991234567', 'gsmolina@espe.edu.ec');
INSERT INTO Cliente VALUES ('00007', 'TITUANA', 'MORENO', 'DANIELA LISSETTE', '17345678', 'QUITO', 'AV. SIMON BOLIVAR', '0987654321', 'dltituana@espe.edu.ec');
INSERT INTO Cliente VALUES ('00008', 'CORONEL', 'CASTILLO', 'ERIC GUSTAVO', '06914897', 'LIMA', 'LOS OLIVOS', '996664457', 'gcoronelc@gmail.com');

-- Tabla: Cuenta (Todas en Dolares USD - codigo '02')
INSERT INTO Cuenta VALUES ('00100001', '02', '001', '0001', '00001', 5000.00, '2024-01-15', 'ACTIVO', 4, '123456');
INSERT INTO Cuenta VALUES ('00100002', '02', '001', '0001', '00002', 3500.50, '2024-01-20', 'ACTIVO', 3, '123456');
INSERT INTO Cuenta VALUES ('00100003', '02', '002', '0002', '00003', 2500.00, '2024-02-01', 'ACTIVO', 2, '123456');
INSERT INTO Cuenta VALUES ('00100004', '02', '002', '0003', '00004', 10000.00, '2024-02-10', 'ACTIVO', 3, '123456');
INSERT INTO Cuenta VALUES ('00100005', '02', '003', '0002', '00005', 1500.75, '2024-02-15', 'ACTIVO', 2, '123456');
INSERT INTO Cuenta VALUES ('00200001', '02', '002', '0001', '00006', 7000.00, '2024-03-01', 'ACTIVO', 3, '123456');
INSERT INTO Cuenta VALUES ('00200002', '02', '002', '0001', '00007', 6800.00, '2024-03-05', 'ACTIVO', 2, '123456');

-- Tabla: Movimiento
INSERT INTO Movimiento VALUES ('00100001', 1, '2024-01-15', '0001', '001', 1000.00, NULL);
INSERT INTO Movimiento VALUES ('00100001', 2, '2024-01-16', '0002', '003', 2000.00, NULL);
INSERT INTO Movimiento VALUES ('00100001', 3, '2024-01-20', '0002', '004', 500.00, NULL);
INSERT INTO Movimiento VALUES ('00100001', 4, '2024-01-25', '0003', '003', 2500.00, NULL);

INSERT INTO Movimiento VALUES ('00100002', 1, '2024-01-20', '0001', '001', 500.00, NULL);
INSERT INTO Movimiento VALUES ('00100002', 2, '2024-01-22', '0002', '003', 1500.00, NULL);
INSERT INTO Movimiento VALUES ('00100002', 3, '2024-01-28', '0004', '003', 1500.50, NULL);

INSERT INTO Movimiento VALUES ('00100003', 1, '2024-02-01', '0001', '001', 1000.00, NULL);
INSERT INTO Movimiento VALUES ('00100003', 2, '2024-02-05', '0002', '003', 1500.00, NULL);

INSERT INTO Movimiento VALUES ('00100004', 1, '2024-02-10', '0001', '001', 5000.00, NULL);
INSERT INTO Movimiento VALUES ('00100004', 2, '2024-02-12', '0003', '003', 3000.00, NULL);
INSERT INTO Movimiento VALUES ('00100004', 3, '2024-02-15', '0004', '003', 2000.00, NULL);

INSERT INTO Movimiento VALUES ('00100005', 1, '2024-02-15', '0002', '001', 500.00, NULL);
INSERT INTO Movimiento VALUES ('00100005', 2, '2024-02-18', '0004', '003', 1000.75, NULL);

INSERT INTO Movimiento VALUES ('00200001', 1, '2024-03-01', '0001', '001', 5000.00, NULL);
INSERT INTO Movimiento VALUES ('00200001', 2, '2024-03-02', '0001', '003', 3000.00, NULL);
INSERT INTO Movimiento VALUES ('00200001', 3, '2024-03-04', '0001', '004', 1000.00, NULL);

INSERT INTO Movimiento VALUES ('00200002', 1, '2024-03-05', '0001', '001', 4800.00, NULL);
INSERT INTO Movimiento VALUES ('00200002', 2, '2024-03-06', '0001', '003', 2000.00, NULL);

-- Tabla: Contador
INSERT INTO Contador VALUES ('Moneda', 2, 2);
INSERT INTO Contador VALUES ('TipoMovimiento', 10, 3);
INSERT INTO Contador VALUES ('Sucursal', 7, 3);
INSERT INTO Contador VALUES ('Empleado', 10, 4);
INSERT INTO Contador VALUES ('Asignado', 3, 6);
INSERT INTO Contador VALUES ('Parametro', 2, 3);
INSERT INTO Contador VALUES ('Cliente', 8, 5);
GO
