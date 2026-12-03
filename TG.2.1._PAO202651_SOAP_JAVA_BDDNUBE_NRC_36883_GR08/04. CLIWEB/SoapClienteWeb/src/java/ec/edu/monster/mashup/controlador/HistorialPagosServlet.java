package ec.edu.monster.mashup.controlador;

import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;
import java.util.List;

/**
 * Historial de pagos QR del cliente autenticado (RF20).
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
@WebServlet("/pagos/historial")
public class HistorialPagosServlet extends MashupServlet {

    private static final long serialVersionUID = 1L;

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        String usuario = exigirSesion(request, response);
        if (usuario == null) {
            return;
        }
        request.setAttribute("pagos", esCliente(perfil(request, usuario))
                ? servicio(request).historialPagos(usuario) : List.of());
        vista(request, response, "historial-pagos");
    }
}
