package ec.edu.monster.ws;

import com.google.gson.Gson;
import com.google.gson.JsonArray;
import com.google.gson.JsonElement;
import com.google.gson.JsonObject;
import com.google.gson.JsonParser;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URI;
import java.net.URLEncoder;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * Cliente del recurso RESTful del MASHUP (/Rest_EurekaBank/webresources/mashup): pagos QR y agencias.
 * Cada objeto JSON se convierte en un mapa campo → texto, que las vistas JSP leen con EL.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public class MashupClient {

    private final String base;
    private final Gson gson = new Gson();

    /** @param baseCoreBancario URL del recurso coreBancario (la misma que usa EurekaController). */
    public MashupClient(String baseCoreBancario) {
        String b = baseCoreBancario.trim();
        while (b.endsWith("/")) {
            b = b.substring(0, b.length() - 1);
        }
        if (b.endsWith("/coreBancario")) {
            b = b.substring(0, b.length() - "/coreBancario".length());
        }
        this.base = b + "/mashup";
    }

    // ------------------------------------------------------------------ Operaciones

    public Map<String, String> perfil(String usuario) {
        return objeto(get("perfil/" + seg(usuario)));
    }

    public List<Map<String, String>> cuentasCliente(String usuario) {
        return lista(get("cuentas/" + seg(usuario)));
    }

    /** @return el establecimiento, o null si el QR no existe, está inactivo o expiró. */
    public Map<String, String> identificarComercio(String usuario, String token) {
        Respuesta r = llamar("GET", "comercio?usuario=" + q(usuario) + "&token=" + q(token), null);
        return r.codigo == 404 ? null : objeto(r.exigirOk());
    }

    public Map<String, String> procesarPago(String usuario, String cuentaOrigen, String token,
                                            String importe, String claveIdempotencia) {
        return resultado(llamar("POST", "pagos", json("usuario", usuario, "cuentaOrigen", cuentaOrigen,
                "token", token, "importe", importe, "claveIdempotencia", claveIdempotencia)));
    }

    /** @return el pago confirmado del cliente, o null si no existe o no le pertenece. */
    public Map<String, String> comprobante(String usuario, String referencia) {
        Respuesta r = llamar("GET", "pagos/" + seg(referencia) + "?usuario=" + q(usuario), null);
        return r.codigo == 404 ? null : objeto(r.exigirOk());
    }

    public List<Map<String, String>> historialPagos(String usuario) {
        return lista(get("pagos?usuario=" + q(usuario)));
    }

    public List<Map<String, String>> listarEstablecimientos(String usuario) {
        return lista(get("admin/establecimientos?usuario=" + q(usuario)));
    }

    public Map<String, String> registrarEstablecimiento(String usuario, String nombre, String ruc, String direccion,
                                                        String telefono, String correo, String cuentaReceptora) {
        return resultado(llamar("POST", "admin/establecimientos", json("usuario", usuario, "nombre", nombre,
                "ruc", ruc, "direccion", direccion, "telefono", telefono, "correo", correo,
                "cuentaReceptora", cuentaReceptora)));
    }

    public Map<String, String> generarCodigoQR(String usuario, long idEstablecimiento) {
        return resultado(llamar("POST", "admin/establecimientos/" + idEstablecimiento + "/qr", json("usuario", usuario)));
    }

    public List<Map<String, String>> listarCodigosQR(String usuario) {
        return lista(get("admin/qr?usuario=" + q(usuario)));
    }

    /** @return "EUREKABANK|PAY|token" del QR activo, o null si no está disponible. */
    public String contenidoCodigoQR(String usuario, long idQR) {
        Respuesta r = llamar("GET", "admin/qr/" + idQR + "?usuario=" + q(usuario), null);
        if (r.codigo == 404) {
            return null;
        }
        return objeto(r.exigirOk()).get("contenido");
    }

    public List<Map<String, String>> listarPagos(String usuario) {
        return lista(get("admin/pagos?usuario=" + q(usuario)));
    }

    public Map<String, String> anularPago(String usuario, String referencia) {
        return resultado(llamar("POST", "admin/pagos/" + seg(referencia) + "/anulacion", json("usuario", usuario)));
    }

    public List<Map<String, String>> listarAgencias() {
        return lista(get("agencias"));
    }

    // ------------------------------------------------------------------ Conversión de la respuesta

    private String get(String ruta) {
        return llamar("GET", ruta, null).exigirOk();
    }

    /** Las operaciones de pago devuelven ResultadoDTO; un 400/403 se convierte en un resultado fallido. */
    private Map<String, String> resultado(Respuesta r) {
        if (r.codigo == 200) {
            return objeto(r.cuerpo);
        }
        Map<String, String> m = new LinkedHashMap<>();
        m.put("exito", "false");
        m.put("codigo", r.codigo == 403 ? "PROHIBIDO" : r.codigo == 400 ? "DATOS" : "ERROR");
        m.put("mensaje", r.mensaje());
        return m;
    }

    private static Map<String, String> objeto(String json) {
        return mapa(JsonParser.parseString(json).getAsJsonObject());
    }

    private static List<Map<String, String>> lista(String json) {
        List<Map<String, String>> lista = new ArrayList<>();
        JsonArray arr = JsonParser.parseString(json).getAsJsonArray();
        for (JsonElement e : arr) {
            lista.add(mapa(e.getAsJsonObject()));
        }
        return lista;
    }

    private static Map<String, String> mapa(JsonObject o) {
        Map<String, String> m = new LinkedHashMap<>();
        for (Map.Entry<String, JsonElement> e : o.entrySet()) {
            JsonElement v = e.getValue();
            m.put(e.getKey(), v.isJsonNull() ? "" : v.isJsonPrimitive() ? v.getAsString() : v.toString());
        }
        return m;
    }

    private String json(String... pares) {
        JsonObject o = new JsonObject();
        for (int i = 0; i + 1 < pares.length; i += 2) {
            o.addProperty(pares[i], pares[i + 1]);
        }
        return gson.toJson(o);
    }

    private static String q(String s) {
        return URLEncoder.encode(s == null ? "" : s, StandardCharsets.UTF_8);
    }

    private static String seg(String s) {
        return q(s).replace("+", "%20");
    }

    // ------------------------------------------------------------------ Transporte HTTP

    private Respuesta llamar(String metodo, String ruta, String cuerpo) {
        HttpURLConnection conn = null;
        try {
            conn = (HttpURLConnection) URI.create(base + "/" + ruta).toURL().openConnection();
            conn.setRequestMethod(metodo);
            conn.setConnectTimeout(10000);
            conn.setReadTimeout(60000);
            conn.setRequestProperty("Accept", "application/json");
            if (cuerpo != null) {
                conn.setDoOutput(true);
                conn.setRequestProperty("Content-Type", "application/json; charset=UTF-8");
                try (OutputStream os = conn.getOutputStream()) {
                    os.write(cuerpo.getBytes(StandardCharsets.UTF_8));
                }
            }
            int codigo = conn.getResponseCode();
            InputStream is = codigo >= 400 ? conn.getErrorStream() : conn.getInputStream();
            return new Respuesta(codigo, leer(is));
        } catch (IOException e) {
            throw new ServicioException("No se pudo conectar con el servicio REST del MASHUP.", e);
        } finally {
            if (conn != null) {
                conn.disconnect();
            }
        }
    }

    private static String leer(InputStream is) throws IOException {
        if (is == null) {
            return "";
        }
        try (InputStream in = is; ByteArrayOutputStream out = new ByteArrayOutputStream()) {
            in.transferTo(out);
            return out.toString(StandardCharsets.UTF_8);
        }
    }

    private static final class Respuesta {
        final int codigo;
        final String cuerpo;

        Respuesta(int codigo, String cuerpo) {
            this.codigo = codigo;
            this.cuerpo = cuerpo;
        }

        String exigirOk() {
            if (codigo != 200) {
                throw new ServicioException("El servicio REST del MASHUP respondió HTTP " + codigo + ": " + mensaje(), null);
            }
            return cuerpo;
        }

        String mensaje() {
            try {
                JsonObject o = JsonParser.parseString(cuerpo).getAsJsonObject();
                if (o.has("mensaje")) {
                    return o.get("mensaje").getAsString();
                }
            } catch (RuntimeException ignored) {
                // cuerpo que no es JSON (por ejemplo, una página de error del servidor)
            }
            return "Error del servicio (HTTP " + codigo + ")";
        }
    }

    /** Error de comunicación o respuesta inesperada del servicio REST. */
    public static class ServicioException extends RuntimeException {
        private static final long serialVersionUID = 1L;

        public ServicioException(String message, Throwable cause) {
            super(message, cause);
        }
    }
}
