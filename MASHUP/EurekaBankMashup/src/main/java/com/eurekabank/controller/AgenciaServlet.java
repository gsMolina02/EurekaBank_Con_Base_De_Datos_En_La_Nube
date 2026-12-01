package com.eurekabank.controller;

import com.eurekabank.model.Agencia;
import com.eurekabank.service.AgenciaService;
import com.google.gson.Gson;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.*;
import java.io.IOException;
import java.util.List;

@WebServlet("/api/agencias")
public class AgenciaServlet extends HttpServlet {

    private final AgenciaService agenciaService = new AgenciaService();
    private final Gson gson = new Gson();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws IOException {
        response.setContentType("application/json");
        response.setCharacterEncoding("UTF-8");

        try {
            List<Agencia> agencias = agenciaService.obtenerAgenciasDisponibles();
            response.setStatus(HttpServletResponse.SC_OK);
            gson.toJson(agencias, response.getWriter());
        } catch (Exception e) {
            getServletContext().log("Error al consultar agencias", e);
            response.setStatus(HttpServletResponse.SC_INTERNAL_SERVER_ERROR);
            response.getWriter().write("{\"error\":\"No fue posible consultar las agencias\"}");
        }
    }
}
