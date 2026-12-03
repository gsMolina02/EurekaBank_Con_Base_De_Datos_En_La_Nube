package ec.edu.monster.mashup.integration;

import java.math.BigDecimal;

/**
 * Tasa de referencia devuelta por Frankfurter: monedaBase, monedaDestino, tasa y fecha.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public record TasaCambio(String monedaBase, String monedaDestino, BigDecimal tasa, String fecha) {
}
