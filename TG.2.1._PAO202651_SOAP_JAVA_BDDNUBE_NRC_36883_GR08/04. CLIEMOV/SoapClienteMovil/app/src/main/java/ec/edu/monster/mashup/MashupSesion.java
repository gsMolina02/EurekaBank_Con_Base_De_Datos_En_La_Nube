package ec.edu.monster.mashup;

import java.util.Map;

/** Usuario autenticado y su perfil MASHUP (el rol lo decide el servidor: operacion perfil). */
public final class MashupSesion {

    public static volatile String usuario = "";
    public static volatile Map<String, String> perfil;

    private MashupSesion() {
    }

    public static boolean esAdministrador() {
        return perfil != null && "true".equalsIgnoreCase(perfil.get("administrador"));
    }

    public static boolean esCliente() {
        String id = perfil == null ? null : perfil.get("idCliente");
        return id != null && !id.trim().isEmpty();
    }
}
