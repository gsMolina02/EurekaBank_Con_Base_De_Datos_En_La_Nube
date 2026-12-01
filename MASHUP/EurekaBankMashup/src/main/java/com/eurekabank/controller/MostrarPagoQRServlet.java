package com.eurekabank.controller;

import com.eurekabank.model.CodigoQR;
import com.eurekabank.repository.CodigoQRRepository;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.*;
import java.io.IOException;
import java.util.List;

@WebServlet("/pago-qr")
public class MostrarPagoQRServlet extends HttpServlet {

    private final CodigoQRRepository qrRepository = new CodigoQRRepository();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws IOException, ServletException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }
        List<CodigoQR> codigosDemo = qrRepository.listarActivos();
        request.setAttribute("codigosDemo", codigosDemo);
        request.getRequestDispatcher("/WEB-INF/views/pago-qr.jsp").forward(request, response);
    }
}
