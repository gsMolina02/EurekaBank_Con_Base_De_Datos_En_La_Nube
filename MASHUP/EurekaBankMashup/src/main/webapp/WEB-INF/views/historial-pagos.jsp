<%@ page contentType="text/html;charset=UTF-8" %>
<%@ page import="java.util.List" %>
<%@ page import="java.time.format.DateTimeFormatter" %>
<%@ page import="java.net.URLEncoder" %>
<%@ page import="java.nio.charset.StandardCharsets" %>
<%@ page import="com.eurekabank.model.Pago" %>
<%@ page import="com.eurekabank.config.HtmlUtil" %>
<%
    List<Pago> pagos = (List<Pago>) request.getAttribute("pagos");
    DateTimeFormatter fmt = DateTimeFormatter.ofPattern("yyyy-MM-dd HH:mm:ss");
    String rol = (String) session.getAttribute("rol");
%>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Historial de Pagos QR - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<main>
    <header>
        <div>
            <h1>Historial de Pagos QR</h1>
            <p>Consulta de pagos electrónicos realizados a establecimientos comerciales</p>
        </div>
    </header>

    <nav>
        <a href="${pageContext.request.contextPath}/dashboard">Inicio</a>
        <a href="${pageContext.request.contextPath}/cuentas">Mis cuentas</a>
        <a href="${pageContext.request.contextPath}/movimientos">Movimientos</a>
        <a href="${pageContext.request.contextPath}/conversion">Conversión monetaria</a>
        <a href="${pageContext.request.contextPath}/pago-qr">Pagar mediante QR</a>
        <a class="active" href="${pageContext.request.contextPath}/pagos/historial">Historial QR</a>
        <a href="${pageContext.request.contextPath}/agencias.jsp">Agencias y rutas</a>
        <% if ("ADMIN".equals(rol)) { %>
            <a href="${pageContext.request.contextPath}/admin/qr">Admin QR</a>
        <% } %>
        <a class="logout-link" href="${pageContext.request.contextPath}/logout">Cerrar sesión</a>
    </nav>

    <section class="card">
        <h2>Pagos realizados</h2>
        <table>
            <thead>
                <tr>
                    <th>Referencia</th>
                    <th>Establecimiento</th>
                    <th>Cuenta Origen</th>
                    <th>Importe</th>
                    <th>Fecha</th>
                    <th>Estado</th>
                    <th>Comprobante</th>
                </tr>
            </thead>
            <tbody>
            <% if (pagos != null && !pagos.isEmpty()) {
                   for (Pago p : pagos) { %>
                <tr>
                    <td><code><%= HtmlUtil.escape(p.getReferencia()) %></code></td>
                    <td><%= HtmlUtil.escape(p.getEstablecimiento().getNombre()) %></td>
                    <td><%= HtmlUtil.escape(p.getCuentaOrigen().getNumeroCuenta()) %></td>
                    <td><strong><%= HtmlUtil.escape(p.getMoneda()) %> <%= p.getImporte() %></strong></td>
                    <td><%= p.getFechaPago() != null ? p.getFechaPago().format(fmt) : "" %></td>
                    <td><span class="badge badge-ok"><%= HtmlUtil.escape(p.getEstado()) %></span></td>
                    <td>
                        <a class="btn btn-sm"
                           href="${pageContext.request.contextPath}/pago/comprobante?referencia=<%= URLEncoder.encode(p.getReferencia(), StandardCharsets.UTF_8) %>">
                            Ver recibo
                        </a>
                    </td>
                </tr>
            <%     }
               } else { %>
                <tr>
                    <td colspan="7" style="text-align:center;">Aún no ha realizado pagos mediante códigos QR.</td>
                </tr>
            <% } %>
            </tbody>
        </table>
    </section>
</main>
</body>
</html>
