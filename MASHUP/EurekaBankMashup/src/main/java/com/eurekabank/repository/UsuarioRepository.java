package com.eurekabank.repository;

import com.eurekabank.config.JpaUtil;
import com.eurekabank.model.Usuario;
import jakarta.persistence.EntityManager;

public class UsuarioRepository {

    public Usuario buscarPorUsername(String username) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            return em.createQuery(
                "SELECT u FROM Usuario u JOIN FETCH u.cliente WHERE u.username = :username",
                Usuario.class
            )
            .setParameter("username", username)
            .getResultStream()
            .findFirst()
            .orElse(null);
        } finally {
            em.close();
        }
    }
}
