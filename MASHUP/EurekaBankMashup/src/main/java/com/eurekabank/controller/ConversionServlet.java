package com.eurekabank.controller;

import com.eurekabank.model.Conversion;
import com.eurekabank.model.Cuenta;
import com.eurekabank.service.ConversionService;
import com.eurekabank.service.CuentaService;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.*;
import java.io.IOException;
import java.math.BigDecimal;
import java.util.List;

@WebServlet("/conversion")
public class ConversionServlet extends HttpServlet {

    private final ConversionService conversionService = new ConversionService();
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
        request.getRequestDispatcher("/WEB-INF/views/conversion.jsp").forward(request, response);
    }

    @Override
    protected void doPost(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        Long clienteId = (Long) session.getAttribute("clienteId");
        request.setAttribute("cuentas", cuentaService.listarPorCliente(clienteId));

        try {
            String idCuentaParam = request.getParameter("idCuenta");
            BigDecimal importe;
            String origen;

            if (idCuentaParam != null && !idCuentaParam.isBlank()) {
                Long idCuenta = Long.valueOf(idCuentaParam);
                if (!cuentaService.perteneceAlCliente(idCuenta, clienteId)) {
                    response.sendError(HttpServletResponse.SC_FORBIDDEN);
                    return;
                }
                Cuenta cuenta = cuentaService.buscarPorId(idCuenta);
                importe = cuenta.getSaldo();
                origen = cuenta.getMoneda();
                request.setAttribute("cuentaConsultada", cuenta);
            } else {
                importe = new BigDecimal(request.getParameter("importe"));
                origen = request.getParameter("origen");
            }

            String destino = request.getParameter("destino");
            Conversion conversion = conversionService.convertirConDetalle(importe, origen, destino);

            request.setAttribute("conversion", conversion);
            request.setAttribute("resultado", conversion.getImporteConvertido());
            request.setAttribute("importe", conversion.getImporte());
            request.setAttribute("origen", conversion.getMonedaOrigen());
            request.setAttribute("destino", conversion.getMonedaDestino());
            request.setAttribute("tasa", conversion.getTasa());
            request.setAttribute("fechaReferencia", conversion.getFechaReferencia());

            request.getRequestDispatcher("/WEB-INF/views/conversion.jsp").forward(request, response);
        } catch (IllegalArgumentException e) {
            request.setAttribute("error", e.getMessage());
            request.getRequestDispatcher("/WEB-INF/views/conversion.jsp").forward(request, response);
        } catch (Exception e) {
            getServletContext().log("Error al consultar Frankfurter API", e);
            request.setAttribute("error",
                "El servicio externo de conversión no está disponible en este momento. Intente nuevamente.");
            request.getRequestDispatcher("/WEB-INF/views/conversion.jsp").forward(request, response);
        }
    }
}
