package com.eurekabank.config;

import jakarta.persistence.EntityManager;
import jakarta.persistence.EntityManagerFactory;
import java.io.InputStream;
import java.util.HashMap;
import java.util.Map;
import java.util.Properties;
import org.hibernate.jpa.HibernatePersistenceProvider;

/**
 * Administra una única instancia de EntityManagerFactory para EurekaBankPU.
 * Permite sobrescribir los parámetros de conexión mediante variables de entorno
 * (EUREKA_DB_HOST, EUREKA_DB_PORT, EUREKA_DB_NAME, EUREKA_DB_USER, EUREKA_DB_PASSWORD, EUREKA_DB_SSL)
 * o mediante el archivo src/main/resources/db.properties para facilitar el cambio
 * entre MySQL local y Amazon RDS en AWS.
 */
public final class JpaUtil {

    private static volatile EntityManagerFactory factory;

    private JpaUtil() {
    }

    public static EntityManagerFactory getEntityManagerFactory() {
        if (factory == null) {
            synchronized (JpaUtil.class) {
                if (factory == null) {
                    factory = new HibernatePersistenceProvider().createEntityManagerFactory(
                        "EurekaBankPU",
                        cargarPropiedadesConexion()
                    );
                }
            }
        }
        return factory;
    }

    public static EntityManager getEntityManager() {
        return getEntityManagerFactory().createEntityManager();
    }

    public static void close() {
        synchronized (JpaUtil.class) {
            if (factory != null && factory.isOpen()) {
                factory.close();
                factory = null;
            }
        }
    }

    private static Map<String, Object> cargarPropiedadesConexion() {
        Properties props = new Properties();
        try (InputStream is = JpaUtil.class.getClassLoader().getResourceAsStream("db.properties")) {
            if (is != null) {
                props.load(is);
            }
        } catch (Exception ignored) {
            // Si no existe db.properties se utilizan los valores de persistence.xml
        }

        String host = obtenerValor("EUREKA_DB_HOST", props.getProperty("db.host"));
        String port = obtenerValor("EUREKA_DB_PORT", props.getProperty("db.port", "3306"));
        String name = obtenerValor("EUREKA_DB_NAME", props.getProperty("db.name", "eurekabank_db"));
        String user = obtenerValor("EUREKA_DB_USER", props.getProperty("db.user"));
        String password = obtenerValor("EUREKA_DB_PASSWORD", props.getProperty("db.password"));
        String ssl = obtenerValor("EUREKA_DB_SSL", props.getProperty("db.ssl", "false"));

        Map<String, Object> overrides = new HashMap<>();
        if (host != null && !host.isBlank()) {
            boolean useSsl = Boolean.parseBoolean(ssl);
            String sslParams = useSsl
                ? "useSSL=true&requireSSL=true&serverTimezone=UTC"
                : "useSSL=false&allowPublicKeyRetrieval=true&serverTimezone=UTC";
            String url = "jdbc:mysql://" + host.trim() + ":" + port.trim() + "/" + name.trim() + "?" + sslParams;
            overrides.put("jakarta.persistence.jdbc.url", url);
        }
        if (user != null && !user.isBlank()) {
            overrides.put("jakarta.persistence.jdbc.user", user.trim());
        }
        if (password != null) {
            overrides.put("jakarta.persistence.jdbc.password", password);
        }
        overrides.put("hibernate.hbm2ddl.auto", "validate");
        return overrides;
    }

    private static String obtenerValor(String envKey, String fallback) {
        String envVal = System.getenv(envKey);
        if (envVal != null && !envVal.isBlank()) {
            return envVal;
        }
        return fallback;
    }
}
