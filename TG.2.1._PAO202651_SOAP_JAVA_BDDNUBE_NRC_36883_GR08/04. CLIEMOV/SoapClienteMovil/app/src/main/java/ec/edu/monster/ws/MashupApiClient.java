package ec.edu.monster.ws;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

import org.ksoap2.SoapEnvelope;
import org.ksoap2.SoapFault;
import org.ksoap2.serialization.PropertyInfo;
import org.ksoap2.serialization.SoapObject;
import org.ksoap2.serialization.SoapSerializationEnvelope;
import org.ksoap2.transport.HttpTransportSE;

import ec.edu.monster.mashup.MashupException;

/**
 * Cliente ksoap2 del servicio SOAP WSMashup (servidor TG.2.1): pagos QR, establecimientos y agencias.
 * Usa el mismo servidor que el resto de la app (SoapApiClient.getActiveHost()).
 * Solo consume las operaciones existentes; las reglas de negocio las aplica el servidor.
 * Los DTOs se devuelven como Map campo -> texto (igual que el cliente web JSP).
 *
 * Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public final class MashupApiClient {

    public static final String RUTA_MASHUP = "/WS_EurekaBank_SOAP/WSMashup";
    private static final int TIMEOUT_MS = 20000;

    private MashupApiClient() {
    }

    private static String url() {
        String core = SoapApiClient.buildUrl(SoapApiClient.getActiveHost());
        return core.substring(0, core.length() - SoapApiClient.RUTA_SERVICIO.length()) + RUTA_MASHUP;
    }

    // ------------------------------------------------------------ Cliente

    public static Map<String, String> perfil(String usuario) throws MashupException {
        return objeto(llamar("perfil", "usuario", usuario));
    }

    public static List<Map<String, String>> cuentasCliente(String usuario) throws MashupException {
        return lista(llamar("cuentasCliente", "usuario", usuario));
    }

    /** Establecimiento del QR; null si el QR no existe, está inactivo o expiró. */
    public static Map<String, String> identificarComercio(String usuario, String token) throws MashupException {
        return objeto(llamar("identificarComercio", "usuario", usuario, "token", token));
    }

    /** ResultadoDTO: exito, codigo (OK / DATOS / DUPLICADO / PROHIBIDO / ERROR), mensaje, referencia. */
    public static Map<String, String> procesarPago(String usuario, String cuentaOrigen, String token,
                                                   String importe, String claveIdempotencia) throws MashupException {
        return objeto(llamar("procesarPago", "usuario", usuario, "cuentaOrigen", cuentaOrigen, "token", token,
                "importe", importe, "claveIdempotencia", claveIdempotencia));
    }

    public static Map<String, String> comprobante(String usuario, String referencia) throws MashupException {
        return objeto(llamar("comprobante", "usuario", usuario, "referencia", referencia));
    }

    public static List<Map<String, String>> historialPagos(String usuario) throws MashupException {
        return lista(llamar("historialPagos", "usuario", usuario));
    }

    // ------------------------------------------------------------ Administrador

    public static List<Map<String, String>> listarEstablecimientos(String usuario) throws MashupException {
        return lista(llamar("listarEstablecimientos", "usuario", usuario));
    }

    public static Map<String, String> registrarEstablecimiento(String usuario, String nombre, String ruc, String direccion,
                                                               String telefono, String correo, String cuentaReceptora)
            throws MashupException {
        return objeto(llamar("registrarEstablecimiento", "usuario", usuario, "nombre", nombre, "ruc", ruc,
                "direccion", direccion, "telefono", telefono, "correo", correo, "cuentaReceptora", cuentaReceptora));
    }

    public static Map<String, String> generarCodigoQR(String usuario, long idEstablecimiento) throws MashupException {
        return objeto(llamar("generarCodigoQR", "usuario", usuario, "idEstablecimiento", String.valueOf(idEstablecimiento)));
    }

    public static List<Map<String, String>> listarCodigosQR(String usuario) throws MashupException {
        return lista(llamar("listarCodigosQR", "usuario", usuario));
    }

    /** "EUREKABANK|PAY|token" del QR activo, o null si no esta disponible. */
    public static String contenidoCodigoQR(String usuario, long idQR) throws MashupException {
        SoapObject r = llamar("contenidoCodigoQR", "usuario", usuario, "idQR", String.valueOf(idQR));
        if (r.getPropertyCount() == 0 || r.getProperty(0) == null) {
            return null;
        }
        String v = r.getProperty(0).toString().trim();
        return v.isEmpty() || "anyType{}".equals(v) ? null : v;
    }

    public static List<Map<String, String>> listarPagos(String usuario) throws MashupException {
        return lista(llamar("listarPagos", "usuario", usuario));
    }

    public static Map<String, String> anularPago(String usuario, String referencia) throws MashupException {
        return objeto(llamar("anularPago", "usuario", usuario, "referencia", referencia));
    }

    public static List<Map<String, String>> listarAgencias() throws MashupException {
        return lista(llamar("listarAgencias"));
    }

    // ------------------------------------------------------------ Transporte SOAP 1.1 (document/literal)

    private static SoapObject llamar(String op, String... params) throws MashupException {
        SoapObject request = new SoapObject(SoapApiClient.NAMESPACE, op);
        for (int i = 0; i + 1 < params.length; i += 2) {
            request.addProperty(params[i], params[i + 1] == null ? "" : params[i + 1]);
        }
        SoapSerializationEnvelope envelope = new SoapSerializationEnvelope(SoapEnvelope.VER11);
        envelope.dotNet = false;
        envelope.implicitTypes = true;
        envelope.setAddAdornments(false);
        envelope.setOutputSoapObject(request);
        try {
            new HttpTransportSE(url(), TIMEOUT_MS).call("", envelope);
        } catch (SoapFault f) {
            throw new MashupException(400, limpiar(f.faultstring));
        } catch (Exception e) {
            throw new MashupException(503, "El servidor de EurekaBank (" + SoapApiClient.getActiveHost()
                    + ") no está disponible. Intente nuevamente.");
        }
        if (envelope.bodyIn instanceof SoapFault) {
            SoapFault f = (SoapFault) envelope.bodyIn;
            throw new MashupException(400, limpiar(f.faultstring));
        }
        if (!(envelope.bodyIn instanceof SoapObject)) {
            throw new MashupException(500, "Respuesta SOAP no válida del servicio WSMashup.");
        }
        return (SoapObject) envelope.bodyIn;
    }

    private static String limpiar(String mensaje) {
        if (mensaje == null || mensaje.trim().isEmpty()) {
            return "No fue posible completar la operación.";
        }
        String m = mensaje.trim();
        int i = m.indexOf("Exception: ");
        return i >= 0 ? m.substring(i + 11) : m;
    }

    // ------------------------------------------------------------ SoapObject -> Map

    /** Respuesta con un solo objeto ("return"); null si el servidor devolvio null. */
    private static Map<String, String> objeto(SoapObject respuesta) {
        for (int i = 0; i < respuesta.getPropertyCount(); i++) {
            Object p = respuesta.getProperty(i);
            if (p instanceof SoapObject) {
                return mapa((SoapObject) p);
            }
        }
        return null;
    }

    /** Respuesta con varios "return" (List del servidor). */
    private static List<Map<String, String>> lista(SoapObject respuesta) {
        List<Map<String, String>> lista = new ArrayList<>();
        for (int i = 0; i < respuesta.getPropertyCount(); i++) {
            Object p = respuesta.getProperty(i);
            if (p instanceof SoapObject) {
                lista.add(mapa((SoapObject) p));
            }
        }
        return lista;
    }

    private static Map<String, String> mapa(SoapObject o) {
        Map<String, String> m = new LinkedHashMap<>();
        for (int i = 0; i < o.getPropertyCount(); i++) {
            PropertyInfo info = new PropertyInfo();
            o.getPropertyInfo(i, info);
            Object v = o.getProperty(i);
            String texto = v == null ? "" : v.toString();
            if ("anyType{}".equals(texto)) {
                texto = "";
            }
            m.put(info.getName(), texto.trim());
        }
        return m;
    }
}
