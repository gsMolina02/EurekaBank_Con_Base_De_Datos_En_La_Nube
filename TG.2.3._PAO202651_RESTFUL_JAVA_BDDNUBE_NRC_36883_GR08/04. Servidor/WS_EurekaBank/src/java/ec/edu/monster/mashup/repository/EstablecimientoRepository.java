package ec.edu.monster.mashup.repository;

import ec.edu.monster.mashup.config.JpaUtil;
import ec.edu.monster.mashup.model.Establecimiento;
import jakarta.persistence.EntityManager;
import java.util.List;

/** Consulta de los establecimientos registrados. */
public class EstablecimientoRepository {

    public List<Establecimiento> listar() {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                    "SELECT e FROM Establecimiento e JOIN FETCH e.cuentaReceptora ORDER BY e.nombre",
                    Establecimiento.class)
                    .getResultList();
        } finally {
            em.close();
        }
    }
}
