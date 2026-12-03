package ec.edu.monster.mashup.service;

import ec.edu.monster.mashup.config.JpaUtil;
import ec.edu.monster.mashup.model.CodigoQR;
import ec.edu.monster.mashup.model.Establecimiento;
import ec.edu.monster.mashup.repository.CodigoQRRepository;
import jakarta.persistence.EntityManager;
import java.util.List;
import java.util.UUID;

/** Crea y valida los códigos QR de los establecimientos (RF12, RF14). */
public class QRService {

    private static final String PATRON_UUID =
            "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}";

    private final CodigoQRRepository repositorio = new CodigoQRRepository();

    /** Genera un token UUID nuevo para el establecimiento y lo guarda en MySQL. */
    public Long generarCodigo(Long idEstablecimiento) {
        EntityManager em = JpaUtil.getEntityManager();
        try {
            em.getTransaction().begin();
            Establecimiento establecimiento = idEstablecimiento == null ? null
                    : em.find(Establecimiento.class, idEstablecimiento);
            if (establecimiento == null || !"ACTIVO".equals(establecimiento.getEstado())) {
                throw new IllegalArgumentException("Establecimiento no disponible");
            }
            CodigoQR qr = new CodigoQR();
            qr.setEstablecimiento(establecimiento);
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
        } finally {
            em.close();
        }
    }

    /**
     * Identifica el establecimiento a partir del token leído del QR.
     * Devuelve null si el QR no existe, está inactivo, expiró o el comercio está inactivo.
     */
    public CodigoQR identificar(String token) {
        if (token == null || !token.matches(PATRON_UUID)) {
            return null;
        }
        CodigoQR qr = repositorio.buscarPorToken(token);
        if (qr == null || !qr.isVigente() || !"ACTIVO".equals(qr.getEstablecimiento().getEstado())) {
            return null;
        }
        return qr;
    }

    /** Contenido del QR (EUREKABANK|PAY|token) para generar la imagen; null si no está activo. */
    public String contenido(Long idQR) {
        CodigoQR qr = idQR == null ? null : repositorio.buscarPorId(idQR);
        return qr == null || !"ACTIVO".equals(qr.getEstado()) ? null : qr.getContenido();
    }

    public List<CodigoQR> listar() {
        return repositorio.listar();
    }
}
