package com.eurekabank.controller;

import com.eurekabank.config.CsrfUtil;
import com.eurekabank.model.Cuenta;
import com.eurekabank.model.Movimiento;
import com.eurekabank.service.CuentaService;
import com.eurekabank.service.MovimientoService;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.*;
import java.io.IOException;
import java.math.BigDecimal;
import java.net.URLEncoder;
import java.nio.charset.StandardCharsets;
import java.util.List;

@WebServlet("/movimientos")
public class MovimientoServlet extends HttpServlet {

    private final CuentaService cuentaService = new CuentaService();
    private final MovimientoService movimientoService = new MovimientoService();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        HttpSession session = request.getSession(false);
        if (session == null || session.getAttribute("clienteId") == null) {
            response.sendRedirect(request.getContextPath() + "/login");
            return;
        }

        Long clienteId = (Long) session.getAttribute("clienteId");
        String idCuentaParam = request.getParameter("idCuenta");

        List<Cuenta> cuentas = cuentaService.listarPorCliente(clienteId);
        request.setAttribute("cuentas", cuentas);

        if (idCuentaParam != null && !idCuentaParam.isBlank()) {
            try {
                Long idCuenta = Long.valueOf(idCuentaParam);
                if (!cuentaService.perteneceAlCliente(idCuenta, clienteId)) {
                    response.sendError(HttpServletResponse.SC_FORBIDDEN, "No tiene permisos sobre esta cuenta");
                    return;
                }
                Cuenta cuentaSeleccionada = cuentaService.buscarPorId(idCuenta);
                List<Movimiento> movimientos = movimientoService.listarPorCuenta(idCuenta);
                request.setAttribute("cuentaSeleccionada", cuentaSeleccionada);
                request.setAttribute("movimientos", movimientos);
            } catch (IllegalArgumentException e) {
                response.sendError(HttpServletResponse.SC_BAD_REQUEST, "Identificador de cuenta inválido");
                return;
            }
        } else {
            List<Movimiento> movimientos = movimientoService.listarPorCliente(clienteId);
            request.setAttribute("movimientos", movimientos);
        }

        request.getRequestDispatcher("/WEB-INF/views/movimientos.jsp").forward(request, response);
    }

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
            Long idCuenta = Long.valueOf(request.getParameter("idCuenta"));
            Long clienteId = (Long) session.getAttribute("clienteId");
            String tipo = request.getParameter("tipo");
            BigDecimal valor = new BigDecimal(request.getParameter("valor"));
            String descripcion = request.getParameter("descripcion");

            if (!cuentaService.perteneceAlCliente(idCuenta, clienteId)) {
                response.sendError(HttpServletResponse.SC_FORBIDDEN);
                return;
            }

            if ("DEPOSITO".equals(tipo)) {
                cuentaService.depositar(idCuenta, valor, descripcion);
            } else if ("RETIRO".equals(tipo)) {
                cuentaService.retirar(idCuenta, valor, descripcion);
            } else {
                throw new IllegalArgumentException("Tipo de movimiento inválido");
            }

            response.sendRedirect(request.getContextPath() + "/cuentas?resultado=exito");
        } catch (IllegalArgumentException e) {
            String msg = URLEncoder.encode(e.getMessage(), StandardCharsets.UTF_8);
            response.sendRedirect(request.getContextPath() + "/cuentas?resultado=error&mensaje=" + msg);
        } catch (Exception e) {
            getServletContext().log("Error al procesar movimiento", e);
            response.sendError(HttpServletResponse.SC_INTERNAL_SERVER_ERROR);
        }
    }
}
