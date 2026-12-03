package ec.edu.monster.mashup.dto;

/** Perfil del usuario autenticado: rol en el MASHUP y cliente asociado. */
public class PerfilDTO {

    private String usuario;
    private boolean administrador;
    private String idCliente;
    private String nombreCliente;

    public PerfilDTO() {
    }

    public String getUsuario() {
        return usuario;
    }

    public void setUsuario(String usuario) {
        this.usuario = usuario;
    }

    public boolean isAdministrador() {
        return administrador;
    }

    public void setAdministrador(boolean administrador) {
        this.administrador = administrador;
    }

    public String getIdCliente() {
        return idCliente;
    }

    public void setIdCliente(String idCliente) {
        this.idCliente = idCliente;
    }

    public String getNombreCliente() {
        return nombreCliente;
    }

    public void setNombreCliente(String nombreCliente) {
        this.nombreCliente = nombreCliente;
    }
}
