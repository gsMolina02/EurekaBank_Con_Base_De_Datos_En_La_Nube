package ec.edu.monster.mashup.repository;

import ec.edu.monster.mashup.config.JpaUtil;
import ec.edu.monster.mashup.model.Agencia;
import jakarta.persistence.EntityManager;
import java.util.List;

/** Consulta de las agencias registradas en MySQL. */
public class AgenciaRepository {

    public List<Agencia> listarAgenciasActivas() {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                    "SELECT a FROM Agencia a WHERE a.estado = :estado ORDER BY a.nombre", Agencia.class)
                    .setParameter("estado", "ACTIVA")
                    .getResultList();
        } finally {
            em.close();
        }
    }

    public Agencia buscarPorId(Long id) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.find(Agencia.class, id);
        } finally {
            em.close();
        }
    }
}
