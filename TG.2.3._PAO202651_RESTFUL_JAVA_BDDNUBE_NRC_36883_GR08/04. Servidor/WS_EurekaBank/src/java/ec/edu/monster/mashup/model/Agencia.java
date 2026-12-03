package ec.edu.monster.mashup.model;

import jakarta.persistence.*;
import java.io.Serializable;
import java.math.BigDecimal;

/** Entidad JPA: agencia de EurekaBank con sus coordenadas geográficas. */
@Entity
@Table(name = "agencias")
public class Agencia implements Serializable {

    private static final long serialVersionUID = 1L;

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    @Column(name = "id_agencia")
    private Long idAgencia;

    @Column(nullable = false, unique = true)
    private String codigo;

    @Column(nullable = false)
    private String nombre;

    @Column(nullable = false)
    private String direccion;

    private String ciudad;

    private String provincia;

    private String telefono;

    private String correo;

    @Column(nullable = false, precision = 10, scale = 7)
    private BigDecimal latitud;

    @Column(nullable = false, precision = 10, scale = 7)
    private BigDecimal longitud;

    private String horario;

    @Column(length = 500)
    private String servicios;

    @Column(nullable = false)
    private String estado;

    public Agencia() {
    }

    public Long getIdAgencia() {
        return idAgencia;
    }

    public String getCodigo() {
        return codigo;
    }

    public String getNombre() {
        return nombre;
    }

    public String getDireccion() {
        return direccion;
    }

    public String getCiudad() {
        return ciudad;
    }

    public String getProvincia() {
        return provincia;
    }

    public String getTelefono() {
        return telefono;
    }

    public String getCorreo() {
        return correo;
    }

    public BigDecimal getLatitud() {
        return latitud;
    }

    public BigDecimal getLongitud() {
        return longitud;
    }

    public String getHorario() {
        return horario;
    }

    public String getServicios() {
        return servicios;
    }

    public String getEstado() {
        return estado;
    }
}
