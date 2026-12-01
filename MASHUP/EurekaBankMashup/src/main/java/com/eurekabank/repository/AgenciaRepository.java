package com.eurekabank.repository;

import com.eurekabank.config.JpaUtil;
import com.eurekabank.model.Agencia;
import jakarta.persistence.EntityManager;
import jakarta.persistence.EntityManagerFactory;
import java.util.List;

public class AgenciaRepository {

    private final EntityManagerFactory emf;

    public AgenciaRepository() {
        this(null);
    }

    public AgenciaRepository(EntityManagerFactory emf) {
        this.emf = emf;
    }

    private EntityManager createEntityManager() {
        return emf != null ? emf.createEntityManager() : JpaUtil.getEntityManager();
    }

    public List<Agencia> listarAgenciasActivas() {
        EntityManager em = createEntityManager();
        try {
            return em.createQuery(
                "SELECT a FROM Agencia a WHERE a.estado = :estado ORDER BY a.nombre",
                Agencia.class
            )
            .setParameter("estado", "ACTIVA")
            .getResultList();
        } finally {
            em.close();
        }
    }

    public Agencia buscarPorId(Long id) {
        EntityManager em = createEntityManager();
        try {
            return em.find(Agencia.class, id);
        } finally {
            em.close();
        }
    }
}
