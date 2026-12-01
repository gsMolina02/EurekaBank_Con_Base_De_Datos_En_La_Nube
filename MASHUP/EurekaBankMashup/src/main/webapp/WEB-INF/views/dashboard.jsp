<%@ page contentType="text/html;charset=UTF-8" %>
<%@ page import="java.util.List" %>
<%@ page import="java.math.BigDecimal" %>
<%@ page import="com.eurekabank.model.Cliente" %>
<%@ page import="com.eurekabank.model.Cuenta" %>
<%@ page import="com.eurekabank.model.Conversion" %>
<%@ page import="com.eurekabank.config.HtmlUtil" %>
<%
    Cliente cliente = (Cliente) request.getAttribute("cliente");
    List<Cuenta> cuentas = (List<Cuenta>) request.getAttribute("cuentas");
    BigDecimal saldoTotalUsd = (BigDecimal) request.getAttribute("saldoTotalUsd");
    Conversion conversionDashboard = (Conversion) request.getAttribute("conversionDashboard");
    String avisoApi = (String) request.getAttribute("avisoApi");
    String rol = (String) session.getAttribute("rol");
%>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Dashboard - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<main>
    <header>
        <div>
            <h1>EurekaBank Mashup</h1>
            <p>Plataforma bancaria integrada con APIs REST, Pagos QR y Geolocalización</p>
        </div>
        <div class="user-badge">
            <%= cliente != null ? HtmlUtil.escape(cliente.getNombreCompleto()) : "" %>
            (<%= HtmlUtil.escape(rol) %>)
        </div>
    </header>

    <nav>
        <a class="active" href="${pageContext.request.contextPath}/dashboard">Inicio</a>
        <a href="${pageContext.request.contextPath}/cuentas">Mis cuentas</a>
        <a href="${pageContext.request.contextPath}/movimientos">Movimientos</a>
        <a href="${pageContext.request.contextPath}/conversion">Conversión monetaria</a>
        <a href="${pageContext.request.contextPath}/pago-qr">Pagar mediante QR</a>
        <a href="${pageContext.request.contextPath}/pagos/historial">Historial QR</a>
        <a href="${pageContext.request.contextPath}/agencias.jsp">Agencias y rutas</a>
        <% if ("ADMIN".equals(rol)) { %>
            <a href="${pageContext.request.contextPath}/admin/qr">Admin QR</a>
        <% } %>
        <a class="logout-link" href="${pageContext.request.contextPath}/logout">Cerrar sesión</a>
    </nav>

    <% if (avisoApi != null) { %>
        <div class="alert alert-info"><%= HtmlUtil.escape(avisoApi) %></div>
    <% } %>

    <section class="card">
        <h2>Resumen financiero (Mashup MySQL + Frankfurter API)</h2>
        <div class="grid-3">
            <div class="stat-card">
                <div class="stat-label">Titular</div>
                <div class="stat-value" style="font-size:1.25rem;">
                    <%= cliente != null ? HtmlUtil.escape(cliente.getNombreCompleto()) : "" %>
                </div>
                <div class="stat-sub">
                    ID: <%= cliente != null ? HtmlUtil.escape(cliente.getIdentificacion()) : "" %> |
                    <%= cliente != null ? HtmlUtil.escape(cliente.getCorreo()) : "" %>
                </div>
            </div>

            <div class="stat-card">
                <div class="stat-label">Saldo Total Disponible (MySQL)</div>
                <div class="stat-value">USD <%= saldoTotalUsd != null ? saldoTotalUsd : "0.00" %></div>
                <div class="stat-sub">
                    Cuentas activas registradas: <%= cuentas != null ? cuentas.size() : 0 %>
                </div>
            </div>

            <div class="stat-card accent">
                <div class="stat-label">Equivalente en Euros (Frankfurter API)</div>
                <% if (conversionDashboard != null) { %>
                    <div class="stat-value">EUR <%= conversionDashboard.getImporteConvertido() %></div>
                    <div class="stat-sub">
                        Tasa: 1 USD = <%= conversionDashboard.getTasa() %> EUR
                        (Ref: <%= HtmlUtil.escape(conversionDashboard.getFechaReferencia()) %>)
                    </div>
                <% } else { %>
                    <div class="stat-value" style="font-size:1.1rem;">No disponible</div>
                    <div class="stat-sub">Consulte el conversor monetario</div>
                <% } %>
            </div>
        </div>
    </section>

    <div class="grid-2">
        <section class="card">
            <h3>Mis cuentas bancarias</h3>
            <table>
                <thead>
                    <tr>
                        <th>Número</th>
                        <th>Tipo</th>
                        <th>Saldo</th>
                        <th>Estado</th>
                    </tr>
                </thead>
                <tbody>
                <% if (cuentas != null) {
                       for (Cuenta c : cuentas) { %>
                    <tr>
                        <td><%= HtmlUtil.escape(c.getNumeroCuenta()) %></td>
                        <td><%= HtmlUtil.escape(c.getTipo()) %></td>
                        <td><strong><%= HtmlUtil.escape(c.getMoneda()) %> <%= c.getSaldo() %></strong></td>
                        <td><span class="badge badge-ok"><%= HtmlUtil.escape(c.getEstado()) %></span></td>
                    </tr>
                <%     }
                   } %>
                </tbody>
            </table>
            <p style="margin-top:14px;">
                <a class="btn btn-sm" href="${pageContext.request.contextPath}/cuentas">Operar cuentas (Depósitos / Retiros)</a>
            </p>
        </section>

        <section class="card">
            <h3>Módulos del Mashup Web</h3>
            <ul>
                <li><strong>Core Bancario (MySQL + Hibernate ORM):</strong> cuentas, saldos, depósitos, retiros y movimientos.</li>
                <li><strong>Conversión Monetaria (Frankfurter REST API):</strong> consulta de tasas reales y saldo equivalente.</li>
                <li><strong>Pagos QR (ZXing + html5-qrcode + ACID):</strong> escaneo o ingreso de token, confirmación y comprobante.</li>
                <li><strong>Localizador de Agencias (Leaflet + OSM + OSRM):</strong> GPS, mapa interactivo y cálculo de mejor ruta.</li>
            </ul>
            <div style="display:flex; gap:10px; flex-wrap:wrap; margin-top:16px;">
                <a class="btn btn-success btn-sm" href="${pageContext.request.contextPath}/pago-qr">Pagar con QR</a>
                <a class="btn btn-sm" href="${pageContext.request.contextPath}/conversion">Convertir monedas</a>
                <a class="btn btn-secondary btn-sm" href="${pageContext.request.contextPath}/agencias.jsp">Buscar agencia cercana</a>
            </div>
        </section>
    </div>
</main>
</body>
</html>
