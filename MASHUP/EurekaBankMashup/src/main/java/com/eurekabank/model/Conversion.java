package com.eurekabank.model;

import java.math.BigDecimal;

/**
 * Representa el resultado completo de una conversión monetaria.
 */
public class Conversion {

    private final String monedaOrigen;
    private final String monedaDestino;
    private final BigDecimal tasa;
    private final BigDecimal importe;
    private final BigDecimal importeConvertido;
    private final String fechaReferencia;

    public Conversion(
            String monedaOrigen,
            String monedaDestino,
            BigDecimal tasa,
            BigDecimal importe,
            BigDecimal importeConvertido,
            String fechaReferencia) {
        this.monedaOrigen = monedaOrigen;
        this.monedaDestino = monedaDestino;
        this.tasa = tasa;
        this.importe = importe;
        this.importeConvertido = importeConvertido;
        this.fechaReferencia = fechaReferencia;
    }

    public String getMonedaOrigen() {
        return monedaOrigen;
    }

    public String getMonedaDestino() {
        return monedaDestino;
    }

    public BigDecimal getTasa() {
        return tasa;
    }

    public BigDecimal getImporte() {
        return importe;
    }

    public BigDecimal getImporteConvertido() {
        return importeConvertido;
    }

    public String getFechaReferencia() {
        return fechaReferencia;
    }
}
