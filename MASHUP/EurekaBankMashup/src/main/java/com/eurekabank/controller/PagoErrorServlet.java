package com.eurekabank.controller;

import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.*;
import java.io.IOException;

@WebServlet("/pago/error")
public class PagoErrorServlet extends HttpServlet {

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        String tipo = request.getParameter("tipo");
        String detalle = request.getParameter("detalle");
        String mensaje = switch (tipo != null ? tipo : "") {
            case "qr_invalido" -> "El formato del código QR no es válido.";
            case "qr_no_disponible" -> "El código QR no existe, está inactivo o ha expirado.";
            case "duplicado" -> "Esta operación de pago ya fue procesada o expiró. Escanee el código nuevamente.";
            case "datos" -> (detalle != null && !detalle.isBlank())
                ? detalle
                : "Los datos ingresados para el pago no son válidos o el saldo es insuficiente.";
            default -> "No fue posible procesar el pago QR en este momento. Ningún cargo fue aplicado.";
        };

        request.setAttribute("mensajeError", mensaje);
        request.getRequestDispatcher("/WEB-INF/views/pago-error.jsp").forward(request, response);
    }
}
