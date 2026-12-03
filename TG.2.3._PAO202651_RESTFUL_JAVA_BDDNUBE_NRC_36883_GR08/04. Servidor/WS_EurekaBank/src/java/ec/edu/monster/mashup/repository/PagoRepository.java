package ec.edu.monster.mashup.repository;

import ec.edu.monster.mashup.config.JpaUtil;
import ec.edu.monster.mashup.model.Pago;
import jakarta.persistence.EntityManager;
import java.util.List;

/** Consulta y almacenamiento de pagos QR. */
public class PagoRepository {

    public List<Pago> listarPorCliente(String idCliente) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                    "SELECT p FROM Pago p JOIN FETCH p.establecimiento JOIN FETCH p.cliente "
                    + "JOIN FETCH p.cuentaOrigen "
                    + "WHERE p.cliente.idCliente = :id ORDER BY p.fechaPago DESC", Pago.class)
                    .setParameter("id", idCliente)
                    .getResultList();
        } finally {
            em.close();
        }
    }

    /** Comprobante: solo si el pago es del cliente autenticado. */
    public Pago buscarDelCliente(String referencia, String idCliente) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                    "SELECT p FROM Pago p JOIN FETCH p.cliente JOIN FETCH p.establecimiento "
                    + "JOIN FETCH p.cuentaOrigen "
                    + "WHERE p.referencia = :referencia AND p.cliente.idCliente = :cliente", Pago.class)
                    .setParameter("referencia", referencia)
                    .setParameter("cliente", idCliente)
                    .getResultStream().findFirst().orElse(null);
        } finally {
            em.close();
        }
    }

    public List<Pago> listarTodos() {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                    "SELECT p FROM Pago p JOIN FETCH p.establecimiento JOIN FETCH p.cliente "
                    + "JOIN FETCH p.cuentaOrigen ORDER BY p.fechaPago DESC", Pago.class)
                    .getResultList();
        } finally {
            em.close();
        }
    }
}
