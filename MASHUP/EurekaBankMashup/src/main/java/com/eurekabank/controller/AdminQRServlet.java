package com.eurekabank.controller;

import com.eurekabank.config.CsrfUtil;
import com.eurekabank.model.CodigoQR;
import com.eurekabank.model.Establecimiento;
import com.eurekabank.repository.CodigoQRRepository;
import com.eurekabank.repository.EstablecimientoRepository;
import com.eurekabank.service.QRService;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.*;
import java.io.IOException;
import java.util.List;

/**
 * Panel administrativo para registrar establecimientos comerciales y generar códigos QR.
 */
@WebServlet("/admin/qr")
public class AdminQRServlet extends HttpServlet {

    private final EstablecimientoRepository establecimientoRepository = new EstablecimientoRepository();
    private final CodigoQRRepository codigoQRRepository = new CodigoQRRepository();
    private final QRService qrService = new QRService();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }
        if (!"ADMIN".equals(session.getAttribute("rol"))) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN, "Acceso exclusivo para administradores");
            return;
        }

        List<Establecimiento> establecimientos = establecimientoRepository.listarTodos();
        List<CodigoQR> codigos = codigoQRRepository.listarActivos();

        request.setAttribute("establecimientos", establecimientos);
        request.setAttribute("codigos", codigos);
        request.setAttribute("csrfToken", CsrfUtil.obtenerOCrearToken(session));
        request.getRequestDispatcher("/WEB-INF/views/admin-qr.jsp").forward(request, response);
    }

    @Override
    protected void doPost(HttpServletRequest request, HttpServletResponse response)
            throws IOException {
        HttpSession session = request.getSession(false);
        if (session == null || !"ADMIN".equals(session.getAttribute("rol"))) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN);
            return;
        }
        if (!CsrfUtil.esValido(request)) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN, "Token CSRF inválido");
            return;
        }

        String accion = request.getParameter("accion");
        try {
            if ("generar".equals(accion)) {
                Long idEstablecimiento = Long.valueOf(request.getParameter("idEstablecimiento"));
                qrService.generarCodigo(idEstablecimiento);
                response.sendRedirect(request.getContextPath() + "/admin/qr?ok=qr");
            } else if ("crearEstablecimiento".equals(accion)) {
                qrService.registrarEstablecimientoConQR(
                    request.getParameter("nombre"),
                    request.getParameter("ruc"),
                    request.getParameter("direccion"),
                    request.getParameter("telefono"),
                    request.getParameter("correo")
                );
                response.sendRedirect(request.getContextPath() + "/admin/qr?ok=establecimiento");
            } else {
                response.sendError(HttpServletResponse.SC_BAD_REQUEST);
            }
        } catch (Exception e) {
            getServletContext().log("Error en administración QR", e);
            response.sendRedirect(request.getContextPath() + "/admin/qr?error=1");
        }
    }
}
