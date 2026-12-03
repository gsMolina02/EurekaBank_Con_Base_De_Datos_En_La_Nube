package ec.edu.monster.mashup.model;

import jakarta.persistence.*;

/**
 * Entidad JPA de la tabla Permiso. Un usuario con el módulo 2 (Tablas) activo
 * actúa como Administrador del MASHUP: registra comercios y habilita sus QR.
 */
@Entity
@Table(name = "Permiso")
@IdClass(PermisoId.class)
public class Permiso {

    public static final int MODULO_TABLAS = 2;

    @Id
    @Column(name = "chr_emplcodigo", length = 4)
    private String empleado;

    @Id
    @Column(name = "int_moducodigo")
    private int modulo;

    @Column(name = "vch_permestado")
    private String estado;

    public Permiso() {
    }

    public String getEmpleado() {
        return empleado;
    }

    public int getModulo() {
        return modulo;
    }

    public String getEstado() {
        return estado;
    }
}
