package com.eurekabank.controller;

import com.eurekabank.model.Pago;
import com.eurekabank.repository.PagoRepository;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.*;
import java.io.IOException;

@WebServlet("/pago/comprobante")
public class ComprobanteServlet extends HttpServlet {

    private final PagoRepository pagoRepository = new PagoRepository();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        String referencia = request.getParameter("referencia");
        if (referencia == null || referencia.isBlank()) {
            response.sendError(HttpServletResponse.SC_BAD_REQUEST, "Referencia requerida");
            return;
        }

        Long clienteId = (Long) session.getAttribute("clienteId");
        Pago pago = pagoRepository.buscarComprobanteDeCliente(referencia.trim(), clienteId);
        if (pago == null) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN, "Comprobante no encontrado o no autorizado");
            return;
        }

        request.setAttribute("pago", pago);
        request.getRequestDispatcher("/WEB-INF/views/comprobante.jsp").forward(request, response);
    }
}
