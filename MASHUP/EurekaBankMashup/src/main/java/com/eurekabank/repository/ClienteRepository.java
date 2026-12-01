package com.eurekabank.repository;

import com.eurekabank.config.JpaUtil;
import com.eurekabank.model.Cliente;
import jakarta.persistence.EntityManager;
import java.util.List;

public class ClienteRepository {

    public Cliente buscarPorId(Long id) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.find(Cliente.class, id);
        } finally {
            em.close();
        }
    }

    public List<Cliente> listarTodos() {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery("SELECT c FROM Cliente c ORDER BY c.idCliente", Cliente.class)
                .getResultList();
        } finally {
            em.close();
        }
    }
}
