package com.eurekabank.repository;

import com.eurekabank.config.JpaUtil;
import com.eurekabank.model.CodigoQR;
import jakarta.persistence.EntityManager;
import java.util.List;

public class CodigoQRRepository {

    public CodigoQR buscarPorId(Long idQR) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.find(CodigoQR.class, idQR);
        } finally {
            em.close();
        }
    }

    public CodigoQR buscarPorTokenConEstablecimiento(String token) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                "SELECT q FROM CodigoQR q JOIN FETCH q.establecimiento e WHERE q.token = :token",
                CodigoQR.class
            )
            .setParameter("token", token)
            .getResultStream()
            .findFirst()
            .orElse(null);
        } finally {
            em.close();
        }
    }

    public List<CodigoQR> listarActivos() {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                "SELECT q FROM CodigoQR q JOIN FETCH q.establecimiento e " +
                "WHERE q.estado = 'ACTIVO' AND e.estado = 'ACTIVO' " +
                "ORDER BY q.idQR DESC",
                CodigoQR.class
            ).getResultList();
        } finally {
            em.close();
        }
    }
}
