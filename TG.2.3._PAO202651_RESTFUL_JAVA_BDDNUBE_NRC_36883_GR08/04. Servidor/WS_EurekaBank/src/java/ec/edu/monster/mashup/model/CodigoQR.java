package ec.edu.monster.mashup.model;

import jakarta.persistence.*;
import java.time.LocalDateTime;

/** Entidad JPA: identificador QR (token UUID) de un establecimiento. */
@Entity
@Table(name = "codigos_qr")
public class CodigoQR {

    /** Prefijo del contenido del QR: EUREKABANK|PAY|token */
    public static final String PREFIJO = "EUREKABANK|PAY|";

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    @Column(name = "id_qr")
    private Long idQR;

    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "id_establecimiento")
    private Establecimiento establecimiento;

    @Column(nullable = false, unique = true, length = 36)
    private String token;

    private String estado;

    @Column(name = "fecha_creacion")
    private LocalDateTime fechaCreacion;

    @Column(name = "fecha_expiracion")
    private LocalDateTime fechaExpiracion;

    public CodigoQR() {
    }

    @PrePersist
    public void inicializarFecha() {
        fechaCreacion = LocalDateTime.now();
    }

    /** Activo y no expirado (RN03 y RN04). */
    public boolean isVigente() {
        return "ACTIVO".equals(estado)
                && (fechaExpiracion == null || !fechaExpiracion.isBefore(LocalDateTime.now()));
    }

    public String getContenido() {
        return PREFIJO + token;
    }

    public Long getIdQR() {
        return idQR;
    }

    public Establecimiento getEstablecimiento() {
        return establecimiento;
    }

    public void setEstablecimiento(Establecimiento establecimiento) {
        this.establecimiento = establecimiento;
    }

    public String getToken() {
        return token;
    }

    public void setToken(String token) {
        this.token = token;
    }

    public String getEstado() {
        return estado;
    }

    public void setEstado(String estado) {
        this.estado = estado;
    }

    public LocalDateTime getFechaCreacion() {
        return fechaCreacion;
    }

    public LocalDateTime getFechaExpiracion() {
        return fechaExpiracion;
    }

    public void setFechaExpiracion(LocalDateTime fechaExpiracion) {
        this.fechaExpiracion = fechaExpiracion;
    }
}
