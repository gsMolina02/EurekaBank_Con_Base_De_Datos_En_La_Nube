package ec.edu.monster.mashup.model;

import jakarta.persistence.*;

/** Entidad JPA de la tabla Cliente (titular de las cuentas). */
@Entity
@Table(name = "Cliente")
public class Cliente {

    @Id
    @Column(name = "chr_cliecodigo", length = 5)
    private String idCliente;

    @Column(name = "vch_cliepaterno")
    private String paterno;

    @Column(name = "vch_cliematerno")
    private String materno;

    @Column(name = "vch_clienombre")
    private String nombre;

    public Cliente() {
    }

    public String getIdCliente() {
        return idCliente;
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

    /** Nombre completo: nombres, apellido paterno y materno. */
    public String getNombreCompleto() {
        return (nombre + " " + paterno + " " + materno).trim();
    }
}
