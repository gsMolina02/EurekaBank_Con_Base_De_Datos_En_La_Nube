package ec.edu.monster.mashup.integration;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.time.Duration;

/**
 * Cliente del servicio REST externo Frankfurter (tasas de cambio de referencia, sin clave API).
 * GET https://api.frankfurter.dev/v2/rate/{origen}/{destino} → {"date","base","quote","rate"}
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public class FrankfurterClient {

    public static final String URL_BASE = "https://api.frankfurter.dev/v2/rate/";

    private final HttpClient client;
    private final ObjectMapper mapper;

    public FrankfurterClient() {
        this.client = HttpClient.newBuilder()
                .connectTimeout(Duration.ofSeconds(10))
                .build();
        this.mapper = new ObjectMapper();
    }

    /**
     * @throws IllegalArgumentException la API no admite alguna de las monedas (HTTP 4xx)
     * @throws ServicioExternoException el servicio externo no está disponible o respondió algo inesperado
     */
    public TasaCambio obtenerTasa(String origen, String destino) {
        String url = URL_BASE + origen + "/" + destino;
        HttpResponse<String> response;
        try {
            HttpRequest request = HttpRequest.newBuilder()
                    .uri(URI.create(url))
                    .timeout(Duration.ofSeconds(15))
                    .header("Accept", "application/json")
                    .GET()
                    .build();
            response = client.send(request, HttpResponse.BodyHandlers.ofString());
        } catch (InterruptedException e) {
            Thread.currentThread().interrupt();
            throw new ServicioExternoException("No se pudo consultar la tasa de cambio", e);
        } catch (Exception e) {
            throw new ServicioExternoException("No se pudo consultar la tasa de cambio", e);
        }
        if (response.statusCode() >= 400 && response.statusCode() < 500) {
            throw new IllegalArgumentException("Moneda no admitida por el servicio de tasas: " + origen + "/" + destino);
        }
        if (response.statusCode() != 200) {
            throw new ServicioExternoException("Error en el servicio externo: " + response.statusCode(), null);
        }
        try {
            JsonNode json = mapper.readTree(response.body());
            JsonNode rate = json.get("rate");
            if (rate == null || !rate.isNumber()) {
                throw new ServicioExternoException("Respuesta sin tasa de cambio", null);
            }
            return new TasaCambio(json.path("base").asText(origen), json.path("quote").asText(destino),
                    rate.decimalValue(), json.path("date").asText(""));
        } catch (ServicioExternoException e) {
            throw e;
        } catch (Exception e) {
            throw new ServicioExternoException("Respuesta no válida del servicio de tasas", e);
        }
    }

    /** El servicio externo no respondió o respondió con un error (API05 / INT03). */
    public static class ServicioExternoException extends RuntimeException {
        private static final long serialVersionUID = 1L;

        public ServicioExternoException(String message, Throwable cause) {
            super(message, cause);
        }
    }
}
