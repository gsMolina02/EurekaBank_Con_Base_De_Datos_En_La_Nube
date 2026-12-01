package com.eurekabank.model;

import java.math.BigDecimal;

/**
 * Representa una tasa de cambio obtenida de un proveedor REST externo.
 */
public class TasaCambio {

    private final String monedaBase;
    private final String monedaDestino;
    private final BigDecimal tasa;
    private final String fecha;

    public TasaCambio(String monedaBase, String monedaDestino, BigDecimal tasa, String fecha) {
        this.monedaBase = monedaBase;
        this.monedaDestino = monedaDestino;
        this.tasa = tasa;
        this.fecha = fecha;
    }

    public String getMonedaBase() {
        return monedaBase;
    }

    public String getMonedaDestino() {
        return monedaDestino;
    }

    public BigDecimal getTasa() {
        return tasa;
    }

    public String getFecha() {
        return fecha;
    }
}
