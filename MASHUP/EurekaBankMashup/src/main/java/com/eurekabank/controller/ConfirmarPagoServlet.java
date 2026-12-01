package com.eurekabank.controller;

import com.eurekabank.config.CsrfUtil;
import com.eurekabank.service.PagoService;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.*;
import java.io.IOException;
import java.math.BigDecimal;
import java.net.URLEncoder;
import java.nio.charset.StandardCharsets;

@WebServlet("/pago/confirmar")
public class ConfirmarPagoServlet extends HttpServlet {

    private final PagoService servicio = new PagoService();

    @Override
    protected void doPost(HttpServletRequest request, HttpServletResponse response)
            throws IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }
        if (!CsrfUtil.esValido(request)) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN, "Token CSRF inválido");
            return;
        }

        try {
            Long idCliente = (Long) session.getAttribute("clienteId");
            Long idCuenta = Long.valueOf(request.getParameter("idCuenta"));
            String token = request.getParameter("token");
            BigDecimal importe = new BigDecimal(request.getParameter("importe"));
            String clave = request.getParameter("claveIdempotencia");

            if (clave == null || !clave.matches("[0-9a-fA-F-]{36}")) {
                response.sendRedirect(request.getContextPath() + "/pago/error?tipo=datos");
                return;
            }

            // Validar que la clave de idempotencia fue emitida por el servidor para esta sesión y token.
            String sessionKey = "pagoIdempotencia_" + clave;
            String tokenAsociado = (String) session.getAttribute(sessionKey);
            if (tokenAsociado == null || !tokenAsociado.equals(token)) {
                response.sendRedirect(request.getContextPath() + "/pago/error?tipo=duplicado");
                return;
            }

            String referencia = servicio.procesarPago(idCliente, idCuenta, token, importe, clave);
            session.removeAttribute(sessionKey);

            response.sendRedirect(
                request.getContextPath() + "/pago/comprobante?referencia="
                    + URLEncoder.encode(referencia, StandardCharsets.UTF_8)
            );
        } catch (IllegalStateException e) {
            response.sendRedirect(request.getContextPath() + "/pago/error?tipo=duplicado");
        } catch (IllegalArgumentException e) {
            String msg = URLEncoder.encode(e.getMessage(), StandardCharsets.UTF_8);
            response.sendRedirect(request.getContextPath() + "/pago/error?tipo=datos&detalle=" + msg);
        } catch (SecurityException e) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN);
        } catch (Exception e) {
            getServletContext().log("Error al procesar pago QR", e);
            response.sendRedirect(request.getContextPath() + "/pago/error?tipo=procesamiento");
        }
    }
}
