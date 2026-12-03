package ec.edu.monster.mashup.service;

import ec.edu.monster.mashup.config.JpaUtil;
import ec.edu.monster.mashup.model.Cliente;
import ec.edu.monster.mashup.model.CodigoQR;
import ec.edu.monster.mashup.model.Cuenta;
import ec.edu.monster.mashup.model.Establecimiento;
import ec.edu.monster.mashup.model.Movimiento;
import ec.edu.monster.mashup.model.Pago;
import jakarta.persistence.EntityManager;
import jakarta.persistence.LockModeType;
import jakarta.persistence.PersistenceException;
import java.math.BigDecimal;
import java.time.LocalDateTime;
import java.util.UUID;

/**
 * Procesa los pagos QR en una única transacción JPA (débito al cliente y crédito al comercio).
 * Si alguna operación falla se ejecuta rollback (ACID). Aplica las reglas RN01 a RN12 del taller.
 */
public class PagoService {

    /** Tipos de movimiento de eurekabank (equivalen a PAGO_QR_SALIDA y PAGO_QR_ENTRADA). */
    public static final String TIPO_PAGO_SALIDA = "011";
    public static final String TIPO_PAGO_ENTRADA = "012";
    public static final String TIPO_ANULACION_ENTRADA = "013";
    public static final String TIPO_ANULACION_SALIDA = "014";

    private final PerfilService perfiles = new PerfilService();

    /**
     * @return referencia única del pago confirmado
     * @throws IllegalArgumentException datos o reglas de negocio no válidos
     * @throws SecurityException la cuenta no pertenece al cliente autenticado
     * @throws IllegalStateException la solicitud ya fue procesada (idempotencia)
     */
    public String procesarPago(String usuario, String idCuentaOrigen, String tokenQR,
            BigDecimal importe, String claveIdempotencia) {
        validarImporte(importe);                                            // RN08
        if (tokenQR == null || claveIdempotencia == null || idCuentaOrigen == null) {
            throw new IllegalArgumentException("Datos del pago incompletos");
        }
        PerfilService.Perfil perfil = perfiles.exigirCliente(usuario);      // RN01

        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();

            // 1. Evitar procesar nuevamente una solicitud (RN11).
            Long repetido = em.createQuery(
                    "SELECT COUNT(p) FROM Pago p WHERE p.claveIdempotencia = :clave", Long.class)
                    .setParameter("clave", claveIdempotencia)
                    .getSingleResult();
            if (repetido > 0) {
                throw new IllegalStateException("La solicitud ya fue procesada");
            }

            // 2. Recuperar y validar el código QR (RN03, RN04) y el comercio (RN02).
            CodigoQR qr = em.createQuery(
                    "SELECT q FROM CodigoQR q JOIN FETCH q.establecimiento e "
                    + "JOIN FETCH e.cuentaReceptora WHERE q.token = :token", CodigoQR.class)
                    .setParameter("token", tokenQR)
                    .getResultStream().findFirst().orElse(null);
            if (qr == null) {
                throw new IllegalArgumentException("Código QR no existe");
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
            String idCuentaDestino = comercio.getCuentaReceptora().getIdCuenta();

            // 3. Impedir el pago a la misma cuenta.
            if (idCuentaOrigen.equals(idCuentaDestino)) {
                throw new IllegalArgumentException("Las cuentas no pueden ser iguales");
            }

            // 4. Bloquear ambas cuentas en orden ascendente para reducir el riesgo de deadlock.
            Cuenta[] cuentas = bloquear(em, idCuentaOrigen, idCuentaDestino);
            Cuenta origen = cuentas[0];
            Cuenta destino = cuentas[1];

            // 5. Validar cuentas (RN05, RN06, RN07).
            if (origen == null || destino == null) {
                throw new IllegalArgumentException("No se encontraron las cuentas");
            }
            if (!origen.getCliente().getIdCliente().equals(perfil.cliente.getIdCliente())) {
                throw new SecurityException("La cuenta no pertenece al cliente");
            }
            if (!origen.isActiva() || !destino.isActiva()) {
                throw new IllegalArgumentException("Alguna cuenta está inactiva");
            }

            // 6. Verificar monedas (RN10).
            if (!origen.getMoneda().equals(destino.getMoneda())) {
                throw new IllegalArgumentException("Las monedas no coinciden");
            }
            if (!"USD".equals(origen.getMonedaIso())) {
                throw new IllegalArgumentException("Moneda no habilitada para este pago");
            }

            // 7. Verificar saldo (RN09).
            if (origen.getSaldo().compareTo(importe) < 0) {
                throw new IllegalArgumentException("Saldo insuficiente");
            }

            // 8. Calcular saldos.
            origen.setSaldo(origen.getSaldo().subtract(importe));
            destino.setSaldo(destino.getSaldo().add(importe));

            // 9. Crear referencia única.
            String referencia = "EB-" + UUID.randomUUID();

            // 10. Registrar pago.
            Pago pago = new Pago();
            pago.setReferencia(referencia);
            pago.setCliente(em.getReference(Cliente.class, perfil.cliente.getIdCliente()));
            pago.setCuentaOrigen(origen);
            pago.setEstablecimiento(comercio);
            pago.setCodigoQR(qr);
            pago.setImporte(importe);
            pago.setMoneda(origen.getMonedaIso());
            pago.setEstado("CONFIRMADO");
            pago.setClaveIdempotencia(claveIdempotencia);
            pago.setFechaPago(LocalDateTime.now());
            em.persist(pago);

            // 11 y 12. Registrar el débito y el crédito (incrementan int_cuencontmov).
            em.persist(new Movimiento(origen, TIPO_PAGO_SALIDA, importe, perfil.idEmpleado, idCuentaDestino));
            em.persist(new Movimiento(destino, TIPO_PAGO_ENTRADA, importe, perfil.idEmpleado, idCuentaOrigen));

            // 13. Confirmar todas las operaciones (RN12).
            em.getTransaction().commit();
            return referencia;
        } catch (RuntimeException e) {
            rollback(em);
            if (e instanceof PersistenceException && esDuplicado(e)) {
                // Dos solicitudes simultáneas con la misma clave: la restricción única de MySQL decide.
                throw new IllegalStateException("La solicitud ya fue procesada", e);
            }
            throw e;
        } finally {
            em.close();
        }
    }

    /** RF21: reversión autorizada (Administrador) y auditada con movimientos 013/014. */
    public String anularPago(String usuarioAdmin, String referencia) {
        PerfilService.Perfil admin = perfiles.exigirAdministrador(usuarioAdmin);
        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();
            Pago pago = em.createQuery(
                    "SELECT p FROM Pago p JOIN FETCH p.establecimiento e JOIN FETCH e.cuentaReceptora "
                    + "JOIN FETCH p.cuentaOrigen WHERE p.referencia = :referencia", Pago.class)
                    .setParameter("referencia", referencia == null ? "" : referencia.trim())
                    .setLockMode(LockModeType.PESSIMISTIC_WRITE)
                    .getResultStream().findFirst().orElse(null);
            if (pago == null) {
                throw new IllegalArgumentException("El pago no existe");
            }
            if (!"CONFIRMADO".equals(pago.getEstado())) {
                throw new IllegalArgumentException("Solo se pueden anular pagos confirmados");
            }
            String idCliente = pago.getCuentaOrigen().getIdCuenta();
            String idComercio = pago.getEstablecimiento().getCuentaReceptora().getIdCuenta();
            Cuenta[] cuentas = bloquear(em, idCliente, idComercio);
            Cuenta cliente = cuentas[0];
            Cuenta comercio = cuentas[1];
            if (comercio.getSaldo().compareTo(pago.getImporte()) < 0) {
                throw new IllegalArgumentException("El comercio no tiene saldo para revertir el pago");
            }
            comercio.setSaldo(comercio.getSaldo().subtract(pago.getImporte()));
            cliente.setSaldo(cliente.getSaldo().add(pago.getImporte()));
            em.persist(new Movimiento(comercio, TIPO_ANULACION_SALIDA, pago.getImporte(), admin.idEmpleado, idCliente));
            em.persist(new Movimiento(cliente, TIPO_ANULACION_ENTRADA, pago.getImporte(), admin.idEmpleado, idComercio));
            pago.setEstado("ANULADO");
            em.getTransaction().commit();
            return pago.getReferencia();
        } catch (RuntimeException e) {
            rollback(em);
            throw e;
        } finally {
            em.close();
        }
    }

    /** Devuelve {cuenta a, cuenta b} bloqueadas con SELECT ... FOR UPDATE en orden ascendente. */
    private static Cuenta[] bloquear(EntityManager em, String a, String b) {
        String primero = a.compareTo(b) <= 0 ? a : b;
        String segundo = primero.equals(a) ? b : a;
        Cuenta cuentaPrimera = bloquearUna(em, primero);
        Cuenta cuentaSegunda = bloquearUna(em, segundo);
        return primero.equals(a)
                ? new Cuenta[] {cuentaPrimera, cuentaSegunda}
                : new Cuenta[] {cuentaSegunda, cuentaPrimera};
    }

    /** Relee la cuenta con SELECT ... FOR UPDATE, aunque ya estuviera cargada en el contexto. */
    private static Cuenta bloquearUna(EntityManager em, String id) {
        Cuenta c = em.find(Cuenta.class, id);
        if (c != null) {
            em.refresh(c, LockModeType.PESSIMISTIC_WRITE);
        }
        return c;
    }

    private static void validarImporte(BigDecimal importe) {
        if (importe == null || importe.compareTo(BigDecimal.ZERO) <= 0 || importe.scale() > 2) {
            throw new IllegalArgumentException("Importe inválido");
        }
    }

    private static void rollback(EntityManager em) {
        if (em.getTransaction().isActive()) {
            em.getTransaction().rollback();
        }
    }

    private static boolean esDuplicado(Throwable e) {
        for (Throwable t = e; t != null; t = t.getCause()) {
            String m = t.getMessage();
            if (m != null && m.contains("Duplicate entry")) {
                return true;
            }
        }
        return false;
    }
}
