package com.eurekabank.service;

import com.eurekabank.config.JpaUtil;
import com.eurekabank.model.Cuenta;
import com.eurekabank.model.Movimiento;
import com.eurekabank.repository.CuentaRepository;
import jakarta.persistence.EntityManager;
import jakarta.persistence.LockModeType;
import java.math.BigDecimal;
import java.util.List;

public class CuentaService {

    private final CuentaRepository cuentaRepository = new CuentaRepository();

    public List<Cuenta> listarPorCliente(Long idCliente) {
        return cuentaRepository.listarPorCliente(idCliente);
    }

    public Cuenta buscarPorId(Long idCuenta) {
        return cuentaRepository.buscarPorId(idCuenta);
    }

    public boolean perteneceAlCliente(Long idCuenta, Long idCliente) {
        return cuentaRepository.perteneceAlCliente(idCuenta, idCliente);
    }

    public void depositar(Long idCuenta, BigDecimal valor) {
        depositar(idCuenta, valor, "Depósito bancario");
    }

    public void depositar(Long idCuenta, BigDecimal valor, String descripcion) {
        validarValor(valor);
        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();
            Cuenta cuenta = em.find(Cuenta.class, idCuenta, LockModeType.PESSIMISTIC_WRITE);
            validarCuenta(cuenta);

            BigDecimal nuevoSaldo = cuenta.getSaldo().add(valor);
            cuenta.setSaldo(nuevoSaldo);

            Movimiento movimiento = new Movimiento();
            movimiento.setCuenta(cuenta);
            movimiento.setTipo("DEPOSITO");
            movimiento.setValor(valor);
            movimiento.setDescripcion(
                (descripcion == null || descripcion.isBlank()) ? "Depósito bancario" : descripcion.trim()
            );
            movimiento.setSaldoResultante(nuevoSaldo);

            em.persist(movimiento);
            em.getTransaction().commit();
        } catch (RuntimeException e) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw e;
        } catch (Exception e) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw new RuntimeException("Error al realizar el depósito", e);
        } finally {
            em.close();
        }
    }

    public void retirar(Long idCuenta, BigDecimal valor) {
        retirar(idCuenta, valor, "Retiro bancario");
    }

    public void retirar(Long idCuenta, BigDecimal valor, String descripcion) {
        validarValor(valor);
        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();
            Cuenta cuenta = em.find(Cuenta.class, idCuenta, LockModeType.PESSIMISTIC_WRITE);
            validarCuenta(cuenta);

            if (cuenta.getSaldo().compareTo(valor) < 0) {
                throw new IllegalArgumentException("Saldo insuficiente");
            }

            BigDecimal nuevoSaldo = cuenta.getSaldo().subtract(valor);
            cuenta.setSaldo(nuevoSaldo);

            Movimiento movimiento = new Movimiento();
            movimiento.setCuenta(cuenta);
            movimiento.setTipo("RETIRO");
            movimiento.setValor(valor);
            movimiento.setDescripcion(
                (descripcion == null || descripcion.isBlank()) ? "Retiro bancario" : descripcion.trim()
            );
            movimiento.setSaldoResultante(nuevoSaldo);

            em.persist(movimiento);
            em.getTransaction().commit();
        } catch (RuntimeException e) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw e;
        } catch (Exception e) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw new RuntimeException("Error al realizar el retiro", e);
        } finally {
            em.close();
        }
    }

    private void validarValor(BigDecimal valor) {
        if (valor == null || valor.compareTo(BigDecimal.ZERO) <= 0 || valor.scale() > 2) {
            throw new IllegalArgumentException("El valor debe ser mayor que cero (máximo 2 decimales)");
        }
    }

    private void validarCuenta(Cuenta cuenta) {
        if (cuenta == null) {
            throw new IllegalArgumentException("La cuenta no existe");
        }
        if (!"ACTIVA".equals(cuenta.getEstado())) {
            throw new IllegalArgumentException("La cuenta no está activa");
        }
    }
}
