package com.eurekabank.repository;

import com.eurekabank.config.JpaUtil;
import com.eurekabank.model.Establecimiento;
import jakarta.persistence.EntityManager;
import java.util.List;

public class EstablecimientoRepository {

    public Establecimiento buscarPorId(Long id) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.find(Establecimiento.class, id);
        } finally {
            em.close();
        }
    }

    public List<Establecimiento> listarTodos() {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                "SELECT e FROM Establecimiento e JOIN FETCH e.cuentaReceptora ORDER BY e.idEstablecimiento",
                Establecimiento.class
            ).getResultList();
        } finally {
            em.close();
        }
    }
}
