package com.eurekabank.service;

import com.eurekabank.integration.ExchangeRateProvider;
import com.eurekabank.integration.FrankfurterClient;
import com.eurekabank.model.Conversion;
import com.eurekabank.model.TasaCambio;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.time.LocalDate;

public class ConversionService {

    private final ExchangeRateProvider api;

    public ConversionService() {
        this(new FrankfurterClient());
    }

    public ConversionService(ExchangeRateProvider api) {
        this.api = api;
    }

    public BigDecimal convertir(BigDecimal importe, String origen, String destino) {
        return convertirConDetalle(importe, origen, destino).getImporteConvertido();
    }

    public Conversion convertirConDetalle(BigDecimal importe, String origen, String destino) {
        if (importe == null || importe.compareTo(BigDecimal.ZERO) < 0) {
            throw new IllegalArgumentException("Importe inválido");
        }
        if (origen == null || destino == null
                || !origen.matches("[A-Z]{3}")
                || !destino.matches("[A-Z]{3}")) {
            throw new IllegalArgumentException("Código de moneda inválido");
        }
        if (origen.equals(destino)) {
            BigDecimal monto = importe.setScale(2, RoundingMode.HALF_UP);
            return new Conversion(origen, destino, BigDecimal.ONE, monto, monto, LocalDate.now().toString());
        }
        TasaCambio tasaCambio = api.obtenerTasaConFecha(origen, destino);
        BigDecimal convertido = importe.multiply(tasaCambio.getTasa())
            .setScale(2, RoundingMode.HALF_UP);
        return new Conversion(
            origen,
            destino,
            tasaCambio.getTasa(),
            importe.setScale(2, RoundingMode.HALF_UP),
            convertido,
            tasaCambio.getFecha()
        );
    }
}
