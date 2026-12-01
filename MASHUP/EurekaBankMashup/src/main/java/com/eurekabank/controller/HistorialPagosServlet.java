package com.eurekabank.controller;

import com.eurekabank.model.Pago;
import com.eurekabank.repository.PagoRepository;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.*;
import java.io.IOException;
import java.util.List;

@WebServlet("/pagos/historial")
public class HistorialPagosServlet extends HttpServlet {

    private final PagoRepository pagoRepository = new PagoRepository();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        Long idCliente = (Long) session.getAttribute("clienteId");
        List<Pago> pagos = pagoRepository.listarPorCliente(idCliente);

        request.setAttribute("pagos", pagos);
        request.getRequestDispatcher("/WEB-INF/views/historial-pagos.jsp").forward(request, response);
    }
}
