package ec.edu.monster.ws;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.net.URLEncoder;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.Iterator;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

import ec.edu.monster.mashup.MashupException;

/**
 * Cliente del recurso RESTful /webresources/mashup (servidor TG.2.3): pagos QR, establecimientos y agencias.
 * Usa el mismo servidor que el resto de la app (RestApiClient.getBaseUrl()).
 * Solo consume las operaciones existentes; las reglas de negocio las aplica el servidor.
 * Los DTOs JSON se devuelven como Map campo -> texto. Errores: {"mensaje": "..."} con 400/403/404/500.
 *
 * Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public final class MashupApiClient {

    private static final int TIMEOUT_MS = 20000;

    private MashupApiClient() {
    }

    private static String raiz() {
        String core = RestApiClient.getBaseUrl();
        int i = core.lastIndexOf("/coreBancario");
        return (i >= 0 ? core.substring(0, i) : core) + "/mashup/";
    }

    private static String e(String v) {
        try {
            return URLEncoder.encode(v == null ? "" : v, "UTF-8");
        } catch (Exception ex) {
            return "";
        }
    }

    // ------------------------------------------------------------ Cliente

    public static Map<String, String> perfil(String usuario) throws MashupException {
        return objeto(enviar("GET", "perfil/" + e(usuario), null));
    }

    public static List<Map<String, String>> cuentasCliente(String usuario) throws MashupException {
        return lista(enviar("GET", "cuentas/" + e(usuario), null));
    }

    /** Establecimiento del QR; null si el QR no existe, esta inactivo o expiro (404). */
    public static Map<String, String> identificarComercio(String usuario, String token) throws MashupException {
        return objetoONull(() -> enviar("GET", "comercio?usuario=" + e(usuario) + "&token=" + e(token), null));
    }

    /** ResultadoDTO: exito, codigo (OK / DATOS / DUPLICADO / PROHIBIDO / ERROR), mensaje, referencia. */
    public static Map<String, String> procesarPago(String usuario, String cuentaOrigen, String token,
                                                   String importe, String claveIdempotencia) throws MashupException {
        return objeto(enviar("POST", "pagos", cuerpo("usuario", usuario, "cuentaOrigen", cuentaOrigen, "token", token,
                "importe", importe, "claveIdempotencia", claveIdempotencia)));
    }

    public static Map<String, String> comprobante(String usuario, String referencia) throws MashupException {
        return objetoONull(() -> enviar("GET", "pagos/" + e(referencia) + "?usuario=" + e(usuario), null));
    }

    public static List<Map<String, String>> historialPagos(String usuario) throws MashupException {
        return lista(enviar("GET", "pagos?usuario=" + e(usuario), null));
    }

    // ------------------------------------------------------------ Administrador

    public static List<Map<String, String>> listarEstablecimientos(String usuario) throws MashupException {
        return lista(enviar("GET", "admin/establecimientos?usuario=" + e(usuario), null));
    }

    public static Map<String, String> registrarEstablecimiento(String usuario, String nombre, String ruc, String direccion,
                                                               String telefono, String correo, String cuentaReceptora)
            throws MashupException {
        return objeto(enviar("POST", "admin/establecimientos", cuerpo("usuario", usuario, "nombre", nombre, "ruc", ruc,
                "direccion", direccion, "telefono", telefono, "correo", correo, "cuentaReceptora", cuentaReceptora)));
    }

    public static Map<String, String> generarCodigoQR(String usuario, long idEstablecimiento) throws MashupException {
        return objeto(enviar("POST", "admin/establecimientos/" + idEstablecimiento + "/qr", cuerpo("usuario", usuario)));
    }

    public static List<Map<String, String>> listarCodigosQR(String usuario) throws MashupException {
        return lista(enviar("GET", "admin/qr?usuario=" + e(usuario), null));
    }

    /** "EUREKABANK|PAY|token" del QR activo, o null si no esta disponible. */
    public static String contenidoCodigoQR(String usuario, long idQR) throws MashupException {
        Map<String, String> r = objetoONull(() -> enviar("GET", "admin/qr/" + idQR + "?usuario=" + e(usuario), null));
        return r == null || r.get("contenido") == null || r.get("contenido").isEmpty() ? null : r.get("contenido");
    }

    public static List<Map<String, String>> listarPagos(String usuario) throws MashupException {
        return lista(enviar("GET", "admin/pagos?usuario=" + e(usuario), null));
    }

    public static Map<String, String> anularPago(String usuario, String referencia) throws MashupException {
        return objeto(enviar("POST", "admin/pagos/" + e(referencia) + "/anulacion", cuerpo("usuario", usuario)));
    }

    public static List<Map<String, String>> listarAgencias() throws MashupException {
        return lista(enviar("GET", "agencias", null));
    }

    // ------------------------------------------------------------ Transporte HTTP + JSON

    private interface Llamada {
        String ejecutar() throws MashupException;
    }

    private static Map<String, String> objetoONull(Llamada llamada) throws MashupException {
        try {
            return objeto(llamada.ejecutar());
        } catch (MashupException ex) {
            if (ex.getStatus() == 404) {
                return null;
            }
            throw ex;
        }
    }

    private static String cuerpo(String... pares) {
        JSONObject j = new JSONObject();
        try {
            for (int i = 0; i + 1 < pares.length; i += 2) {
                j.put(pares[i], pares[i + 1] == null ? "" : pares[i + 1]);
            }
        } catch (Exception ignored) {
            // claves fijas: no ocurre
        }
        return j.toString();
    }

    private static String enviar(String metodo, String ruta, String json) throws MashupException {
        HttpURLConnection c = null;
        try {
            c = (HttpURLConnection) new URL(raiz() + ruta).openConnection();
            c.setRequestMethod(metodo);
            c.setConnectTimeout(TIMEOUT_MS);
            c.setReadTimeout(TIMEOUT_MS);
            c.setRequestProperty("Accept", "application/json");
            if (json != null) {
                c.setDoOutput(true);
                c.setRequestProperty("Content-Type", "application/json; charset=UTF-8");
                try (OutputStream out = c.getOutputStream()) {
                    out.write(json.getBytes(StandardCharsets.UTF_8));
                }
            }
            int codigo = c.getResponseCode();
            String texto = leer(codigo >= 400 ? c.getErrorStream() : c.getInputStream());
            if (codigo >= 200 && codigo < 300) {
                return texto;
            }
            String mensaje = "No fue posible completar la operación.";
            try {
                String m = new JSONObject(texto).optString("mensaje", "");
                if (!m.isEmpty()) {
                    mensaje = m;
                }
            } catch (Exception ignored) {
                // cuerpo no JSON
            }
            throw new MashupException(codigo, mensaje);
        } catch (MashupException ex) {
            throw ex;
        } catch (Exception ex) {
            throw new MashupException(503, "El servidor de EurekaBank (" + RestApiClient.getActiveHost()
                    + ") no está disponible. Intente nuevamente.");
        } finally {
            if (c != null) {
                c.disconnect();
            }
        }
    }

    private static String leer(InputStream in) throws Exception {
        if (in == null) {
            return "";
        }
        try (InputStream i = in) {
            ByteArrayOutputStream out = new ByteArrayOutputStream();
            byte[] b = new byte[4096];
            int n;
            while ((n = i.read(b)) > 0) {
                out.write(b, 0, n);
            }
            return out.toString(StandardCharsets.UTF_8.name());
        }
    }

    // ------------------------------------------------------------ JSON -> Map

    private static Map<String, String> objeto(String json) throws MashupException {
        if (json == null || json.trim().isEmpty() || "null".equals(json.trim())) {
            return null;
        }
        try {
            return mapa(new JSONObject(json));
        } catch (Exception ex) {
            throw new MashupException(500, "Respuesta JSON no válida del servidor.");
        }
    }

    private static List<Map<String, String>> lista(String json) throws MashupException {
        List<Map<String, String>> lista = new ArrayList<>();
        try {
            JSONArray arr = new JSONArray(json);
            for (int i = 0; i < arr.length(); i++) {
                lista.add(mapa(arr.getJSONObject(i)));
            }
        } catch (Exception ex) {
            throw new MashupException(500, "Respuesta JSON no válida del servidor.");
        }
        return lista;
    }

    private static Map<String, String> mapa(JSONObject j) {
        Map<String, String> m = new LinkedHashMap<>();
        Iterator<String> claves = j.keys();
        while (claves.hasNext()) {
            String k = claves.next();
            m.put(k, j.isNull(k) ? "" : String.valueOf(j.opt(k)).trim());
        }
        return m;
    }
}
