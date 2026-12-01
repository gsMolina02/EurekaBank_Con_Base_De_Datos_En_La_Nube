<%@ page contentType="text/html;charset=UTF-8" %>
<%@ page import="java.util.List" %>
<%@ page import="java.time.format.DateTimeFormatter" %>
<%@ page import="com.eurekabank.model.Cuenta" %>
<%@ page import="com.eurekabank.model.Movimiento" %>
<%@ page import="com.eurekabank.config.HtmlUtil" %>
<%
    List<Cuenta> cuentas = (List<Cuenta>) request.getAttribute("cuentas");
    Cuenta cuentaSel = (Cuenta) request.getAttribute("cuentaSeleccionada");
    List<Movimiento> movimientos = (List<Movimiento>) request.getAttribute("movimientos");
    DateTimeFormatter fmt = DateTimeFormatter.ofPattern("yyyy-MM-dd HH:mm:ss");
    String rol = (String) session.getAttribute("rol");
%>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Movimientos - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<main>
    <header>
        <div>
            <h1>Historial de Movimientos</h1>
            <p>Registro completo de depósitos, retiros y pagos QR</p>
        </div>
    </header>

    <nav>
        <a href="${pageContext.request.contextPath}/dashboard">Inicio</a>
        <a href="${pageContext.request.contextPath}/cuentas">Mis cuentas</a>
        <a class="active" href="${pageContext.request.contextPath}/movimientos">Movimientos</a>
        <a href="${pageContext.request.contextPath}/conversion">Conversión monetaria</a>
        <a href="${pageContext.request.contextPath}/pago-qr">Pagar mediante QR</a>
        <a href="${pageContext.request.contextPath}/pagos/historial">Historial QR</a>
        <a href="${pageContext.request.contextPath}/agencias.jsp">Agencias y rutas</a>
        <% if ("ADMIN".equals(rol)) { %>
            <a href="${pageContext.request.contextPath}/admin/qr">Admin QR</a>
        <% } %>
        <a class="logout-link" href="${pageContext.request.contextPath}/logout">Cerrar sesión</a>
    </nav>

    <section class="card">
        <form method="GET" action="${pageContext.request.contextPath}/movimientos" style="display:flex; gap:12px; align-items:flex-end; flex-wrap:wrap;">
            <div style="flex:1; min-width:240px;">
                <label for="idCuenta">Filtrar por cuenta:</label>
                <select id="idCuenta" name="idCuenta" style="margin-bottom:0;">
                    <option value="">Todas mis cuentas</option>
                    <% if (cuentas != null) {
                           for (Cuenta c : cuentas) {
                               boolean selected = cuentaSel != null && cuentaSel.getIdCuenta().equals(c.getIdCuenta()); %>
                        <option value="<%= c.getIdCuenta() %>" <%= selected ? "selected" : "" %>>
                            <%= HtmlUtil.escape(c.getNumeroCuenta()) %> - <%= HtmlUtil.escape(c.getTipo()) %> (Saldo: <%= c.getMoneda() %> <%= c.getSaldo() %>)
                        </option>
                    <%     }
                       } %>
                </select>
            </div>
            <button type="submit">Filtrar</button>
        </form>
    </section>

    <section class="card">
        <h2>
            <%= cuentaSel != null
                ? "Movimientos de la cuenta " + HtmlUtil.escape(cuentaSel.getNumeroCuenta())
                : "Todos los movimientos registrados" %>
        </h2>
        <table>
            <thead>
                <tr>
                    <th>Fecha</th>
                    <th>Tipo</th>
                    <th>Descripción</th>
                    <th>Valor</th>
                    <th>Saldo Resultante</th>
                </tr>
            </thead>
            <tbody>
            <% if (movimientos != null && !movimientos.isEmpty()) {
                   for (Movimiento m : movimientos) {
                       boolean esEntrada = "DEPOSITO".equals(m.getTipo()) || "PAGO_QR_ENTRADA".equals(m.getTipo()); %>
                <tr>
                    <td><%= m.getFecha() != null ? m.getFecha().format(fmt) : "" %></td>
                    <td>
                        <span class="badge <%= esEntrada ? "badge-in" : "badge-out" %>">
                            <%= HtmlUtil.escape(m.getTipo()) %>
                        </span>
                    </td>
                    <td><%= HtmlUtil.escape(m.getDescripcion()) %></td>
                    <td><strong><%= esEntrada ? "+" : "-" %><%= m.getValor() %></strong></td>
                    <td><%= m.getSaldoResultante() %></td>
                </tr>
            <%     }
               } else { %>
                <tr>
                    <td colspan="5" style="text-align:center;">No existen movimientos registrados.</td>
                </tr>
            <% } %>
            </tbody>
        </table>
    </section>
</main>
</body>
</html>
