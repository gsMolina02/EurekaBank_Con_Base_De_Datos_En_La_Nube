package ec.edu.monster.mashup.repository;

import ec.edu.monster.mashup.config.JpaUtil;
import ec.edu.monster.mashup.model.Cuenta;
import jakarta.persistence.EntityManager;
import java.util.List;

/** Consulta de las cuentas activas de un cliente. */
public class CuentaRepository {

    public List<Cuenta> listarActivasDeCliente(String idCliente) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                    "SELECT c FROM Cuenta c JOIN FETCH c.cliente "
                    + "WHERE c.cliente.idCliente = :id AND c.estado = 'ACTIVO' ORDER BY c.idCuenta", Cuenta.class)
                    .setParameter("id", idCliente)
                    .getResultList();
        } finally {
            em.close();
        }
    }
}
