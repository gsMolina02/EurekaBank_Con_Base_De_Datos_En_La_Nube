package ec.edu.monster.mashup.controlador;

import ec.edu.monster.mashup.integration.QRGenerator;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;

/**
 * Imagen PNG del código QR de un establecimiento (RF12). Solo para el Administrador.
 * Ejemplo: /SoapClienteWeb/qr/imagen?id=1
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
@WebServlet("/qr/imagen")
public class QRServlet extends MashupServlet {

    private static final long serialVersionUID = 1L;
    private final transient QRGenerator generador = new QRGenerator();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        String usuario = exigirSesion(request, response);
        if (usuario == null) {
            return;
        }
        perfil(request, usuario);
        if (!esAdmin(request)) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN);
            return;
        }
        long idQR;
        try {
            idQR = Long.parseLong(request.getParameter("id"));
        } catch (NumberFormatException e) {
            response.sendError(HttpServletResponse.SC_BAD_REQUEST);
            return;
        }
        String contenido = servicio(request).contenidoCodigoQR(usuario, idQR);
        if (contenido == null || contenido.isEmpty()) {
            response.sendError(HttpServletResponse.SC_NOT_FOUND);
            return;
        }
        byte[] imagen = generador.generarQR(contenido);
        response.setContentType("image/png");
        response.setHeader("Cache-Control", "no-store");
        response.setContentLength(imagen.length);
        response.getOutputStream().write(imagen);
    }
}
