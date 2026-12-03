package ec.edu.monster.db;

import java.sql.Connection;
import java.sql.DriverManager;
import java.sql.SQLException;

/**
 * Clase de conexión JDBC hacia MySQL 8.0 en la nube (AWS RDS for MySQL).
 * Permite sobreescribir los parámetros vía variables de entorno
 * (EUREKABANK_RDS_HOST, EUREKABANK_RDS_PORT, EUREKABANK_RDS_DB,
 * EUREKABANK_RDS_USER, EUREKABANK_RDS_PASS) o configurarlos directamente
 * ejecutando CONFIGURAR_AWS_RDS.bat.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public class AccesoDB {
    private static final String DEFAULT_HOST = "eurekabank-db.cz8wc8myqc2l.us-east-2.rds.amazonaws.com";
    private static final String DEFAULT_PORT = "3306";
    private static final String DEFAULT_DB   = "eurekabank";
    private static final String DEFAULT_USER = "admin";
    private static final String DEFAULT_PASS = "TU_PASSWORD_AWS_RDS";

    public AccesoDB() {
    }

    private static String envOrDefault(String key, String fallback) {
        String value = System.getenv(key);
        return (value != null && !value.trim().isEmpty()) ? value.trim() : fallback;
    }

    public static String getHost() {
        return envOrDefault("EUREKABANK_RDS_HOST", DEFAULT_HOST);
    }

    public static String getJdbcUrl() {
        String host = getHost();
        String port = envOrDefault("EUREKABANK_RDS_PORT", DEFAULT_PORT);
        String db   = envOrDefault("EUREKABANK_RDS_DB", DEFAULT_DB);
        return "jdbc:mysql://" + host + ":" + port + "/" + db
                + "?sslMode=REQUIRED"
                + "&fallbackToSystemKeyStore=false&fallbackToSystemTrustStore=false"
                + "&allowPublicKeyRetrieval=true&serverTimezone=UTC"
                + "&connectTimeout=10000&socketTimeout=30000";
    }

    /** Usuario de MySQL (también lo usa Hibernate en el MASHUP). */
    public static String getUser() {
        return envOrDefault("EUREKABANK_RDS_USER", DEFAULT_USER);
    }

    /** Contraseña de MySQL (también la usa Hibernate en el MASHUP). */
    public static String getPassword() {
        return envOrDefault("EUREKABANK_RDS_PASS", DEFAULT_PASS);
    }

    public static Connection getConnection() throws SQLException {
        Connection cn = null;
        try {
            String driver = "com.mysql.cj.jdbc.Driver";
            Class.forName(driver).getDeclaredConstructor().newInstance();
            String url  = getJdbcUrl();
            String user = getUser();
            String pass = getPassword();
            cn = DriverManager.getConnection(url, user, pass);
        } catch (SQLException e) {
            throw e;
        } catch (ClassNotFoundException e) {
            throw new SQLException("ERROR, no se encuentra el driver MySQL Connector/J", e);
        } catch (Exception e) {
            throw new SQLException("ERROR, no se tiene acceso al servidor MySQL en AWS RDS (" + getHost() + ")", e);
        }
        return cn;
    }
}

