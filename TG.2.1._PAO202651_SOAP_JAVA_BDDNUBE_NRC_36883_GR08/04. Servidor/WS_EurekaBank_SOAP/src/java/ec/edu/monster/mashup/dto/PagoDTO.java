package ec.edu.monster.mashup.dto;

/** Pago QR para el comprobante y el historial. */
public class PagoDTO {

    private String referencia;
    private String cliente;
    private String cuentaOrigen;
    private String establecimiento;
    private String rucEstablecimiento;
    private java.math.BigDecimal importe;
    private String moneda;
    private String estado;
    private String fechaPago;
    private String tipoOperacion;

    public PagoDTO() {
    }

    public String getReferencia() {
        return referencia;
    }

    public void setReferencia(String referencia) {
        this.referencia = referencia;
    }

    public String getCliente() {
        return cliente;
    }

    public void setCliente(String cliente) {
        this.cliente = cliente;
    }

    public String getCuentaOrigen() {
        return cuentaOrigen;
    }

    public void setCuentaOrigen(String cuentaOrigen) {
        this.cuentaOrigen = cuentaOrigen;
    }

    public String getEstablecimiento() {
        return establecimiento;
    }

    public void setEstablecimiento(String establecimiento) {
        this.establecimiento = establecimiento;
    }

    public String getRucEstablecimiento() {
        return rucEstablecimiento;
    }

    public void setRucEstablecimiento(String rucEstablecimiento) {
        this.rucEstablecimiento = rucEstablecimiento;
    }

    public java.math.BigDecimal getImporte() {
        return importe;
    }

    public void setImporte(java.math.BigDecimal importe) {
        this.importe = importe;
    }

    public String getMoneda() {
        return moneda;
    }

    public void setMoneda(String moneda) {
        this.moneda = moneda;
    }

    public String getEstado() {
        return estado;
    }

    public void setEstado(String estado) {
        this.estado = estado;
    }

    public String getFechaPago() {
        return fechaPago;
    }

    public void setFechaPago(String fechaPago) {
        this.fechaPago = fechaPago;
    }

    public String getTipoOperacion() {
        return tipoOperacion;
    }

    public void setTipoOperacion(String tipoOperacion) {
        this.tipoOperacion = tipoOperacion;
    }
}
