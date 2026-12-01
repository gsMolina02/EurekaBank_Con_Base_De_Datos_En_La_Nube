package com.eurekabank.integration;

import com.eurekabank.model.TasaCambio;
import java.math.BigDecimal;

/**
 * Interfaz de proveedor de tasas de cambio (aplica polimorfismo POO para permitir
 * sustituir o añadir proveedores externos sin modificar la lógica de negocio).
 */
public interface ExchangeRateProvider {

    BigDecimal obtenerTasa(String origen, String destino);

    TasaCambio obtenerTasaConFecha(String origen, String destino);
}
