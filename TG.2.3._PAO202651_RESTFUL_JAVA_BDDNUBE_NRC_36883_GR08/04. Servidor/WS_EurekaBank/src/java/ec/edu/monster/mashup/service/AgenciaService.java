package ec.edu.monster.mashup.service;

import ec.edu.monster.mashup.model.Agencia;
import ec.edu.monster.mashup.repository.AgenciaRepository;
import java.util.List;
import java.util.logging.Logger;

/** Reglas de negocio de las agencias: solo activas y con coordenadas válidas. */
public class AgenciaService {

    private static final Logger LOG = Logger.getLogger(AgenciaService.class.getName());

    private final AgenciaRepository repository;

    public AgenciaService() {
        this(new AgenciaRepository());
    }

    public AgenciaService(AgenciaRepository repository) {
        this.repository = repository;
    }

    public List<Agencia> obtenerAgenciasDisponibles() {
        return repository.listarAgenciasActivas().stream()
                .filter(this::coordenadasValidas)
                .toList();
    }

    private boolean coordenadasValidas(Agencia a) {
        boolean ok = a.getLatitud() != null && a.getLongitud() != null
                && a.getLatitud().doubleValue() >= -90 && a.getLatitud().doubleValue() <= 90
                && a.getLongitud().doubleValue() >= -180 && a.getLongitud().doubleValue() <= 180;
        if (!ok) {
            // MAP12: se excluye y se registra el problema
            LOG.warning("Agencia " + a.getCodigo() + " excluida: coordenadas no válidas");
        }
        return ok;
    }
}
