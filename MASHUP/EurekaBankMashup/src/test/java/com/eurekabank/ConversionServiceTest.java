package com.eurekabank;

import com.eurekabank.integration.ExchangeRateProvider;
import com.eurekabank.model.Conversion;
import com.eurekabank.model.TasaCambio;
import com.eurekabank.service.ConversionService;
import java.math.BigDecimal;
import org.junit.jupiter.api.Test;
import static org.junit.jupiter.api.Assertions.*;

class ConversionServiceTest {

    private final ExchangeRateProvider mockProvider = new ExchangeRateProvider() {
        @Override
        public BigDecimal obtenerTasa(String origen, String destino) {
            return new BigDecimal("0.86");
        }

        @Override
        public TasaCambio obtenerTasaConFecha(String origen, String destino) {
            return new TasaCambio(origen, destino, new BigDecimal("0.86"), "2026-12-01");
        }
    };

    @Test
    void debeConvertirUsdAEurConPrecisionBigDecimal() {
        ConversionService service = new ConversionService(mockProvider);
        Conversion conv = service.convertirConDetalle(new BigDecimal("2500.00"), "USD", "EUR");
        assertEquals(new BigDecimal("2150.00"), conv.getImporteConvertido());
        assertEquals("2026-12-01", conv.getFechaReferencia());
    }

    @Test
    void debeDevolverMismoImporteCuandoMonedasSonIguales() {
        ConversionService service = new ConversionService(mockProvider);
        BigDecimal res = service.convertir(new BigDecimal("100"), "USD", "USD");
        assertEquals(new BigDecimal("100.00"), res);
    }

    @Test
    void debeRechazarImporteNegativoYMonedaInvalida() {
        ConversionService service = new ConversionService(mockProvider);
        assertThrows(IllegalArgumentException.class,
            () -> service.convertir(new BigDecimal("-50"), "USD", "EUR"));
        assertThrows(IllegalArgumentException.class,
            () -> service.convertir(new BigDecimal("50"), "US", "EUR"));
    }
}
