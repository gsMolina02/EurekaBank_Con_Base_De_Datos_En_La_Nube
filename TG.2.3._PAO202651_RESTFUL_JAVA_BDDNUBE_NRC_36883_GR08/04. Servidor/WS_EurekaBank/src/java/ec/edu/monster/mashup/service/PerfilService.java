package ec.edu.monster.mashup.service;

import ec.edu.monster.mashup.dto.PerfilDTO;
import ec.edu.monster.mashup.model.Cliente;
import ec.edu.monster.mashup.model.Permiso;
import ec.edu.monster.mashup.model.Usuario;
import ec.edu.monster.mashup.repository.UsuarioRepository;

/**
 * Identifica al actor del MASHUP: Cliente (tiene cuentas propias) o Administrador
 * (permiso del módulo Tablas: registra comercios y habilita sus QR).
 */
public class PerfilService {

    private final UsuarioRepository repositorio = new UsuarioRepository();

    /** Datos internos del usuario: código de empleado y cliente asociado. */
    public static final class Perfil {
        public final String usuario;
        public final String idEmpleado;
        public final boolean administrador;
        public final Cliente cliente;

        Perfil(String usuario, String idEmpleado, boolean administrador, Cliente cliente) {
            this.usuario = usuario;
            this.idEmpleado = idEmpleado;
            this.administrador = administrador;
            this.cliente = cliente;
        }
    }

    public Perfil obtener(String usuario) {
        Usuario u = repositorio.buscarActivo(usuario);
        if (u == null) {
            throw new SecurityException("Usuario no autenticado");
        }
        boolean admin = repositorio.tienePermiso(u.getIdEmpleado(), Permiso.MODULO_TABLAS);
        Cliente cliente = repositorio.buscarClienteDe(u.getEmpleado());
        return new Perfil(u.getUsuario(), u.getIdEmpleado(), admin, cliente);
    }

    /** RN01: operaciones de cliente. */
    public Perfil exigirCliente(String usuario) {
        Perfil p = obtener(usuario);
        if (p.cliente == null) {
            throw new SecurityException("El usuario no tiene cuentas de cliente en EurekaBank");
        }
        return p;
    }

    /** Operaciones del Administrador. */
    public Perfil exigirAdministrador(String usuario) {
        Perfil p = obtener(usuario);
        if (!p.administrador) {
            throw new SecurityException("Operación reservada al Administrador");
        }
        return p;
    }

    public PerfilDTO comoDTO(String usuario) {
        Perfil p = obtener(usuario);
        PerfilDTO dto = new PerfilDTO();
        dto.setUsuario(p.usuario);
        dto.setAdministrador(p.administrador);
        if (p.cliente != null) {
            dto.setIdCliente(p.cliente.getIdCliente());
            dto.setNombreCliente(p.cliente.getNombreCompleto());
        }
        return dto;
    }
}
