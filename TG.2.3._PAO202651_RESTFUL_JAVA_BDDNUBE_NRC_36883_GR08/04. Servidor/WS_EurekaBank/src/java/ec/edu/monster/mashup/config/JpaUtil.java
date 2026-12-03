package ec.edu.monster.mashup.config;

import ec.edu.monster.db.AccesoDB;
import jakarta.persistence.EntityManager;
import jakarta.persistence.EntityManagerFactory;
import jakarta.persistence.Persistence;
import java.util.HashMap;
import java.util.Map;

/**
 * Crea la EntityManagerFactory de Hibernate (unidad EurekaBankPU de persistence.xml).
 * La conexión usa los mismos datos que AccesoDB: variables de entorno EUREKABANK_RDS_*
 * o los valores configurados con CONFIGURAR_AWS_RDS.bat.
 */
public final class JpaUtil {

    private static EntityManagerFactory emf;

    private JpaUtil() {
    }

    private static synchronized EntityManagerFactory fabrica() {
        if (emf == null || !emf.isOpen()) {
            Map<String, Object> propiedades = new HashMap<>();
            propiedades.put("jakarta.persistence.jdbc.url", AccesoDB.getJdbcUrl());
            propiedades.put("jakarta.persistence.jdbc.user", AccesoDB.getUser());
            propiedades.put("jakarta.persistence.jdbc.password", AccesoDB.getPassword());
            emf = Persistence.createEntityManagerFactory("EurekaBankPU", propiedades);
        }
        return emf;
    }

    public static EntityManager getEntityManager() {
        return fabrica().createEntityManager();
    }

    public static synchronized void cerrar() {
        if (emf != null && emf.isOpen()) {
            emf.close();
        }
        emf = null;
    }
}
