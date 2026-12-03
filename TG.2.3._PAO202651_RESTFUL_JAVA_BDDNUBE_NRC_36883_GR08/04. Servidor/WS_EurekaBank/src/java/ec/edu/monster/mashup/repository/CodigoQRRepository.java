package ec.edu.monster.mashup.repository;

import ec.edu.monster.mashup.config.JpaUtil;
import ec.edu.monster.mashup.model.CodigoQR;
import jakarta.persistence.EntityManager;
import java.util.List;

/** Consulta de los códigos QR de los establecimientos. */
public class CodigoQRRepository {

    public CodigoQR buscarPorToken(String token) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                    "SELECT q FROM CodigoQR q JOIN FETCH q.establecimiento e "
                    + "WHERE q.token = :token", CodigoQR.class)
                    .setParameter("token", token)
                    .getResultStream().findFirst().orElse(null);
        } finally {
            em.close();
        }
    }

    public CodigoQR buscarPorId(Long idQR) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                    "SELECT q FROM CodigoQR q JOIN FETCH q.establecimiento WHERE q.idQR = :id", CodigoQR.class)
                    .setParameter("id", idQR)
                    .getResultStream().findFirst().orElse(null);
        } finally {
            em.close();
        }
    }

    public List<CodigoQR> listar() {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                    "SELECT q FROM CodigoQR q JOIN FETCH q.establecimiento ORDER BY q.idQR DESC", CodigoQR.class)
                    .getResultList();
        } finally {
            em.close();
        }
    }
}
