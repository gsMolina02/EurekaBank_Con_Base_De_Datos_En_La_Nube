package ec.edu.monster.mashup.model;

import jakarta.persistence.*;

/** Entidad JPA de la tabla Usuario (credenciales de acceso). */
@Entity
@Table(name = "Usuario")
public class Usuario {

    @Id
    @Column(name = "chr_emplcodigo", length = 4)
    private String idEmpleado;

    @Column(name = "vch_emplusuario")
    private String usuario;

    @Column(name = "vch_emplestado")
    private String estado;

    @OneToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "chr_emplcodigo", insertable = false, updatable = false)
    private Empleado empleado;

    public Usuario() {
    }

    public String getIdEmpleado() {
        return idEmpleado;
    }

    public String getUsuario() {
        return usuario;
    }

    public String getEstado() {
        return estado;
    }

    public Empleado getEmpleado() {
        return empleado;
    }
}
