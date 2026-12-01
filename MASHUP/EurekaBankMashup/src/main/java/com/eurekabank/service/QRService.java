package com.eurekabank.service;

import com.eurekabank.config.JpaUtil;
import com.eurekabank.model.Cliente;
import com.eurekabank.model.CodigoQR;
import com.eurekabank.model.Cuenta;
import com.eurekabank.model.Establecimiento;
import jakarta.persistence.EntityManager;
import java.math.BigDecimal;
import java.util.UUID;

public class QRService {

    public Long generarCodigo(Long idEstablecimiento) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();
            Establecimiento establecimiento = em.find(Establecimiento.class, idEstablecimiento);
            if (establecimiento == null || !"ACTIVO".equals(establecimiento.getEstado())) {
                throw new IllegalArgumentException("Establecimiento no disponible");
            }

            String token = UUID.randomUUID().toString();
            CodigoQR qr = new CodigoQR();
            qr.setEstablecimiento(establecimiento);
            qr.setToken(token);
            qr.setEstado("ACTIVO");

            em.persist(qr);
            em.getTransaction().commit();
            return qr.getIdQR();
        } catch (RuntimeException e) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw e;
        } catch (Exception e) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw new RuntimeException("No se pudo generar el código QR", e);
        } finally {
            em.close();
        }
    }

    /**
     * Registra un nuevo establecimiento comercial junto con su titular comercial,
     * cuenta receptora USD y código QR inicial en una transacción atómica.
     */
    public Long registrarEstablecimientoConQR(
            String nombre,
            String ruc,
            String direccion,
            String telefono,
            String correo) {
        if (nombre == null || nombre.isBlank() || ruc == null || ruc.isBlank() || correo == null || correo.isBlank()) {
            throw new IllegalArgumentException("Nombre, RUC y correo son obligatorios");
        }
        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();

            Cliente titular = new Cliente();
            titular.setIdentificacion(ruc.trim());
            titular.setNombre(nombre.trim());
            titular.setApellido("(Comercio)");
            titular.setCorreo(correo.trim());
            titular.setTelefono(telefono != null ? telefono.trim() : null);
            em.persist(titular);
            em.flush();

            Cuenta cuentaComercial = new Cuenta();
            cuentaComercial.setCliente(titular);
            cuentaComercial.setNumeroCuenta("99" + String.format("%09d", System.currentTimeMillis() % 1_000_000_000L));
            cuentaComercial.setTipo("COMERCIAL");
            cuentaComercial.setSaldo(BigDecimal.ZERO.setScale(2));
            cuentaComercial.setMoneda("USD");
            cuentaComercial.setEstado("ACTIVA");
            em.persist(cuentaComercial);
            em.flush();

            Establecimiento est = new Establecimiento();
            est.setNombre(nombre.trim());
            est.setRuc(ruc.trim());
            est.setDireccion(direccion != null ? direccion.trim() : "");
            est.setTelefono(telefono != null ? telefono.trim() : "");
            est.setCorreo(correo.trim());
            est.setCuentaReceptora(cuentaComercial);
            est.setEstado("ACTIVO");
            em.persist(est);
            em.flush();

            CodigoQR qr = new CodigoQR();
            qr.setEstablecimiento(est);
            qr.setToken(UUID.randomUUID().toString());
            qr.setEstado("ACTIVO");
            em.persist(qr);

            em.getTransaction().commit();
            return qr.getIdQR();
        } catch (RuntimeException e) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw e;
        } catch (Exception e) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw new RuntimeException("No se pudo registrar el establecimiento", e);
        } finally {
            em.close();
        }
    }
}
