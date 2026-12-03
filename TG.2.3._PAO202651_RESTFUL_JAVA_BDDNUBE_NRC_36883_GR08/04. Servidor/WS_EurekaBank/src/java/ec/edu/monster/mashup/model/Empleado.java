package ec.edu.monster.mashup.model;

import jakarta.persistence.*;

/** Entidad JPA de la tabla Empleado (persona asociada a un usuario del sistema). */
@Entity
@Table(name = "Empleado")
public class Empleado {

    @Id
    @Column(name = "chr_emplcodigo", length = 4)
    private String idEmpleado;

    @Column(name = "vch_emplpaterno")
    private String paterno;

    @Column(name = "vch_emplmaterno")
    private String materno;

    @Column(name = "vch_emplnombre")
    private String nombre;

    public Empleado() {
    }

    public String getIdEmpleado() {
        return idEmpleado;
    }

    public String getPaterno() {
        return paterno;
    }

    public String getMaterno() {
        return materno;
    }

    public String getNombre() {
        return nombre;
    }
}
