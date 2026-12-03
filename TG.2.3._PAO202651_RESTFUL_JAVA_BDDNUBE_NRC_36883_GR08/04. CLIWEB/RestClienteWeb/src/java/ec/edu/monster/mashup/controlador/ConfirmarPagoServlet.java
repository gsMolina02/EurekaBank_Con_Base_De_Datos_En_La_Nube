package ec.edu.monster.mashup.controlador;

import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;
import java.net.URLEncoder;
import java.nio.charset.StandardCharsets;
import java.util.Map;

/**
 * Autoriza el pago QR: valida el token CSRF y la clave de idempotencia guardada en la sesión y llama a
 * POST /mashup/pagos del servidor REST, que debita al cliente y acredita al comercio en una sola transacción.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
@WebServlet("/pago/confirmar")
public class ConfirmarPagoServlet extends MashupServlet {

    private static final long serialVersionUID = 1L;
    static final String MENSAJE = "PAGO_MENSAJE";

    @Override
    protected void doPost(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        String usuario = exigirSesion(request, response);
        if (usuario == null) {
            return;
        }
        if (!csrfValido(request)) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN);
            return;
        }
        String token = request.getParameter("token");
        String clave = request.getParameter("claveIdempotencia");
        String cuenta = request.getParameter("idCuenta");
        String importe = request.getParameter("importe");
        if (clave == null || !clave.matches(PagoQRServlet.UUID_REGEX) || token == null) {
            response.sendError(HttpServletResponse.SC_BAD_REQUEST);
            return;
        }
        Map<String, String> pendientes = PagoQRServlet.pendientes(request.getSession());
        String registrada = pendientes.get(clave);
        if (registrada != null && registrada.startsWith("REF:")) {
            // Reenvío del mismo formulario: se responde con el pago ya realizado.
            irAComprobante(request, response, registrada.substring(4));
            return;
        }
        if (!token.equals(registrada)) {
            redirigirError(request, response, "datos", "La solicitud de pago no es válida o ya expiró. "
                    + "Escanee nuevamente el código QR.");
            return;
        }
        Map<String, String> r = servicio(request).procesarPago(usuario, cuenta, token, importe, clave);
        String codigo = r == null ? "ERROR" : r.get("codigo");
        switch (codigo) {
            case "OK" -> {
                pendientes.put(clave, "REF:" + r.get("referencia"));
                irAComprobante(request, response, r.get("referencia"));
            }
            case "PROHIBIDO" -> response.sendError(HttpServletResponse.SC_FORBIDDEN);
            case "DUPLICADO" -> redirigirError(request, response, "duplicado", r.get("mensaje"));
            case "DATOS" -> redirigirError(request, response, "datos", r.get("mensaje"));
            default -> redirigirError(request, response, "procesamiento", null);
        }
    }

    private static void irAComprobante(HttpServletRequest request, HttpServletResponse response, String referencia)
            throws IOException {
        response.sendRedirect(request.getContextPath() + "/pago/comprobante?referencia="
                + URLEncoder.encode(referencia, StandardCharsets.UTF_8));
    }

    private static void redirigirError(HttpServletRequest request, HttpServletResponse response,
                                       String tipo, String mensaje) throws IOException {
        if (mensaje != null) {
            request.getSession().setAttribute(MENSAJE, mensaje);
        }
        response.sendRedirect(request.getContextPath() + "/pago/error?tipo=" + tipo);
    }
}
