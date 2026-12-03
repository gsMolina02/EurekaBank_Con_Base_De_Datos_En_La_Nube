package ec.edu.monster.mashup.dto;

/** Datos públicos de un establecimiento (sin exponer la entidad JPA). */
public class EstablecimientoDTO {

    private Long idEstablecimiento;
    private String nombre;
    private String ruc;
    private String direccion;
    private String telefono;
    private String correo;
    private String cuentaReceptora;
    private String estado;
    private Long idQR;
    private String estadoQR;

    public EstablecimientoDTO() {
    }

    public Long getIdEstablecimiento() {
        return idEstablecimiento;
    }

    public void setIdEstablecimiento(Long idEstablecimiento) {
        this.idEstablecimiento = idEstablecimiento;
    }

    public String getNombre() {
        return nombre;
    }

    public void setNombre(String nombre) {
        this.nombre = nombre;
    }

    public String getRuc() {
        return ruc;
    }

    public void setRuc(String ruc) {
        this.ruc = ruc;
    }

    public String getDireccion() {
        return direccion;
    }

    public void setDireccion(String direccion) {
        this.direccion = direccion;
    }

    public String getTelefono() {
        return telefono;
    }

    public void setTelefono(String telefono) {
        this.telefono = telefono;
    }

    public String getCorreo() {
        return correo;
    }

    public void setCorreo(String correo) {
        this.correo = correo;
    }

    public String getCuentaReceptora() {
        return cuentaReceptora;
    }

    public void setCuentaReceptora(String cuentaReceptora) {
        this.cuentaReceptora = cuentaReceptora;
    }

    public String getEstado() {
        return estado;
    }

    public void setEstado(String estado) {
        this.estado = estado;
    }

    public Long getIdQR() {
        return idQR;
    }

    public void setIdQR(Long idQR) {
        this.idQR = idQR;
    }

    public String getEstadoQR() {
        return estadoQR;
    }

    public void setEstadoQR(String estadoQR) {
        this.estadoQR = estadoQR;
    }
}
