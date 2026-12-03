# TG.2.2 - EurekaBank SOAP .NET con Base de Datos en la Nube (AWS RDS MySQL)

- **Universidad:** Universidad de las Fuerzas Armadas ESPE
- **Asignatura:** Arquitectura de Software — NRC 36883 (PAO 202651)
- **Grupo:** GR08 (Gustavo Molina, Daniela Tituaña)
- **Arquitectura:** Servidor WCF SOAP (.NET Framework 4.7.2, puerto local `62278`) + Base de Datos **MySQL 8.0 en Amazon RDS** + 4 Clientes (Consola, Escritorio WinForms, Web ASP.NET Core MVC, Móvil .NET MAUI).

## Estructura del Proyecto

- `01. UML/` — ERS, ECUD y diagramas UML
- `02. MER/` — Modelos conceptual, lógico y físico (PowerDesigner)
- `03. BDD/` — `Crea_BD.sql` (adaptado para AWS RDS MySQL 8.0) y `Carga_Datos.sql`
- `04. Servidor/` — Servicio WCF SOAP (`WS_EuBank_SOAPDOTNET_GR08`)
- `04. CLIECONSO/` — Cliente Consola .NET
- `04. CLIESC/` — Cliente Escritorio Windows Forms
- `04. CLIWEB/` — Cliente Web ASP.NET Core MVC
- `04. CLIEMOV/` — Cliente Móvil .NET MAUI (Android)
- `05. Documentacion/` — Diccionario de datos, manual técnico y presentación

## Configuración rápida de AWS RDS

1. En **MySQL Workbench**, conéctate al endpoint de tu instancia **AWS RDS for MySQL 8.0** y ejecuta:
   - `03. BDD/Crea_BD.sql`
   - `03. BDD/Carga_Datos.sql`
2. Ejecuta `CONFIGURAR_AWS_RDS.bat` (o la opción `[A]` en `MENU_PRINCIPAL.bat`) e ingresa tu endpoint, usuario y contraseña de AWS RDS.
3. Compila/inicia el servidor con `04. Servidor/INICIAR_SERVIDOR_SOAP.bat` y prueba los 4 clientes desde `MENU_PRINCIPAL.bat`.
