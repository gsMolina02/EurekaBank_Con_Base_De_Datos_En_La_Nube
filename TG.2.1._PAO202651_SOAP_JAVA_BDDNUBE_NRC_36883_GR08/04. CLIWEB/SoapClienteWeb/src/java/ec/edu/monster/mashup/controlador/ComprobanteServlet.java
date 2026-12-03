package ec.edu.monster.mashup.controlador;

import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;
import java.util.Map;

/**
 * Comprobante electrónico (RF19). Se obtiene del pago persistido en MySQL y solo si pertenece al cliente
 * autenticado y está CONFIRMADO; nunca con datos enviados por el navegador.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
@WebServlet("/pago/comprobante")
public class ComprobanteServlet extends MashupServlet {

    private static final long serialVersionUID = 1L;

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        String usuario = exigirSesion(request, response);
        if (usuario == null) {
            return;
        }
        perfil(request, usuario);
        String referencia = request.getParameter("referencia");
        Map<String, String> pago = referencia == null || referencia.isBlank()
                ? null : servicio(request).comprobante(usuario, referencia.trim());
        if (pago == null) {
            response.setStatus(HttpServletResponse.SC_NOT_FOUND);
            error(request, response, "Comprobante no encontrado.");
            return;
        }
        request.setAttribute("pago", pago);
        vista(request, response, "comprobante");
    }
}
