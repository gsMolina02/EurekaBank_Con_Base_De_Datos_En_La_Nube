package com.eurekabank.service;

import com.eurekabank.config.JpaUtil;
import com.eurekabank.model.*;
import jakarta.persistence.EntityManager;
import jakarta.persistence.LockModeType;
import jakarta.persistence.NoResultException;
import java.math.BigDecimal;
import java.time.LocalDateTime;
import java.util.UUID;

public class PagoService {

    public String procesarPago(
            Long idCliente,
            Long idCuentaOrigen,
            String tokenQR,
            BigDecimal importe,
            String claveIdempotencia) {
        validarImporte(importe);
        if (tokenQR == null || tokenQR.isBlank() || claveIdempotencia == null || claveIdempotencia.isBlank()) {
            throw new IllegalArgumentException("Datos del pago incompletos");
        }

        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();

            // 1. Evitar procesar nuevamente una solicitud (idempotencia).
            Pago pagoExistente = em.createQuery(
                "SELECT p FROM Pago p WHERE p.claveIdempotencia = :clave",
                Pago.class
            )
            .setParameter("clave", claveIdempotencia)
            .getResultStream()
            .findFirst()
            .orElse(null);

            if (pagoExistente != null) {
                throw new IllegalStateException("La solicitud ya fue procesada");
            }

            // 2. Recuperar y validar el código QR.
            CodigoQR qr;
            try {
                qr = em.createQuery(
                    "SELECT q FROM CodigoQR q " +
                    "JOIN FETCH q.establecimiento e " +
                    "JOIN FETCH e.cuentaReceptora " +
                    "WHERE q.token = :token",
                    CodigoQR.class
                )
                .setParameter("token", tokenQR)
                .getSingleResult();
            } catch (NoResultException e) {
                throw new IllegalArgumentException("Código QR no encontrado");
            }

            if (!"ACTIVO".equals(qr.getEstado())) {
                throw new IllegalArgumentException("Código QR inactivo");
            }
            if (qr.getFechaExpiracion() != null && qr.getFechaExpiracion().isBefore(LocalDateTime.now())) {
                throw new IllegalArgumentException("Código QR expirado");
            }

            Establecimiento comercio = qr.getEstablecimiento();
            if (!"ACTIVO".equals(comercio.getEstado())) {
                throw new IllegalArgumentException("Establecimiento inactivo");
            }

            Long idCuentaDestino = comercio.getCuentaReceptora().getIdCuenta();

            // 3. Impedir el pago a la misma cuenta.
            if (idCuentaOrigen.equals(idCuentaDestino)) {
                throw new IllegalArgumentException("Las cuentas de origen y destino no pueden ser iguales");
            }

            // 4. Bloquear ambas cuentas en orden ascendente para evitar deadlocks.
            Long primero = Math.min(idCuentaOrigen, idCuentaDestino);
            Long segundo = Math.max(idCuentaOrigen, idCuentaDestino);

            Cuenta cuentaPrimera = em.find(Cuenta.class, primero, LockModeType.PESSIMISTIC_WRITE);
            Cuenta cuentaSegunda = em.find(Cuenta.class, segundo, LockModeType.PESSIMISTIC_WRITE);

            Cuenta origen = idCuentaOrigen.equals(primero) ? cuentaPrimera : cuentaSegunda;
            Cuenta destino = idCuentaDestino.equals(primero) ? cuentaPrimera : cuentaSegunda;

            // 5. Validar cuentas y propiedad.
            if (origen == null || destino == null) {
                throw new IllegalArgumentException("No se encontraron las cuentas");
            }
            if (!origen.getCliente().getIdCliente().equals(idCliente)) {
                throw new SecurityException("La cuenta no pertenece al cliente autenticado");
            }
            if (!"ACTIVA".equals(origen.getEstado()) || !"ACTIVA".equals(destino.getEstado())) {
                throw new IllegalArgumentException("Alguna de las cuentas está inactiva");
            }

            // 6. Verificar monedas.
            if (!origen.getMoneda().equals(destino.getMoneda())) {
                throw new IllegalArgumentException("Las monedas de las cuentas no coinciden");
            }
            if (!"USD".equals(origen.getMoneda())) {
                throw new IllegalArgumentException("Moneda no habilitada para pagos QR");
            }

            // 7. Verificar saldo disponible.
            if (origen.getSaldo().compareTo(importe) < 0) {
                throw new IllegalArgumentException("Saldo insuficiente");
            }

            // 8. Actualizar saldos atómicamente.
            BigDecimal saldoOrigen = origen.getSaldo().subtract(importe);
            BigDecimal saldoDestino = destino.getSaldo().add(importe);
            origen.setSaldo(saldoOrigen);
            destino.setSaldo(saldoDestino);

            // 9. Crear referencia única.
            String referencia = "EB-" + UUID.randomUUID();

            // 10. Registrar el pago.
            Pago pago = new Pago();
            pago.setReferencia(referencia);
            pago.setCliente(em.getReference(Cliente.class, idCliente));
            pago.setCuentaOrigen(origen);
            pago.setEstablecimiento(comercio);
            pago.setCodigoQR(qr);
            pago.setImporte(importe);
            pago.setMoneda(origen.getMoneda());
            pago.setEstado("CONFIRMADO");
            pago.setClaveIdempotencia(claveIdempotencia);
            pago.setFechaPago(LocalDateTime.now());
            em.persist(pago);

            // 11. Registrar movimiento de débito.
            Movimiento debito = new Movimiento();
            debito.setCuenta(origen);
            debito.setTipo("PAGO_QR_SALIDA");
            debito.setValor(importe);
            debito.setDescripcion("Pago QR a " + comercio.getNombre());
            debito.setSaldoResultante(saldoOrigen);
            em.persist(debito);

            // 12. Registrar movimiento de crédito.
            Movimiento credito = new Movimiento();
            credito.setCuenta(destino);
            credito.setTipo("PAGO_QR_ENTRADA");
            credito.setValor(importe);
            credito.setDescripcion("Pago recibido: " + referencia);
            credito.setSaldoResultante(saldoDestino);
            em.persist(credito);

            // 13. Confirmar toda la transacción ACID.
            em.getTransaction().commit();
            return referencia;
        } catch (RuntimeException e) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw e;
        } catch (Exception e) {
            if (em.getTransaction().isActive()) {
                em.getTransaction().rollback();
            }
            throw new RuntimeException("Error interno al procesar el pago", e);
        } finally {
            em.close();
        }
    }

    private void validarImporte(BigDecimal importe) {
        if (importe == null || importe.compareTo(BigDecimal.ZERO) <= 0 || importe.scale() > 2) {
            throw new IllegalArgumentException("Importe inválido");
        }
    }
}
