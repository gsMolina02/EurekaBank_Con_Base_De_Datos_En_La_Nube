package ec.edu.monster.mashup.dto;

/** Resultado de una operación del MASHUP: codigo OK, DATOS, PROHIBIDO, DUPLICADO o ERROR. */
public class ResultadoDTO {

    private boolean exito;
    private String codigo;
    private String mensaje;
    private String referencia;
    private Long id;

    public ResultadoDTO() {
    }

    public boolean isExito() {
        return exito;
    }

    public void setExito(boolean exito) {
        this.exito = exito;
    }

    public String getCodigo() {
        return codigo;
    }

    public void setCodigo(String codigo) {
        this.codigo = codigo;
    }

    public String getMensaje() {
        return mensaje;
    }

    public void setMensaje(String mensaje) {
        this.mensaje = mensaje;
    }

    public String getReferencia() {
        return referencia;
    }

    public void setReferencia(String referencia) {
        this.referencia = referencia;
    }

    public Long getId() {
        return id;
    }

    public void setId(Long id) {
        this.id = id;
    }
}
