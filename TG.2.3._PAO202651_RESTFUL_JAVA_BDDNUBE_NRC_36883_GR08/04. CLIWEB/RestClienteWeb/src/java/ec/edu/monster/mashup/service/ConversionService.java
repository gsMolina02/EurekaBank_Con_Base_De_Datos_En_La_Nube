package ec.edu.monster.mashup.service;

import ec.edu.monster.mashup.integration.FrankfurterClient;
import ec.edu.monster.mashup.integration.TasaCambio;
import java.math.BigDecimal;
import java.math.RoundingMode;

/**
 * Convierte importes con la tasa de referencia obtenida de Frankfurter. Los cálculos se hacen en Java
 * con BigDecimal (no con double) para no perder precisión.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public class ConversionService {

    private final FrankfurterClient api = new FrankfurterClient();

    /** Resultado de una conversión: importe, tasa aplicada, resultado y fecha de referencia de la tasa. */
    public static final class Conversion {
        private final BigDecimal importe;
        private final String origen;
        private final String destino;
        private final BigDecimal tasa;
        private final BigDecimal resultado;
        private final String fecha;

        public Conversion(BigDecimal importe, String origen, String destino,
                          BigDecimal tasa, BigDecimal resultado, String fecha) {
            this.importe = importe;
            this.origen = origen;
            this.destino = destino;
            this.tasa = tasa;
            this.resultado = resultado;
            this.fecha = fecha;
        }

        public BigDecimal getImporte() { return importe; }
        public String getOrigen() { return origen; }
        public String getDestino() { return destino; }
        public BigDecimal getTasa() { return tasa; }
        public BigDecimal getResultado() { return resultado; }
        /** Fecha de referencia publicada por Frankfurter (null si las monedas son iguales). */
        public String getFecha() { return fecha; }
    }

    public Conversion convertir(BigDecimal importe, String origen, String destino) {
        if (importe == null || importe.compareTo(BigDecimal.ZERO) < 0) {
            throw new IllegalArgumentException("Importe inválido");
        }
        if (origen == null || destino == null
                || !origen.matches("[A-Z]{3}") || !destino.matches("[A-Z]{3}")) {
            throw new IllegalArgumentException("Código de moneda inválido");
        }
        if (origen.equals(destino)) {
            BigDecimal mismo = importe.setScale(2, RoundingMode.HALF_UP);
            return new Conversion(importe, origen, destino, BigDecimal.ONE, mismo, null);
        }
        TasaCambio tasa = api.obtenerTasa(origen, destino);
        BigDecimal resultado = importe.multiply(tasa.tasa()).setScale(2, RoundingMode.HALF_UP);
        return new Conversion(importe, origen, destino, tasa.tasa(), resultado, tasa.fecha());
    }
}
