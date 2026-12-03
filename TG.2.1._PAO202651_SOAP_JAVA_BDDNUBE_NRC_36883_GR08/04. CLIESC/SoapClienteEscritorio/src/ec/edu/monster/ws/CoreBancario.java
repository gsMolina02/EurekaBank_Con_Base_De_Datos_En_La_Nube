package ec.edu.monster.ws;

import ec.edu.monster.modelo.CuentaDTO;
import ec.edu.monster.modelo.Movimiento;
import ec.edu.monster.modelo.OperationResult;
import java.io.ByteArrayInputStream;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URI;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.Date;
import java.util.List;
import java.util.Locale;
import javax.xml.datatype.DatatypeFactory;
import javax.xml.parsers.DocumentBuilder;
import javax.xml.parsers.DocumentBuilderFactory;
import org.w3c.dom.Document;
import org.w3c.dom.Element;
import org.w3c.dom.Node;
import org.w3c.dom.NodeList;

/**
 * Cliente SOAP 1.1 del servicio web WSEurekaBank (JAX-WS en Payara Server 7).
 * Arma el sobre SOAP, lo envía por HTTP POST y lee la respuesta con DOM, sin dependencias externas.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public class CoreBancario {

    public static final String NAMESPACE = "http://ws.monster.edu.ec/";
    private static final String SOAP_ENV = "http://schemas.xmlsoap.org/soap/envelope/";
    private static final int TIMEOUT_CONEXION = 10000;
    private static final int TIMEOUT_LECTURA = 60000;

    private final String endpoint;

    public CoreBancario() {
        this(ServidorConfig.obtenerEndpoint());
    }

    public CoreBancario(String endpoint) {
        this.endpoint = ServidorConfig.normalizar(endpoint);
    }

    public String getEndpoint() {
        return endpoint;
    }

    // ------------------------------------------------------------------ Operaciones del servicio

    public boolean validarIngreso(String usuario, String clave) {
        Element r = llamar("validarIngreso", "usuario", usuario, "clave", clave);
        return Boolean.parseBoolean(texto(primerHijo(r, "return")));
    }

    public List<CuentaDTO> getCuentas() {
        Element r = llamar("listarCuentas");
        List<CuentaDTO> lista = new ArrayList<>();
        for (Element e : hijos(r, "return")) {
            lista.add(leerCuenta(e));
        }
        return lista;
    }

    /** Devuelve la cuenta o null si no existe. */
    public CuentaDTO getCuenta(String cuenta) {
        Element r = llamar("obtenerCuenta", "cuenta", cuenta);
        Element e = primerHijo(r, "return");
        return e == null ? null : leerCuenta(e);
    }

    public List<Movimiento> getMovimientos(String cuenta) {
        Element r = llamar("leerMovimientos", "cuenta", cuenta);
        List<Movimiento> lista = new ArrayList<>();
        for (Element e : hijos(r, "return")) {
            Movimiento m = new Movimiento();
            m.setCuenta(texto(primerHijo(e, "cuenta")));
            m.setNromov(entero(texto(primerHijo(e, "nromov"))));
            m.setFecha(fecha(texto(primerHijo(e, "fecha"))));
            m.setTipo(texto(primerHijo(e, "tipo")));
            m.setAccion(texto(primerHijo(e, "accion")));
            m.setImporte(decimal(texto(primerHijo(e, "importe"))));
            lista.add(m);
        }
        return lista;
    }

    public OperationResult ejecutarDeposito(String cuenta, double importe) {
        return operacion("registrarDeposito", "cuenta", cuenta, "importe", numero(importe), "codEmp", "0001");
    }

    public OperationResult ejecutarRetiro(String cuenta, double importe) {
        return operacion("registrarRetiro", "cuenta", cuenta, "importe", numero(importe), "codEmp", "0001");
    }

    public OperationResult ejecutarTransferencia(String cuentaOrigen, String cuentaDestino, double importe) {
        return operacion("registrarTransferencia", "cuentaOrigen", cuentaOrigen, "cuentaDestino", cuentaDestino,
                "importe", numero(importe), "codEmp", "0001");
    }

    private OperationResult operacion(String metodo, String... parametros) {
        try {
            Element e = primerHijo(llamar(metodo, parametros), "return");
            if (e == null) {
                return error("Respuesta vacía del servidor SOAP.");
            }
            OperationResult r = new OperationResult();
            r.setSuccess(Boolean.parseBoolean(texto(primerHijo(e, "success"))));
            r.setMessage(texto(primerHijo(e, "message")));
            r.setTipoOperacion(texto(primerHijo(e, "tipoOperacion")));
            r.setCuenta(texto(primerHijo(e, "cuenta")));
            r.setCuentaDestino(texto(primerHijo(e, "cuentaDestino")));
            r.setImporte(decimal(texto(primerHijo(e, "importe"))));
            r.setNuevoSaldo(decimal(texto(primerHijo(e, "nuevoSaldo"))));
            r.setNromov(entero(texto(primerHijo(e, "nromov"))));
            r.setTitular(texto(primerHijo(e, "titular")));
            return r;
        } catch (RuntimeException ex) {
            return error(ex.getMessage());
        }
    }

    private static OperationResult error(String mensaje) {
        OperationResult r = new OperationResult();
        r.setSuccess(false);
        r.setMessage(mensaje);
        return r;
    }

    private CuentaDTO leerCuenta(Element e) {
        CuentaDTO c = new CuentaDTO();
        c.setCuenta(texto(primerHijo(e, "cuenta")));
        c.setCliente(texto(primerHijo(e, "cliente")));
        c.setSaldo(decimal(texto(primerHijo(e, "saldo"))));
        c.setMoneda(texto(primerHijo(e, "moneda")));
        c.setEstado(texto(primerHijo(e, "estado")));
        c.setContMov(entero(texto(primerHijo(e, "contMov"))));
        return c;
    }

    // ------------------------------------------------------------------ Transporte SOAP

    /**
     * Invoca una operación y devuelve el elemento {operacion}Response del cuerpo SOAP.
     * Lanza SoapException con el faultstring si el servidor responde un SOAP Fault, o con un mensaje
     * claro si no hay conexión.
     */
    private Element llamar(String operacion, String... parametros) {
        StringBuilder sb = new StringBuilder();
        sb.append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>")
          .append("<soapenv:Envelope xmlns:soapenv=\"").append(SOAP_ENV).append("\" xmlns:ws=\"").append(NAMESPACE).append("\">")
          .append("<soapenv:Header/><soapenv:Body><ws:").append(operacion).append(">");
        for (int i = 0; i + 1 < parametros.length; i += 2) {
            if (parametros[i + 1] != null) {
                sb.append('<').append(parametros[i]).append('>')
                  .append(escapar(parametros[i + 1]))
                  .append("</").append(parametros[i]).append('>');
            }
        }
        sb.append("</ws:").append(operacion).append("></soapenv:Body></soapenv:Envelope>");

        HttpURLConnection conn = null;
        try {
            conn = (HttpURLConnection) URI.create(endpoint).toURL().openConnection();
            conn.setRequestMethod("POST");
            conn.setConnectTimeout(TIMEOUT_CONEXION);
            conn.setReadTimeout(TIMEOUT_LECTURA);
            conn.setDoOutput(true);
            conn.setRequestProperty("Content-Type", "text/xml; charset=utf-8");
            conn.setRequestProperty("SOAPAction", "\"\"");
            try (OutputStream os = conn.getOutputStream()) {
                os.write(sb.toString().getBytes(StandardCharsets.UTF_8));
            }
            int codigo = conn.getResponseCode();
            InputStream is = codigo >= 400 ? conn.getErrorStream() : conn.getInputStream();
            byte[] cuerpo = leerTodo(is);
            if (cuerpo.length == 0) {
                throw new SoapException("El servidor SOAP respondió HTTP " + codigo + " sin contenido (" + endpoint + ").");
            }
            Document doc = parsear(cuerpo);
            Element body = primerDescendiente(doc.getDocumentElement(), "Body");
            if (body == null) {
                throw new SoapException("Respuesta no válida del servidor SOAP (HTTP " + codigo + ").");
            }
            Element fault = primerHijo(body, "Fault");
            if (fault != null) {
                String msg = texto(primerHijo(fault, "faultstring"));
                throw new SoapException(msg.isEmpty() ? "SOAP Fault sin mensaje." : msg);
            }
            Element resp = primerHijo(body, operacion + "Response");
            if (resp == null) {
                throw new SoapException("La respuesta no contiene " + operacion + "Response.");
            }
            return resp;
        } catch (SoapException e) {
            throw e;
        } catch (IOException e) {
            throw new SoapException("No se pudo conectar con el servidor SOAP (" + endpoint + "): " + e.getMessage(), e);
        } catch (Exception e) {
            throw new SoapException("Error al procesar la respuesta SOAP: " + e.getMessage(), e);
        } finally {
            if (conn != null) {
                conn.disconnect();
            }
        }
    }

    /** Error de comunicación o SOAP Fault devuelto por el servicio. */
    public static class SoapException extends RuntimeException {
        private static final long serialVersionUID = 1L;

        public SoapException(String message) {
            super(message);
        }

        public SoapException(String message, Throwable cause) {
            super(message, cause);
        }
    }

    // ------------------------------------------------------------------ Utilidades XML

    private static Document parsear(byte[] xml) throws Exception {
        DocumentBuilderFactory f = DocumentBuilderFactory.newInstance();
        f.setNamespaceAware(true);
        f.setFeature("http://apache.org/xml/features/disallow-doctype-decl", true);
        f.setExpandEntityReferences(false);
        DocumentBuilder b = f.newDocumentBuilder();
        return b.parse(new ByteArrayInputStream(xml));
    }

    private static byte[] leerTodo(InputStream is) throws IOException {
        if (is == null) {
            return new byte[0];
        }
        try (InputStream in = is; ByteArrayOutputStream out = new ByteArrayOutputStream()) {
            byte[] buf = new byte[8192];
            int n;
            while ((n = in.read(buf)) > 0) {
                out.write(buf, 0, n);
            }
            return out.toByteArray();
        }
    }

    private static String nombreLocal(Node n) {
        String local = n.getLocalName();
        return local != null ? local : n.getNodeName().replaceFirst("^.*:", "");
    }

    private static Element primerHijo(Element padre, String nombre) {
        if (padre == null) {
            return null;
        }
        NodeList nl = padre.getChildNodes();
        for (int i = 0; i < nl.getLength(); i++) {
            Node n = nl.item(i);
            if (n.getNodeType() == Node.ELEMENT_NODE && nombre.equals(nombreLocal(n))) {
                return (Element) n;
            }
        }
        return null;
    }

    private static List<Element> hijos(Element padre, String nombre) {
        List<Element> lista = new ArrayList<>();
        NodeList nl = padre.getChildNodes();
        for (int i = 0; i < nl.getLength(); i++) {
            Node n = nl.item(i);
            if (n.getNodeType() == Node.ELEMENT_NODE && nombre.equals(nombreLocal(n))) {
                lista.add((Element) n);
            }
        }
        return lista;
    }

    private static Element primerDescendiente(Element raiz, String nombre) {
        if (nombre.equals(nombreLocal(raiz))) {
            return raiz;
        }
        NodeList nl = raiz.getChildNodes();
        for (int i = 0; i < nl.getLength(); i++) {
            Node n = nl.item(i);
            if (n.getNodeType() == Node.ELEMENT_NODE) {
                Element e = primerDescendiente((Element) n, nombre);
                if (e != null) {
                    return e;
                }
            }
        }
        return null;
    }

    private static String texto(Element e) {
        return e == null ? "" : e.getTextContent().trim();
    }

    private static String escapar(String s) {
        return s.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")
                .replace("\"", "&quot;").replace("'", "&apos;");
    }

    private static String numero(double d) {
        return String.format(Locale.US, "%.2f", d);
    }

    private static double decimal(String s) {
        try {
            return s.isEmpty() ? 0 : Double.parseDouble(s);
        } catch (NumberFormatException e) {
            return 0;
        }
    }

    private static int entero(String s) {
        try {
            return s.isEmpty() ? 0 : Integer.parseInt(s);
        } catch (NumberFormatException e) {
            return 0;
        }
    }

    private static Date fecha(String s) {
        if (s.isEmpty()) {
            return null;
        }
        try {
            return DatatypeFactory.newInstance().newXMLGregorianCalendar(s).toGregorianCalendar().getTime();
        } catch (Exception e) {
            return null;
        }
    }
}
