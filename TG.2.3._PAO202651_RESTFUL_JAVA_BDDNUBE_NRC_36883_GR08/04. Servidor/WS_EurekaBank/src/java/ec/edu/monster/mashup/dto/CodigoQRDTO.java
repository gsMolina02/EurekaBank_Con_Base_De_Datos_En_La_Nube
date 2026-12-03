package ec.edu.monster.mashup.dto;

/** Código QR de un establecimiento. */
public class CodigoQRDTO {

    private Long idQR;
    private Long idEstablecimiento;
    private String establecimiento;
    private String token;
    private String contenido;
    private String estado;
    private String fechaCreacion;
    private String fechaExpiracion;

    public CodigoQRDTO() {
    }

    public Long getIdQR() {
        return idQR;
    }

    public void setIdQR(Long idQR) {
        this.idQR = idQR;
    }

    public Long getIdEstablecimiento() {
        return idEstablecimiento;
    }

    public void setIdEstablecimiento(Long idEstablecimiento) {
        this.idEstablecimiento = idEstablecimiento;
    }

    public String getEstablecimiento() {
        return establecimiento;
    }

    public void setEstablecimiento(String establecimiento) {
        this.establecimiento = establecimiento;
    }

    public String getToken() {
        return token;
    }

    public void setToken(String token) {
        this.token = token;
    }

    public String getContenido() {
        return contenido;
    }

    public void setContenido(String contenido) {
        this.contenido = contenido;
    }

    public String getEstado() {
        return estado;
    }

    public void setEstado(String estado) {
        this.estado = estado;
    }

    public String getFechaCreacion() {
        return fechaCreacion;
    }

    public void setFechaCreacion(String fechaCreacion) {
        this.fechaCreacion = fechaCreacion;
    }

    public String getFechaExpiracion() {
        return fechaExpiracion;
    }

    public void setFechaExpiracion(String fechaExpiracion) {
        this.fechaExpiracion = fechaExpiracion;
    }
}
