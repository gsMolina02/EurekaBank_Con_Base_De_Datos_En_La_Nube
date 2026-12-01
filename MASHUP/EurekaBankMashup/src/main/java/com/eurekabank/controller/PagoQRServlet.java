package com.eurekabank.controller;

import com.eurekabank.config.CsrfUtil;
import com.eurekabank.config.JpaUtil;
import com.eurekabank.model.CodigoQR;
import com.eurekabank.model.Cuenta;
import jakarta.persistence.EntityManager;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.*;
import java.io.IOException;
import java.time.LocalDateTime;
import java.util.List;
import java.util.UUID;

@WebServlet("/pago/qr")
public class PagoQRServlet extends HttpServlet {

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws IOException, ServletException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        String token = request.getParameter("token");
        if (token == null || !token.matches(
                "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}")) {
            response.sendRedirect(request.getContextPath() + "/pago/error?tipo=qr_invalido");
            return;
        }

        EntityManager em = JpaUtil.getEntityManager();
        try {
            CodigoQR qr = em.createQuery(
                "SELECT q FROM CodigoQR q JOIN FETCH q.establecimiento e WHERE q.token = :token",
                CodigoQR.class
            )
            .setParameter("token", token)
            .getResultStream()
            .findFirst()
            .orElse(null);

            if (qr == null
                    || !"ACTIVO".equals(qr.getEstado())
                    || !"ACTIVO".equals(qr.getEstablecimiento().getEstado())
                    || (qr.getFechaExpiracion() != null && qr.getFechaExpiracion().isBefore(LocalDateTime.now()))) {
                response.sendRedirect(request.getContextPath() + "/pago/error?tipo=qr_no_disponible");
                return;
            }

            Long clienteId = (Long) session.getAttribute("clienteId");
            List<Cuenta> cuentas = em.createQuery(
                "SELECT c FROM Cuenta c WHERE c.cliente.idCliente = :id AND c.estado = 'ACTIVA' ORDER BY c.idCuenta",
                Cuenta.class
            )
            .setParameter("id", clienteId)
            .getResultList();

            // Clave de idempotencia generada y vinculada en el servidor a esta sesión.
            String claveIdempotencia = UUID.randomUUID().toString();
            session.setAttribute("pagoIdempotencia_" + claveIdempotencia, token);

            request.setAttribute("establecimiento", qr.getEstablecimiento());
            request.setAttribute("token", token);
            request.setAttribute("cuentas", cuentas);
            request.setAttribute("claveIdempotencia", claveIdempotencia);
            request.setAttribute("csrfToken", CsrfUtil.obtenerOCrearToken(session));

            request.getRequestDispatcher("/WEB-INF/views/confirmar-pago.jsp").forward(request, response);
        } finally {
            em.close();
        }
    }
}
