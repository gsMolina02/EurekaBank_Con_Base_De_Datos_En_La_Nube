package ec.edu.monster.mashup.repository;

import ec.edu.monster.mashup.config.JpaUtil;
import ec.edu.monster.mashup.model.Cliente;
import ec.edu.monster.mashup.model.Empleado;
import ec.edu.monster.mashup.model.Permiso;
import ec.edu.monster.mashup.model.Usuario;
import jakarta.persistence.EntityManager;
import java.util.List;

/** Consultas del usuario autenticado: su empleado, su cliente y sus permisos. */
public class UsuarioRepository {

    public Usuario buscarActivo(String usuario) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                    "SELECT u FROM Usuario u JOIN FETCH u.empleado "
                    + "WHERE LOWER(u.usuario) = LOWER(:usuario) AND u.estado = 'ACTIVO'", Usuario.class)
                    .setParameter("usuario", usuario == null ? "" : usuario.trim())
                    .getResultStream().findFirst().orElse(null);
        } finally {
            em.close();
        }
    }

    /** El cliente es la persona con los mismos nombres y apellidos que el empleado del usuario. */
    public Cliente buscarClienteDe(Empleado e) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            List<Cliente> lista = em.createQuery(
                    "SELECT c FROM Cliente c WHERE UPPER(c.paterno) = UPPER(:paterno) "
                    + "AND UPPER(c.materno) = UPPER(:materno) AND UPPER(c.nombre) = UPPER(:nombre) "
                    + "ORDER BY c.idCliente", Cliente.class)
                    .setParameter("paterno", e.getPaterno())
                    .setParameter("materno", e.getMaterno())
                    .setParameter("nombre", e.getNombre())
                    .getResultList();
            return lista.isEmpty() ? null : lista.get(0);
        } finally {
            em.close();
        }
    }

    public boolean tienePermiso(String idEmpleado, int modulo) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            Long n = em.createQuery(
                    "SELECT COUNT(p) FROM Permiso p WHERE p.empleado = :empleado "
                    + "AND p.modulo = :modulo AND p.estado = 'ACTIVO'", Long.class)
                    .setParameter("empleado", idEmpleado)
                    .setParameter("modulo", modulo)
                    .getSingleResult();
            return n > 0;
        } finally {
            em.close();
        }
    }
}
