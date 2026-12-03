package ec.edu.monster.mashup.controlador;

import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;

/**
 * Página de error del pago QR. Muestra el motivo de negocio (saldo insuficiente, QR inactivo, ...) sin
 * revelar detalles internos de las excepciones.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
@WebServlet("/pago/error")
public class PagoErrorServlet extends MashupServlet {

    private static final long serialVersionUID = 1L;

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        String usuario = exigirSesion(request, response);
        if (usuario == null) {
            return;
        }
        Object detalle = request.getSession().getAttribute(ConfirmarPagoServlet.MENSAJE);
        request.getSession().removeAttribute(ConfirmarPagoServlet.MENSAJE);
        String tipo = String.valueOf(request.getParameter("tipo"));
        String mensaje = switch (tipo) {
            case "datos" -> "No se pudo realizar el pago: revise los datos de la operación.";
            case "duplicado" -> "La solicitud de pago ya fue procesada.";
            default -> "No se pudo procesar el pago. No se realizó ningún débito; intente nuevamente.";
        };
        request.setAttribute("detalle", detalle);
        error(request, response, mensaje);
    }
}
