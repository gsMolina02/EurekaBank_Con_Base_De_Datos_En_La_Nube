package com.eurekabank;

import com.eurekabank.model.Agencia;
import com.eurekabank.repository.AgenciaRepository;
import com.eurekabank.service.AgenciaService;
import java.math.BigDecimal;
import java.util.List;
import org.junit.jupiter.api.Test;
import static org.junit.jupiter.api.Assertions.*;

class AgenciaServiceTest {

    @Test
    void debeFiltrarAgenciasConCoordenadasInvalidas() {
        Agencia valida = new Agencia();
        valida.setCodigo("AGE001");
        valida.setNombre("Agencia Centro");
        valida.setLatitud(new BigDecimal("-0.2201640"));
        valida.setLongitud(new BigDecimal("-78.5123270"));
        valida.setEstado("ACTIVA");

        Agencia sinCoords = new Agencia();
        sinCoords.setCodigo("AGE999");
        sinCoords.setNombre("Agencia Sin Coordenadas");
        sinCoords.setEstado("ACTIVA");

        Agencia fueraRango = new Agencia();
        fueraRango.setCodigo("AGE998");
        fueraRango.setNombre("Agencia Inválida");
        fueraRango.setLatitud(new BigDecimal("120.0000000"));
        fueraRango.setLongitud(new BigDecimal("-78.5000000"));
        fueraRango.setEstado("ACTIVA");

        AgenciaRepository fakeRepo = new AgenciaRepository(null) {
            @Override
            public List<Agencia> listarAgenciasActivas() {
                return List.of(valida, sinCoords, fueraRango);
            }
        };

        AgenciaService service = new AgenciaService(fakeRepo);
        List<Agencia> resultado = service.obtenerAgenciasDisponibles();
        assertEquals(1, resultado.size());
        assertEquals("AGE001", resultado.get(0).getCodigo());
    }
}
