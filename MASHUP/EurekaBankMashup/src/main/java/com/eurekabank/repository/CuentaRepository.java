package com.eurekabank.repository;

import com.eurekabank.config.JpaUtil;
import com.eurekabank.model.Cuenta;
import jakarta.persistence.EntityManager;
import java.util.List;

public class CuentaRepository {

    public Cuenta buscarPorId(Long id) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.find(Cuenta.class, id);
        } finally {
            em.close();
        }
    }

    public List<Cuenta> listarPorCliente(Long idCliente) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                "SELECT c FROM Cuenta c WHERE c.cliente.idCliente = :id ORDER BY c.idCuenta",
                Cuenta.class
            )
            .setParameter("id", idCliente)
            .getResultList();
        } finally {
            em.close();
        }
    }

    public boolean perteneceAlCliente(Long idCuenta, Long idCliente) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            Long cantidad = em.createQuery(
                "SELECT COUNT(c) FROM Cuenta c WHERE c.idCuenta = :cuenta AND c.cliente.idCliente = :cliente",
                Long.class
            )
            .setParameter("cuenta", idCuenta)
            .setParameter("cliente", idCliente)
            .getSingleResult();
            return cantidad > 0;
        } finally {
            em.close();
        }
    }
}
