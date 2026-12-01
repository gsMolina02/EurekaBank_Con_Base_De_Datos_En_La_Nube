package com.eurekabank.controller;

import com.eurekabank.integration.QRGenerator;
import com.eurekabank.model.CodigoQR;
import com.eurekabank.repository.CodigoQRRepository;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.*;
import java.io.IOException;

@WebServlet("/qr/imagen")
public class QRServlet extends HttpServlet {

    private final CodigoQRRepository qrRepository = new CodigoQRRepository();
    private final QRGenerator qrGenerator = new QRGenerator();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws IOException {
        HttpSession session = request.getSession(false);
        if (session == null || !"ADMIN".equals(session.getAttribute("rol"))) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN);
            return;
        }

        Long idQR;
        try {
            idQR = Long.valueOf(request.getParameter("id"));
        } catch (Exception e) {
            response.sendError(HttpServletResponse.SC_BAD_REQUEST);
            return;
        }

        CodigoQR qr = qrRepository.buscarPorId(idQR);
        if (qr == null || !"ACTIVO".equals(qr.getEstado())) {
            response.sendError(HttpServletResponse.SC_NOT_FOUND);
            return;
        }

        String contenido = "EUREKABANK|PAY|" + qr.getToken();
        byte[] imagen = qrGenerator.generarQR(contenido);

        response.setContentType("image/png");
        response.setHeader("Cache-Control", "no-store");
        response.getOutputStream().write(imagen);
    }
}
