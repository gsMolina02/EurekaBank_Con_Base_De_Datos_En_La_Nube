package ec.edu.monster.ws;

import java.text.SimpleDateFormat;
import java.util.ArrayList;
import java.util.Date;
import java.util.List;
import java.util.Locale;

import org.ksoap2.SoapEnvelope;
import org.ksoap2.SoapFault;
import org.ksoap2.serialization.SoapObject;
import org.ksoap2.serialization.SoapSerializationEnvelope;
import org.ksoap2.transport.HttpTransportSE;

import ec.edu.monster.modelo.CuentaItem;
import ec.edu.monster.modelo.Movimiento;

/**
 * Cliente SOAP (ksoap2) del servicio WSEurekaBank para Android (EurekaBank Grupo 08).
 * Clase en Java puro (sin dependencias de Android) para poder probarla también en la JVM.
 * Soporta IP local (Wi-Fi / adb reverse) o URL https del túnel Cloudflare.
 */
public class SoapApiClient {

    public static final String NAMESPACE = "http://ws.monster.edu.ec/";
    public static final String RUTA_SERVICIO = "/WS_EurekaBank_SOAP/WSEurekaBank";
    private static final String EMPLEADO = "0001";
    private static final int TIMEOUT_MS = 8000;

    /** Host activo (lo actualiza CONFIGURAR_IP_CLIENTES.ps1 y la pantalla "Configurar Servidor"). */
    private static volatile String activeHost = "10.40.46.197:8080";

    /** Candidatos para conmutación automática si el host activo no responde. */
    private static final String[] CANDIDATES = {
        "127.0.0.1:8080",
        "10.0.2.2:8080"
    };

    /** Último mensaje devuelto por el servidor (para mostrarlo en pantalla). */
    private static volatile String ultimoMensaje = "";

    public static void setServerHost(String host) {
        if (host != null && !host.trim().isEmpty()) {
            activeHost = host.trim();
        }
    }

    public static String getActiveHost() {
        return activeHost;
    }

    public static String getUltimoMensaje() {
        return ultimoMensaje;
    }

    /** Convierte "ip", "ip:puerto" o "https://dominio" en la URL del endpoint SOAP. */
    public static String buildUrl(String host) {
        if (host == null || host.trim().isEmpty()) {
            host = "127.0.0.1:8080";
        }
        String h = host.trim();
        while (h.endsWith("/")) {
            h = h.substring(0, h.length() - 1);
        }
        if (h.endsWith("?wsdl")) {
            h = h.substring(0, h.length() - 5);
        }
        if (h.contains("/WS_EurekaBank_SOAP")) {
            h = h.substring(0, h.indexOf("/WS_EurekaBank_SOAP"));
        }
        if (!h.startsWith("http://") && !h.startsWith("https://")) {
            String sinPuerto = h.contains(":") ? h : h + ":8080";
            h = (h.contains("trycloudflare.com") ? "https://" + h : "http://" + sinPuerto);
        }
        return h + RUTA_SERVICIO;
    }

    /** Prueba que el servicio responda en el host indicado (operación listarCuentas). */
    public static boolean testConnection(String host) {
        try {
            llamar(buildUrl(host), "listarCuentas");
            return true;
        } catch (Exception e) {
            return false;
        }
    }

    // ------------------------------------------------------------ Operaciones

    public static boolean validarIngreso(String usuario, String clave) {
        try {
            SoapObject r = llamarConFailover("validarIngreso", "usuario", usuario, "clave", clave);
            boolean ok = r.getPropertyCount() > 0 && "true".equalsIgnoreCase(r.getPropertyAsString(0));
            ultimoMensaje = ok ? "" : "Usuario o contraseña incorrectos";
            return ok;
        } catch (Exception e) {
            ultimoMensaje = "No se pudo conectar con el servidor SOAP (" + activeHost + "): " + e.getMessage();
            return false;
        }
    }

    public static List<CuentaItem> listarCuentas() {
        List<CuentaItem> lista = new ArrayList<>();
        try {
            SoapObject r = llamarConFailover("listarCuentas");
            for (int i = 0; i < r.getPropertyCount(); i++) {
                Object p = r.getProperty(i);
                if (p instanceof SoapObject) {
                    SoapObject c = (SoapObject) p;
                    lista.add(new CuentaItem(texto(c, "cuenta"), texto(c, "cliente"),
                            numero(c, "saldo"), texto(c, "moneda")));
                }
            }
        } catch (Exception e) {
            ultimoMensaje = "Error al listar cuentas: " + e.getMessage();
        }
        return lista;
    }

    public static List<Movimiento> traerMovimientos(String cuenta) {
        List<Movimiento> lista = new ArrayList<>();
        try {
            SoapObject r = llamarConFailover("leerMovimientos", "cuenta", cuenta);
            for (int i = 0; i < r.getPropertyCount(); i++) {
                Object p = r.getProperty(i);
                if (p instanceof SoapObject) {
                    SoapObject o = (SoapObject) p;
                    Movimiento m = new Movimiento();
                    m.setCuenta(texto(o, "cuenta").isEmpty() ? cuenta : texto(o, "cuenta"));
                    m.setNromov((int) numero(o, "nromov"));
                    m.setFecha(fecha(texto(o, "fecha")));
                    m.setTipo(texto(o, "tipo"));
                    m.setAccion(texto(o, "accion"));
                    m.setImporte(numero(o, "importe"));
                    lista.add(m);
                }
            }
        } catch (Exception e) {
            ultimoMensaje = "Error al traer movimientos: " + e.getMessage();
        }
        return lista;
    }

    public static boolean registrarDeposito(String cuenta, double importe) {
        return operacion("registrarDeposito", "cuenta", cuenta, "importe", monto(importe), "codEmp", EMPLEADO);
    }

    public static boolean registrarRetiro(String cuenta, double importe) {
        return operacion("registrarRetiro", "cuenta", cuenta, "importe", monto(importe), "codEmp", EMPLEADO);
    }

    public static boolean registrarTransferencia(String cuentaOrigen, String cuentaDestino, double importe) {
        return operacion("registrarTransferencia", "cuentaOrigen", cuentaOrigen, "cuentaDestino", cuentaDestino,
                "importe", monto(importe), "codEmp", EMPLEADO);
    }

    /** Ejecuta una operación que devuelve OperationResult y guarda su mensaje. */
    private static boolean operacion(String op, String... params) {
        try {
            SoapObject r = llamarConFailover(op, params);
            Object p = r.getPropertyCount() > 0 ? r.getProperty(0) : null;
            if (!(p instanceof SoapObject)) {
                ultimoMensaje = "Respuesta vacía del servidor.";
                return false;
            }
            SoapObject res = (SoapObject) p;
            boolean ok = "true".equalsIgnoreCase(texto(res, "success"));
            ultimoMensaje = texto(res, "message");
            return ok;
        } catch (Exception e) {
            ultimoMensaje = "No se pudo completar la operación: " + e.getMessage();
            return false;
        }
    }

    // ------------------------------------------------------------ Transporte

    private static SoapObject llamarConFailover(String op, String... params) throws Exception {
        try {
            return llamar(buildUrl(activeHost), op, params);
        } catch (SoapFault f) {
            throw new Exception(f.faultstring, f);
        } catch (Exception e1) {
            for (String candidato : CANDIDATES) {
                if (candidato.equals(activeHost)) {
                    continue;
                }
                try {
                    SoapObject r = llamar(buildUrl(candidato), op, params);
                    activeHost = candidato;
                    return r;
                } catch (Exception ignored) {
                    // se prueba el siguiente candidato
                }
            }
            throw e1;
        }
    }

    /** Llamada SOAP 1.1 document/literal; params = nombre1, valor1, nombre2, valor2... */
    private static SoapObject llamar(String url, String op, String... params) throws Exception {
        SoapObject request = new SoapObject(NAMESPACE, op);
        for (int i = 0; i + 1 < params.length; i += 2) {
            request.addProperty(params[i], params[i + 1] == null ? "" : params[i + 1]);
        }
        SoapSerializationEnvelope envelope = new SoapSerializationEnvelope(SoapEnvelope.VER11);
        envelope.dotNet = false;
        envelope.implicitTypes = true;
        envelope.setAddAdornments(false);
        envelope.setOutputSoapObject(request);

        HttpTransportSE transporte = new HttpTransportSE(url, TIMEOUT_MS);
        transporte.call("", envelope);

        if (envelope.bodyIn instanceof SoapFault) {
            throw (SoapFault) envelope.bodyIn;
        }
        if (!(envelope.bodyIn instanceof SoapObject)) {
            throw new Exception("Respuesta SOAP no válida");
        }
        return (SoapObject) envelope.bodyIn;
    }

    // ------------------------------------------------------------ Utilidades

    private static String texto(SoapObject o, String campo) {
        if (!o.hasProperty(campo)) {
            return "";
        }
        Object v = o.getProperty(campo);
        return v == null ? "" : v.toString().trim();
    }

    private static double numero(SoapObject o, String campo) {
        try {
            return Double.parseDouble(texto(o, campo));
        } catch (NumberFormatException e) {
            return 0;
        }
    }

    private static String monto(double importe) {
        return String.format(Locale.US, "%.2f", importe);
    }

    /** xs:dateTime (2026-12-02T21:16:00-05:00) a Date con la hora local del servidor. */
    private static Date fecha(String s) {
        if (s == null || s.length() < 10) {
            return new Date();
        }
        try {
            if (s.length() >= 19) {
                return new SimpleDateFormat("yyyy-MM-dd'T'HH:mm:ss", Locale.US).parse(s.substring(0, 19));
            }
            return new SimpleDateFormat("yyyy-MM-dd", Locale.US).parse(s.substring(0, 10));
        } catch (Exception e) {
            return new Date();
        }
    }
}
