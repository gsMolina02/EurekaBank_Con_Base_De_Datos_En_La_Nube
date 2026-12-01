package com.eurekabank.controller;

import com.eurekabank.model.Cliente;
import com.eurekabank.model.Conversion;
import com.eurekabank.model.Cuenta;
import com.eurekabank.service.ClienteService;
import com.eurekabank.service.ConversionService;
import com.eurekabank.service.CuentaService;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.*;
import java.io.IOException;
import java.math.BigDecimal;
import java.util.List;

@WebServlet("/dashboard")
public class DashboardServlet extends HttpServlet {

    private final ClienteService clienteService = new ClienteService();
    private final CuentaService cuentaService = new CuentaService();
    private final ConversionService conversionService = new ConversionService();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        Long clienteId = (Long) session.getAttribute("clienteId");
        Cliente cliente = clienteService.buscarPorId(clienteId);
        List<Cuenta> cuentas = cuentaService.listarPorCliente(clienteId);

        request.setAttribute("cliente", cliente);
        request.setAttribute("cuentas", cuentas);

        // Integración Mashup en el Dashboard: saldo total USD + equivalente EUR vía Frankfurter API
        BigDecimal saldoTotalUsd = cuentas.stream()
            .filter(c -> "ACTIVA".equals(c.getEstado()) && "USD".equals(c.getMoneda()))
            .map(Cuenta::getSaldo)
            .reduce(BigDecimal.ZERO, BigDecimal::add);
        request.setAttribute("saldoTotalUsd", saldoTotalUsd);

        if (saldoTotalUsd.compareTo(BigDecimal.ZERO) > 0) {
            try {
                Conversion convEur = conversionService.convertirConDetalle(saldoTotalUsd, "USD", "EUR");
                request.setAttribute("conversionDashboard", convEur);
            } catch (Exception e) {
                request.setAttribute("avisoApi",
                    "Servicio externo de tasas temporalmente no disponible. Se muestran únicamente los saldos locales.");
            }
        }

        request.getRequestDispatcher("/WEB-INF/views/dashboard.jsp").forward(request, response);
    }
}
