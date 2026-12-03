# TG.2.3 - EurekaBank RESTful Java con Base de Datos en la Nube (AWS RDS MySQL)

- **Universidad:** Universidad de las Fuerzas Armadas ESPE
- **Asignatura:** Arquitectura de Software — NRC 36883 (PAO 202651)
- **Grupo:** GR08 (Gustavo Molina, Daniela Tituaña)
- **Arquitectura:** Servidor JAX-RS RESTful Java (Payara Server 7, puerto local `8080`) + Base de Datos **MySQL 8.0 en Amazon RDS** + 4 Clientes (Consola Java, Escritorio Swing, Web JSP/Servlet, Móvil Android).

## Estructura del Proyecto

- `01. UML/` — ERS, ECUD y diagramas UML
- `02. MER/` — Modelos conceptual, lógico y físico (PowerDesigner)
- `03. BDD/` — `Crea_BD.sql` (adaptado para AWS RDS MySQL 8.0) y `Carga_Datos.sql`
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
