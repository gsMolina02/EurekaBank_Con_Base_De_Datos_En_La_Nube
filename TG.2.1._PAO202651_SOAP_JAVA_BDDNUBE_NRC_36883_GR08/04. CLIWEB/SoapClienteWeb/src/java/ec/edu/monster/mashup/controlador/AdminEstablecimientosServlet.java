package ec.edu.monster.mashup.controlador;

import ec.edu.monster.ws.MashupClient;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;
import java.util.Map;

/**
 * Administración del módulo QR (actor Administrador): registrar establecimientos (RF11), generar y ver sus
 * códigos QR (RF12) y anular pagos de forma autorizada y auditada (RF21).
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
@WebServlet("/admin/establecimientos")
public class AdminEstablecimientosServlet extends MashupServlet {

    private static final long serialVersionUID = 1L;
    private static final String RESULTADO = "ADMIN_RESULTADO";

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        String usuario = exigirAdmin(request, response);
        if (usuario == null) {
            return;
        }
        MashupClient ws = servicio(request);
        request.setAttribute("establecimientos", ws.listarEstablecimientos(usuario));
        request.setAttribute("codigos", ws.listarCodigosQR(usuario));
        request.setAttribute("pagos", ws.listarPagos(usuario));
        request.setAttribute("resultado", request.getSession().getAttribute(RESULTADO));
        request.getSession().removeAttribute(RESULTADO);
        vista(request, response, "admin-establecimientos");
    }

    @Override
    protected void doPost(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        String usuario = exigirAdmin(request, response);
        if (usuario == null) {
            return;
        }
        if (!csrfValido(request)) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN);
            return;
        }
        MashupClient ws = servicio(request);
        String accion = String.valueOf(request.getParameter("accion"));
        Map<String, String> r = switch (accion) {
            case "registrar" -> ws.registrarEstablecimiento(usuario, request.getParameter("nombre"),
                    request.getParameter("ruc"), request.getParameter("direccion"), request.getParameter("telefono"),
                    request.getParameter("correo"), request.getParameter("cuentaReceptora"));
            case "generarQR" -> {
                try {
                    yield ws.generarCodigoQR(usuario, Long.parseLong(request.getParameter("idEstablecimiento")));
                } catch (NumberFormatException e) {
                    yield Map.of("exito", "false", "mensaje", "Establecimiento no válido");
                }
            }
            case "anular" -> ws.anularPago(usuario, request.getParameter("referencia"));
            default -> Map.of("exito", "false", "mensaje", "Acción no válida");
        };
        // Patrón POST-redirect-GET: el resultado se muestra una sola vez.
        request.getSession().setAttribute(RESULTADO, r);
        response.sendRedirect(request.getContextPath() + "/admin/establecimientos");
    }

    private String exigirAdmin(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        String usuario = exigirSesion(request, response);
        if (usuario == null) {
            return null;
        }
        perfil(request, usuario);
        if (!esAdmin(request)) {
            response.setStatus(HttpServletResponse.SC_FORBIDDEN);
            error(request, response, "Opción reservada al Administrador.");
            return null;
        }
        return usuario;
    }
}
