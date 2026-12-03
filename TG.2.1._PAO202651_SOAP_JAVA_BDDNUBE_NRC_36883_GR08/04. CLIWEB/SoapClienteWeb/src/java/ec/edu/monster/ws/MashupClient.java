package ec.edu.monster.ws;

import java.io.ByteArrayInputStream;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URI;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import javax.xml.parsers.DocumentBuilderFactory;
import org.w3c.dom.Document;
import org.w3c.dom.Element;
import org.w3c.dom.Node;
import org.w3c.dom.NodeList;

/**
 * Cliente SOAP 1.1 del servicio WSMashup (pagos QR y agencias) publicado junto a WSEurekaBank.
 * Cada elemento {@code <return>} se convierte en un mapa campo → texto, que las vistas JSP leen con EL.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public class MashupClient {

    public static final String SERVICIO = "/WSMashup";
    private static final String SOAP_ENV = "http://schemas.xmlsoap.org/soap/envelope/";

    private final String endpoint;

    /** @param urlServidor cualquier forma aceptada por ServidorConfig (IP, host:puerto, URL base o del WSDL). */
    public MashupClient(String urlServidor) {
        String eureka = ServidorConfig.normalizar(urlServidor);
        this.endpoint = eureka.substring(0, eureka.length() - ServidorConfig.SERVICIO.length()) + SERVICIO;
    }

    public String getEndpoint() {
        return endpoint;
    }

    // ------------------------------------------------------------------ Operaciones

    public Map<String, String> perfil(String usuario) {
        return uno("perfil", "usuario", usuario);
    }

    public List<Map<String, String>> cuentasCliente(String usuario) {
        return lista("cuentasCliente", "usuario", usuario);
    }

    /** @return el establecimiento, o null si el QR no existe, está inactivo o expiró. */
    public Map<String, String> identificarComercio(String usuario, String token) {
        return uno("identificarComercio", "usuario", usuario, "token", token);
    }

    public Map<String, String> procesarPago(String usuario, String cuentaOrigen, String token,
                                            String importe, String claveIdempotencia) {
        return uno("procesarPago", "usuario", usuario, "cuentaOrigen", cuentaOrigen, "token", token,
                "importe", importe, "claveIdempotencia", claveIdempotencia);
    }

    /** @return el pago confirmado del cliente, o null si no existe o no le pertenece. */
    public Map<String, String> comprobante(String usuario, String referencia) {
        return uno("comprobante", "usuario", usuario, "referencia", referencia);
    }

    public List<Map<String, String>> historialPagos(String usuario) {
        return lista("historialPagos", "usuario", usuario);
    }

    public List<Map<String, String>> listarEstablecimientos(String usuario) {
        return lista("listarEstablecimientos", "usuario", usuario);
    }

    public Map<String, String> registrarEstablecimiento(String usuario, String nombre, String ruc, String direccion,
                                                        String telefono, String correo, String cuentaReceptora) {
        return uno("registrarEstablecimiento", "usuario", usuario, "nombre", nombre, "ruc", ruc,
                "direccion", direccion, "telefono", telefono, "correo", correo, "cuentaReceptora", cuentaReceptora);
    }

    public Map<String, String> generarCodigoQR(String usuario, long idEstablecimiento) {
        return uno("generarCodigoQR", "usuario", usuario, "idEstablecimiento", String.valueOf(idEstablecimiento));
    }

    public List<Map<String, String>> listarCodigosQR(String usuario) {
        return lista("listarCodigosQR", "usuario", usuario);
    }

    /** @return "EUREKABANK|PAY|token" del QR activo, o null si no está disponible. */
    public String contenidoCodigoQR(String usuario, long idQR) {
        Element r = primerHijo(llamar("contenidoCodigoQR", "usuario", usuario, "idQR", String.valueOf(idQR)), "return");
        return r == null ? null : texto(r);
    }

    public List<Map<String, String>> listarPagos(String usuario) {
        return lista("listarPagos", "usuario", usuario);
    }

    public Map<String, String> anularPago(String usuario, String referencia) {
        return uno("anularPago", "usuario", usuario, "referencia", referencia);
    }

    public List<Map<String, String>> listarAgencias() {
        return lista("listarAgencias");
    }

    // ------------------------------------------------------------------ Conversión de la respuesta

    private Map<String, String> uno(String operacion, String... parametros) {
        Element r = primerHijo(llamar(operacion, parametros), "return");
        return r == null ? null : mapa(r);
    }

    private List<Map<String, String>> lista(String operacion, String... parametros) {
        List<Map<String, String>> lista = new ArrayList<>();
        NodeList nl = llamar(operacion, parametros).getChildNodes();
        for (int i = 0; i < nl.getLength(); i++) {
            Node n = nl.item(i);
            if (n.getNodeType() == Node.ELEMENT_NODE && "return".equals(nombreLocal(n))) {
                lista.add(mapa((Element) n));
            }
        }
        return lista;
    }

    private static Map<String, String> mapa(Element e) {
        Map<String, String> m = new LinkedHashMap<>();
        NodeList nl = e.getChildNodes();
        for (int i = 0; i < nl.getLength(); i++) {
            Node n = nl.item(i);
            if (n.getNodeType() == Node.ELEMENT_NODE) {
                m.put(nombreLocal(n), n.getTextContent().trim());
            }
        }
        return m;
    }

    // ------------------------------------------------------------------ Transporte SOAP

    private Element llamar(String operacion, String... parametros) {
        StringBuilder sb = new StringBuilder();
        sb.append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>")
          .append("<soapenv:Envelope xmlns:soapenv=\"").append(SOAP_ENV)
          .append("\" xmlns:ws=\"").append(CoreBancario.NAMESPACE).append("\">")
          .append("<soapenv:Header/><soapenv:Body><ws:").append(operacion).append('>');
        for (int i = 0; i + 1 < parametros.length; i += 2) {
            if (parametros[i + 1] != null) {
                sb.append('<').append(parametros[i]).append('>').append(escapar(parametros[i + 1]))
                  .append("</").append(parametros[i]).append('>');
            }
        }
        sb.append("</ws:").append(operacion).append("></soapenv:Body></soapenv:Envelope>");

        HttpURLConnection conn = null;
        try {
            conn = (HttpURLConnection) URI.create(endpoint).toURL().openConnection();
            conn.setRequestMethod("POST");
            conn.setConnectTimeout(10000);
            conn.setReadTimeout(60000);
            conn.setDoOutput(true);
            conn.setRequestProperty("Content-Type", "text/xml; charset=utf-8");
            conn.setRequestProperty("SOAPAction", "\"\"");
            try (OutputStream os = conn.getOutputStream()) {
                os.write(sb.toString().getBytes(StandardCharsets.UTF_8));
            }
            int codigo = conn.getResponseCode();
            byte[] cuerpo = leerTodo(codigo >= 400 ? conn.getErrorStream() : conn.getInputStream());
            if (cuerpo.length == 0) {
                throw new CoreBancario.SoapException("El servicio WSMashup respondió HTTP " + codigo + " sin contenido.");
            }
            DocumentBuilderFactory f = DocumentBuilderFactory.newInstance();
            f.setNamespaceAware(true);
            f.setFeature("http://apache.org/xml/features/disallow-doctype-decl", true);
            f.setExpandEntityReferences(false);
            Document doc = f.newDocumentBuilder().parse(new ByteArrayInputStream(cuerpo));
            Element body = primerHijo(doc.getDocumentElement(), "Body");
            if (body == null) {
                throw new CoreBancario.SoapException("Respuesta no válida del servicio WSMashup (HTTP " + codigo + ").");
            }
            Element fault = primerHijo(body, "Fault");
            if (fault != null) {
                Element msg = primerHijo(fault, "faultstring");
                throw new CoreBancario.SoapException(msg == null ? "SOAP Fault sin mensaje." : texto(msg));
            }
            Element resp = primerHijo(body, operacion + "Response");
            if (resp == null) {
                throw new CoreBancario.SoapException("La respuesta no contiene " + operacion + "Response.");
            }
            return resp;
        } catch (CoreBancario.SoapException e) {
            throw e;
        } catch (IOException e) {
            throw new CoreBancario.SoapException("No se pudo conectar con el servicio WSMashup.", e);
        } catch (Exception e) {
            throw new CoreBancario.SoapException("Error al procesar la respuesta del servicio WSMashup.", e);
        } finally {
            if (conn != null) {
                conn.disconnect();
            }
        }
    }

    private static byte[] leerTodo(InputStream is) throws IOException {
        if (is == null) {
            return new byte[0];
        }
        try (InputStream in = is; ByteArrayOutputStream out = new ByteArrayOutputStream()) {
            in.transferTo(out);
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

    private static String texto(Element e) {
        return e.getTextContent().trim();
    }

    private static String escapar(String s) {
        return s.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")
                .replace("\"", "&quot;").replace("'", "&apos;");
    }
}
