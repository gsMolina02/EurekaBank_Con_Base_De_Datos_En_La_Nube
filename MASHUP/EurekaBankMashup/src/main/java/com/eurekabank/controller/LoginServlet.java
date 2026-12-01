package com.eurekabank.controller;

import com.eurekabank.config.CsrfUtil;
import com.eurekabank.model.Usuario;
import com.eurekabank.service.ClienteService;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.*;
import java.io.IOException;

@WebServlet("/login")
public class LoginServlet extends HttpServlet {

    private final ClienteService clienteService = new ClienteService();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session != null && session.getAttribute("clienteId") != null) {
            response.sendRedirect(request.getContextPath() + "/dashboard");
            return;
        }
        request.getRequestDispatcher("/WEB-INF/views/login.jsp").forward(request, response);
    }

    @Override
    protected void doPost(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        String username = request.getParameter("username");
        String password = request.getParameter("password");

        try {
            Usuario usuario = clienteService.autenticar(username, password);
            if (usuario == null) {
                request.setAttribute("error", "Usuario o contraseña incorrectos.");
                request.getRequestDispatcher("/WEB-INF/views/login.jsp").forward(request, response);
                return;
            }

            HttpSession oldSession = request.getSession(false);
            if (oldSession != null) {
                oldSession.invalidate();
            }

            HttpSession newSession = request.getSession(true);
            newSession.setMaxInactiveInterval(30 * 60);
            newSession.setAttribute("usuarioId", usuario.getIdUsuario());
            newSession.setAttribute("clienteId", usuario.getCliente().getIdCliente());
            newSession.setAttribute("clienteNombre", usuario.getCliente().getNombreCompleto());
            newSession.setAttribute("username", usuario.getUsername());
            newSession.setAttribute("rol", usuario.getRol());
            CsrfUtil.obtenerOCrearToken(newSession);

            response.sendRedirect(request.getContextPath() + "/dashboard");
        } catch (Exception e) {
            getServletContext().log("Error al autenticar usuario", e);
            request.setAttribute("error", "No fue posible conectar con el servicio de autenticación.");
            request.getRequestDispatcher("/WEB-INF/views/login.jsp").forward(request, response);
        }
    }
}
