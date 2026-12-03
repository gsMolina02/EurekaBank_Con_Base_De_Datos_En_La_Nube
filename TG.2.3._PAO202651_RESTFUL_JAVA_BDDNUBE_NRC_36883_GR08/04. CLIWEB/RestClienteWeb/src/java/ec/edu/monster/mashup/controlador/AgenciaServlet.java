package ec.edu.monster.mashup.controlador;

import com.google.gson.Gson;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * Servicio REST /api/agencias: agencias ACTIVAS con coordenadas válidas en JSON (Gson), consultadas al
 * recurso REST mashup (Hibernate/MySQL). Solo expone los campos que necesita el mapa.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
@WebServlet("/api/agencias")
public class AgenciaServlet extends MashupServlet {

    private static final long serialVersionUID = 1L;
    private static final String[] CAMPOS = {"codigo", "nombre", "direccion", "ciudad", "provincia",
        "telefono", "horario", "servicios"};
    private final transient Gson gson = new Gson();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response) throws IOException {
        response.setContentType("application/json");
        response.setCharacterEncoding("UTF-8");
        response.setHeader("Cache-Control", "no-store");
        try {
            List<Map<String, Object>> agencias = new ArrayList<>();
            for (Map<String, String> a : servicio(request).listarAgencias()) {
                Map<String, Object> json = new LinkedHashMap<>();
                json.put("idAgencia", Long.valueOf(a.get("idAgencia")));
                for (String campo : CAMPOS) {
                    json.put(campo, a.getOrDefault(campo, ""));
                }
                json.put("latitud", Double.valueOf(a.get("latitud")));
                json.put("longitud", Double.valueOf(a.get("longitud")));
                agencias.add(json);
            }
            response.setStatus(HttpServletResponse.SC_OK);
            gson.toJson(agencias, response.getWriter());
        } catch (RuntimeException e) {
            log("Error al consultar agencias", e);
            response.setStatus(HttpServletResponse.SC_INTERNAL_SERVER_ERROR);
            response.getWriter().write("{\"error\":\"No fue posible consultar las agencias\"}");
        }
    }
}
