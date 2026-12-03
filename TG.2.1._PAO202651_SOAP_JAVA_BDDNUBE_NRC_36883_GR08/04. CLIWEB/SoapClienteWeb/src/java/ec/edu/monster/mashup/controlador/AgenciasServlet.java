package ec.edu.monster.mashup.controlador;

import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;

/**
 * Localizador de agencias (Leaflet + OpenStreetMap + OSRM).
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
@WebServlet("/agencias")
public class AgenciasServlet extends MashupServlet {

    private static final long serialVersionUID = 1L;

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        String usuario = exigirSesion(request, response);
        if (usuario == null) {
            return;
        }
        perfil(request, usuario);
        vista(request, response, "agencias");
    }
}
