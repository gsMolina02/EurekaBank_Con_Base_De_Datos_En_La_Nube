package com.eurekabank.integration;

import com.eurekabank.model.TasaCambio;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import java.math.BigDecimal;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.time.Duration;
import java.time.Instant;
import java.util.Locale;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;

/**
 * Cliente HTTP REST que consume la API externa Frankfurter (https://api.frankfurter.dev).
 * Incluye timeouts configurados y caché temporal en memoria para mejorar rendimiento.
 */
public class FrankfurterClient implements ExchangeRateProvider {

    private static final String BASE_URL = "https://api.frankfurter.dev/v2/rate/";
    private static final Duration CACHE_TTL = Duration.ofMinutes(5);

    private record CacheEntry(TasaCambio tasa, Instant expiracion) {}

    private static final Map<String, CacheEntry> CACHE = new ConcurrentHashMap<>();

    private final HttpClient client;
    private final ObjectMapper mapper;

    public FrankfurterClient() {
        this.client = HttpClient.newBuilder()
            .connectTimeout(Duration.ofSeconds(10))
            .build();
        this.mapper = new ObjectMapper();
    }

    @Override
    public BigDecimal obtenerTasa(String origen, String destino) {
        return obtenerTasaConFecha(origen, destino).getTasa();
    }

    @Override
    public TasaCambio obtenerTasaConFecha(String origen, String destino) {
        String base = origen.toUpperCase(Locale.ROOT);
        String quote = destino.toUpperCase(Locale.ROOT);
        String cacheKey = base + "_" + quote;

        CacheEntry cached = CACHE.get(cacheKey);
        if (cached != null && Instant.now().isBefore(cached.expiracion())) {
            return cached.tasa();
        }

        String url = BASE_URL + base.toLowerCase(Locale.ROOT) + "/" + quote.toLowerCase(Locale.ROOT);
        try {
            HttpRequest request = HttpRequest.newBuilder()
                .uri(URI.create(url))
                .timeout(Duration.ofSeconds(15))
                .header("Accept", "application/json")
                .GET()
                .build();

            HttpResponse<String> response = client.send(
                request,
                HttpResponse.BodyHandlers.ofString()
            );

            if (response.statusCode() == 404 || response.statusCode() == 422 || response.statusCode() == 400) {
                throw new IllegalArgumentException(
                    "Moneda no admitida por el servicio externo (" + base + " -> " + quote + ")"
                );
            }
            if (response.statusCode() != 200) {
                throw new RuntimeException(
                    "Error en el servicio externo Frankfurter: HTTP " + response.statusCode()
                );
            }

            JsonNode json = mapper.readTree(response.body());
            JsonNode rateNode = json.get("rate");
            if (rateNode == null || !rateNode.isNumber()) {
                throw new RuntimeException("Respuesta inválida de Frankfurter API");
            }

            BigDecimal rate = rateNode.decimalValue();
            String fecha = json.hasNonNull("date") ? json.get("date").asText() : "N/D";
            TasaCambio tasaCambio = new TasaCambio(base, quote, rate, fecha);
            CACHE.put(cacheKey, new CacheEntry(tasaCambio, Instant.now().plus(CACHE_TTL)));
            return tasaCambio;
        } catch (IllegalArgumentException e) {
            throw e;
        } catch (Exception e) {
            throw new RuntimeException("No se pudo consultar la tasa de cambio externa", e);
        }
    }
}
