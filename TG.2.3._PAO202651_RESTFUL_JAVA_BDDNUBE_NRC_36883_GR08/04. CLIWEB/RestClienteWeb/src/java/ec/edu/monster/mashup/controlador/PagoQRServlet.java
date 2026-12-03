package ec.edu.monster.mashup.controlador;

import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.UUID;

/**
 * Recibe el token leído del QR, identifica al establecimiento (RF14) y muestra la confirmación del pago.
 * La clave de idempotencia se genera aquí, en el servidor, y queda guardada en la sesión vinculada al token.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
@WebServlet("/pago/qr")
public class PagoQRServlet extends MashupServlet {

    private static final long serialVersionUID = 1L;
    static final String PENDIENTES = "PAGOS_PENDIENTES";
    static final String UUID_REGEX = "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}";
    private static final int MAX_PENDIENTES = 20;

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        String usuario = exigirSesion(request, response);
        if (usuario == null) {
            return;
        }
        String token = request.getParameter("token");
        if (token == null || !token.trim().matches(UUID_REGEX)) {
            response.setStatus(HttpServletResponse.SC_BAD_REQUEST);
            error(request, response, "Código QR no válido.");
            return;
        }
        token = token.trim().toLowerCase();
        List<Map<String, String>> cuentas = cuentasCliente(request, usuario);
        if (cuentas.isEmpty()) {
            response.setStatus(HttpServletResponse.SC_FORBIDDEN);
            error(request, response, "Su usuario no tiene cuentas de cliente activas para realizar pagos.");
            return;
        }
        Map<String, String> comercio = servicio(request).identificarComercio(usuario, token);
        if (comercio == null) {
            response.setStatus(HttpServletResponse.SC_NOT_FOUND);
            error(request, response, "Código QR no disponible: no existe, está inactivo o expiró.");
            return;
        }
        String clave = UUID.randomUUID().toString();
        pendientes(request.getSession()).put(clave, token);

        request.setAttribute("establecimiento", comercio);
        request.setAttribute("token", token);
        request.setAttribute("claveIdempotencia", clave);
        vista(request, response, "confirmar-pago");
    }

    /** clave de idempotencia → token del QR (o "REF:referencia" cuando ya se procesó). */
    @SuppressWarnings("unchecked")
    static Map<String, String> pendientes(HttpSession session) {
        synchronized (session) {
            Map<String, String> m = (Map<String, String>) session.getAttribute(PENDIENTES);
            if (m == null) {
                m = java.util.Collections.synchronizedMap(new LinkedHashMap<>() {
                    private static final long serialVersionUID = 1L;

                    @Override
                    protected boolean removeEldestEntry(Map.Entry<String, String> eldest) {
                        return size() > MAX_PENDIENTES;
                    }
                });
                session.setAttribute(PENDIENTES, m);
            }
            return m;
        }
    }
}
