package ec.edu.monster.mashup.service;

import ec.edu.monster.mashup.config.JpaUtil;
import ec.edu.monster.mashup.model.Cuenta;
import ec.edu.monster.mashup.model.Establecimiento;
import ec.edu.monster.mashup.repository.EstablecimientoRepository;
import jakarta.persistence.EntityManager;
import java.util.List;

/** Registro de los comercios que recibirán pagos (RF11). */
public class EstablecimientoService {

    private final EstablecimientoRepository repositorio = new EstablecimientoRepository();

    public List<Establecimiento> listar() {
        return repositorio.listar();
    }

    public Long registrar(String nombre, String ruc, String direccion, String telefono,
            String correo, String cuentaReceptora) {
        nombre = limpiar(nombre);
        ruc = limpiar(ruc);
        cuentaReceptora = limpiar(cuentaReceptora);
        if (nombre.isEmpty() || ruc.isEmpty() || cuentaReceptora.isEmpty()) {
            throw new IllegalArgumentException("Nombre, RUC y cuenta receptora son obligatorios");
        }
        if (!ruc.matches("\\d{13}")) {
            throw new IllegalArgumentException("El RUC debe tener 13 dígitos");
        }
        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();
            Cuenta cuenta = em.find(Cuenta.class, cuentaReceptora);
            if (cuenta == null || !cuenta.isActiva()) {
                throw new IllegalArgumentException("La cuenta receptora no existe o no está activa");
            }
            Long rucUsado = em.createQuery("SELECT COUNT(e) FROM Establecimiento e WHERE e.ruc = :ruc", Long.class)
                    .setParameter("ruc", ruc).getSingleResult();
            if (rucUsado > 0) {
                throw new IllegalArgumentException("Ya existe un establecimiento con ese RUC");
            }
            Long cuentaUsada = em.createQuery(
                    "SELECT COUNT(e) FROM Establecimiento e WHERE e.cuentaReceptora.idCuenta = :cuenta", Long.class)
                    .setParameter("cuenta", cuentaReceptora).getSingleResult();
            if (cuentaUsada > 0) {
                throw new IllegalArgumentException("La cuenta ya está asignada a otro establecimiento");
            }
            Establecimiento e = new Establecimiento();
            e.setNombre(nombre);
            e.setRuc(ruc);
            e.setDireccion(limpiar(direccion));
            e.setTelefono(limpiar(telefono));
            e.setCorreo(limpiar(correo));
            e.setCuentaReceptora(cuenta);
            e.setEstado("ACTIVO");
            em.persist(e);
            em.getTransaction().commit();
            return e.getIdEstablecimiento();
        } catch (RuntimeException ex) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw ex;
        } finally {
            em.close();
        }
    }

    private static String limpiar(String s) {
        return s == null ? "" : s.trim();
    }
}
