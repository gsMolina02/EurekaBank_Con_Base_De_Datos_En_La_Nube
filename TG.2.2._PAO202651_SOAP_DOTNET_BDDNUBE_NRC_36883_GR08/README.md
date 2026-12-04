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
