package ec.edu.monster.prueba;

import ec.edu.monster.db.AccesoDB;
import java.sql.Connection;
import java.sql.DatabaseMetaData;
import java.sql.SQLException;

/**
 * Prueba directa de conectividad JDBC contra Amazon RDS for MySQL.
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña)
 */
public class PruebaConexion {
    public static void main(String[] args) {
        System.out.println("Conectando a AWS RDS MySQL: " + AccesoDB.getHost());
        try (Connection cn = AccesoDB.getConnection()) {
            DatabaseMetaData meta = cn.getMetaData();
            System.out.println("[OK] Prueba de conexion exitosa a AWS RDS!");
            System.out.println("     Motor   : " + meta.getDatabaseProductName() + " " + meta.getDatabaseProductVersion());
            System.out.println("     URL     : " + meta.getURL());
            System.out.println("     Usuario : " + meta.getUserName());
        } catch (SQLException e) {
            System.err.println("[ERROR] No se pudo conectar a AWS RDS: " + e.getMessage());
            e.printStackTrace();
        }
    }
}
