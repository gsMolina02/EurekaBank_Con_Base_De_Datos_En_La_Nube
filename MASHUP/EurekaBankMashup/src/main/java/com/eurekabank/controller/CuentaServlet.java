package com.eurekabank.controller;

import com.eurekabank.config.CsrfUtil;
import com.eurekabank.model.Cuenta;
import com.eurekabank.service.CuentaService;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.*;
import java.io.IOException;
import java.util.List;

@WebServlet("/cuentas")
public class CuentaServlet extends HttpServlet {

    private final CuentaService cuentaService = new CuentaService();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        Long clienteId = (Long) session.getAttribute("clienteId");
        List<Cuenta> cuentas = cuentaService.listarPorCliente(clienteId);

        request.setAttribute("cuentas", cuentas);
        request.setAttribute("csrfToken", CsrfUtil.obtenerOCrearToken(session));
        request.getRequestDispatcher("/WEB-INF/views/cuentas.jsp").forward(request, response);
    }
}
