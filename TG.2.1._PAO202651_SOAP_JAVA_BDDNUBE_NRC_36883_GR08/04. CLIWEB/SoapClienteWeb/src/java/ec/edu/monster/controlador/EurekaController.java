package ec.edu.monster.controlador;

import ec.edu.monster.modelo.CuentaDTO;
import ec.edu.monster.modelo.Movimiento;
import ec.edu.monster.modelo.OperationResult;
import ec.edu.monster.ws.CoreBancario;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;
import java.text.SimpleDateFormat;
import java.util.List;
import java.util.Locale;

/**
 * Controlador Web MVC (Servlet) que consume el servicio SOAP WSEurekaBank y entrega JSON a las vistas JSP.
 * Mantiene los mismos parámetros "accion" que usan index.jsp y Login.jsp.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
@WebServlet(name = "EurekaController", urlPatterns = {"/EurekaController"})
public class EurekaController extends HttpServlet {

    private static final long serialVersionUID = 1L;

    /** URL del servicio: parámetro serverIp (se guarda en sesión), variable de entorno o web.xml. */
    private CoreBancario core(HttpServletRequest request) {
        String custom = request.getParameter("serverIp");
        HttpSession ses = request.getSession();
        if (custom != null && !custom.trim().isEmpty()) {
            ses.setAttribute("SERVER_IP", custom.trim());
        }
        Object enSesion = ses.getAttribute("SERVER_IP");
        if (enSesion != null && !enSesion.toString().isEmpty()) {
            return new CoreBancario(enSesion.toString());
        }
        String env = System.getenv("EUREKABANK_SOAP_URL");
        if (env != null && !env.trim().isEmpty()) {
            return new CoreBancario(env.trim());
        }
        String param = getServletContext().getInitParameter("EUREKABANK_SOAP_URL");
        return new CoreBancario(param != null && !param.trim().isEmpty() ? param.trim() : "localhost");
    }

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        String accion = request.getParameter("accion");
        HttpSession ses = request.getSession();
        String json;
        try {
            if ("cuentas".equalsIgnoreCase(accion)) {
                json = cuentasJson(core(request).getCuentas());
            } else if ("cuenta".equalsIgnoreCase(accion)) {
                String numero = cuentaPedida(request);
                CuentaDTO c = numero.isEmpty() ? null : core(request).getCuenta(numero);
                json = c == null ? "{}" : cuentaJson(c);
            } else if ("sessionInfo".equalsIgnoreCase(accion)) {
                json = "{\"user\":" + q(atributo(ses, "USER_LOGIN")) + ",\"cuenta\":" + q(atributo(ses, "MI_CUENTA"))
                        + ",\"titular\":" + q(atributo(ses, "TITULAR")) + "}";
            } else {
                String numero = cuentaPedida(request);
                json = numero.isEmpty() ? "[]" : movimientosJson(core(request).getMovimientos(numero));
            }
        } catch (RuntimeException e) {
            // Las vistas esperan JSON: se informa el error sin romper la página
            response.setStatus(HttpServletResponse.SC_BAD_GATEWAY);
            json = "{\"error\":" + q(e.getMessage()) + "}";
        }
        escribir(response, json);
    }

    @Override
    protected void doPost(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        request.setCharacterEncoding("UTF-8");
        String accion = request.getParameter("accion");
        if (accion == null) {
            accion = "deposito";
        }
        HttpSession ses = request.getSession();

        if ("setMiCuenta".equalsIgnoreCase(accion)) {
            String cuenta = request.getParameter("cuenta");
            String titular = request.getParameter("titular");
            if (cuenta != null && !cuenta.trim().isEmpty()) {
                ses.setAttribute("MI_CUENTA", cuenta.trim());
            }
            if (titular != null && !titular.trim().isEmpty()) {
                ses.setAttribute("TITULAR", titular.trim());
            }
            escribir(response, "{\"success\":true}");
            return;
        }

        if ("logout".equalsIgnoreCase(accion)) {
            ses.invalidate();
            escribir(response, "{\"success\":true}");
            return;
        }

        if ("login".equalsIgnoreCase(accion)) {
            escribir(response, login(request, ses));
            return;
        }

        OperationResult r;
        try {
            double importe = Double.parseDouble(valor(request, "importe").replace(',', '.'));
            CoreBancario core = core(request);
            if ("transferencia".equalsIgnoreCase(accion)) {
                r = core.ejecutarTransferencia(valor(request, "cuentaOrigen"), valor(request, "cuentaDestino"), importe);
            } else if ("retiro".equalsIgnoreCase(accion)) {
                r = core.ejecutarRetiro(valor(request, "cuenta"), importe);
            } else {
                r = core.ejecutarDeposito(valor(request, "cuenta"), importe);
            }
        } catch (NumberFormatException e) {
            r = new OperationResult();
            r.setSuccess(false);
            r.setMessage("El importe ingresado no es válido.");
        }
        escribir(response, resultadoJson(r));
    }

    private String login(HttpServletRequest request, HttpSession ses) {
        String usuario = valor(request, "usuario");
        String clave = valor(request, "clave");
        try {
            CoreBancario core = core(request);
            if (!core.validarIngreso(usuario, clave)) {
                return "{\"success\":false,\"message\":\"Credenciales incorrectas. Verifique usuario y clave.\"}";
            }
            ses.setAttribute("USER_LOGIN", usuario);
            String miCuenta = "";
            String titular = usuario;
            String elegida = valor(request, "cuentaElegida");
            List<CuentaDTO> cuentas = core.getCuentas();
            CuentaDTO sel = null;
            String u = usuario.toLowerCase();
            for (CuentaDTO c : cuentas) {
                if (!elegida.isEmpty() && elegida.equals(c.getCuenta())) {
                    sel = c;
                    break;
                }
                if (sel == null && !u.isEmpty() && c.getCliente() != null && c.getCliente().toLowerCase().contains(u)) {
                    sel = c;
                }
            }
            if (sel == null && !cuentas.isEmpty()) {
                sel = cuentas.get(0);
            }
            if (sel != null) {
                miCuenta = sel.getCuenta();
                titular = sel.getCliente();
            }
            ses.setAttribute("MI_CUENTA", miCuenta);
            ses.setAttribute("TITULAR", titular);
            return "{\"success\":true,\"message\":\"Inicio de sesión correcto\"}";
        } catch (RuntimeException e) {
            return "{\"success\":false,\"message\":" + q("No se pudo conectar con el servicio SOAP: " + e.getMessage()) + "}";
        }
    }

    // ------------------------------------------------------------------ JSON

    private static String cuentasJson(List<CuentaDTO> cuentas) {
        StringBuilder sb = new StringBuilder("[");
        for (int i = 0; i < cuentas.size(); i++) {
            if (i > 0) sb.append(',');
            sb.append(cuentaJson(cuentas.get(i)));
        }
        return sb.append(']').toString();
    }

    private static String cuentaJson(CuentaDTO c) {
        return "{\"cuenta\":" + q(c.getCuenta()) + ",\"cliente\":" + q(c.getCliente()) + ",\"saldo\":" + n(c.getSaldo())
                + ",\"moneda\":" + q(c.getMoneda()) + ",\"estado\":" + q(c.getEstado()) + ",\"contMov\":" + c.getContMov() + "}";
    }

    private static String movimientosJson(List<Movimiento> movs) {
        SimpleDateFormat df = new SimpleDateFormat("dd/MM/yyyy HH:mm");
        StringBuilder sb = new StringBuilder("[");
        for (int i = 0; i < movs.size(); i++) {
            Movimiento m = movs.get(i);
            if (i > 0) sb.append(',');
            sb.append("{\"cuenta\":").append(q(m.getCuenta()))
              .append(",\"nromov\":").append(m.getNromov())
              .append(",\"fecha\":").append(q(m.getFecha() == null ? "" : df.format(m.getFecha())))
              .append(",\"tipo\":").append(q(m.getTipo()))
              .append(",\"accion\":").append(q(m.getAccion()))
              .append(",\"importe\":").append(n(m.getImporte()))
              .append('}');
        }
        return sb.append(']').toString();
    }

    private static String resultadoJson(OperationResult r) {
        return "{\"success\":" + r.isSuccess() + ",\"message\":" + q(r.getMessage())
                + ",\"tipoOperacion\":" + q(r.getTipoOperacion()) + ",\"cuenta\":" + q(r.getCuenta())
                + ",\"cuentaDestino\":" + q(r.getCuentaDestino()) + ",\"importe\":" + n(r.getImporte())
                + ",\"nuevoSaldo\":" + n(r.getNuevoSaldo()) + ",\"nromov\":" + r.getNromov()
                + ",\"titular\":" + q(r.getTitular()) + "}";
    }

    /** Cadena JSON escapada (null se envía como ""). */
    static String q(String s) {
        if (s == null) {
            return "\"\"";
        }
        StringBuilder sb = new StringBuilder("\"");
        for (char ch : s.toCharArray()) {
            switch (ch) {
                case '"': sb.append("\\\""); break;
                case '\\': sb.append("\\\\"); break;
                case '\n': sb.append("\\n"); break;
                case '\r': sb.append("\\r"); break;
                case '\t': sb.append("\\t"); break;
                case '<': sb.append("\\u003c"); break;
                case '>': sb.append("\\u003e"); break;
                default:
                    if (ch < 0x20) {
                        sb.append(String.format("\\u%04x", (int) ch));
                    } else {
                        sb.append(ch);
                    }
            }
        }
        return sb.append('"').toString();
    }

    private static String n(double d) {
        return String.format(Locale.US, "%.2f", d);
    }

    // ------------------------------------------------------------------ Utilidades

    private static String cuentaPedida(HttpServletRequest request) {
        String numero = request.getParameter("nCuenta");
        if (numero == null || numero.trim().isEmpty()) {
            numero = atributo(request.getSession(), "MI_CUENTA");
        }
        return numero == null ? "" : numero.trim();
    }

    private static String atributo(HttpSession ses, String nombre) {
        Object o = ses.getAttribute(nombre);
        return o == null ? "" : o.toString();
    }

    private static String valor(HttpServletRequest request, String nombre) {
        String v = request.getParameter(nombre);
        return v == null ? "" : v.trim();
    }

    private static void escribir(HttpServletResponse response, String json) throws IOException {
        response.setContentType("application/json");
        response.setCharacterEncoding("UTF-8");
        response.setHeader("Cache-Control", "no-store");
        response.getWriter().write(json);
    }
}
