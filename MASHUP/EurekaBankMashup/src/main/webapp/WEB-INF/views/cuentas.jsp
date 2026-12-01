<%@ page contentType="text/html;charset=UTF-8" %>
<%@ page import="java.util.List" %>
<%@ page import="com.eurekabank.model.Cuenta" %>
<%@ page import="com.eurekabank.config.HtmlUtil" %>
<%
    List<Cuenta> cuentas = (List<Cuenta>) request.getAttribute("cuentas");
    String csrfToken = (String) request.getAttribute("csrfToken");
    String resultado = request.getParameter("resultado");
    String mensaje = request.getParameter("mensaje");
    String rol = (String) session.getAttribute("rol");
%>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Mis Cuentas - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<main>
    <header>
        <div>
            <h1>Mis Cuentas Bancarias</h1>
            <p>Consulta de saldos, depósitos y retiros con control transaccional</p>
        </div>
    </header>

    <nav>
        <a href="${pageContext.request.contextPath}/dashboard">Inicio</a>
        <a class="active" href="${pageContext.request.contextPath}/cuentas">Mis cuentas</a>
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

    <% if ("exito".equals(resultado)) { %>
        <div class="alert alert-success">Operación bancaria registrada correctamente.</div>
    <% } else if ("error".equals(resultado)) { %>
        <div class="alert alert-error">
            No se pudo completar la operación: <%= mensaje != null ? HtmlUtil.escape(mensaje) : "Datos inválidos o saldo insuficiente." %>
        </div>
    <% } %>

    <section class="card">
        <h2>Cuentas registradas</h2>
        <table>
            <thead>
                <tr>
                    <th>Número de Cuenta</th>
                    <th>Tipo</th>
                    <th>Saldo Disponible</th>
                    <th>Moneda</th>
                    <th>Estado</th>
                    <th>Acciones</th>
                </tr>
            </thead>
            <tbody>
            <% if (cuentas != null) {
                   for (Cuenta cuenta : cuentas) { %>
                <tr>
                    <td><%= HtmlUtil.escape(cuenta.getNumeroCuenta()) %></td>
                    <td><%= HtmlUtil.escape(cuenta.getTipo()) %></td>
                    <td><strong><%= cuenta.getSaldo() %></strong></td>
                    <td><%= HtmlUtil.escape(cuenta.getMoneda()) %></td>
                    <td><span class="badge badge-ok"><%= HtmlUtil.escape(cuenta.getEstado()) %></span></td>
                    <td>
                        <a class="btn btn-sm btn-secondary"
                           href="${pageContext.request.contextPath}/movimientos?idCuenta=<%= cuenta.getIdCuenta() %>">
                            Ver movimientos
                        </a>
                    </td>
                </tr>
            <%     }
               } %>
            </tbody>
        </table>
    </section>

    <section class="card">
        <h2>Registrar depósito o retiro</h2>
        <form method="POST" action="${pageContext.request.contextPath}/movimientos">
            <input type="hidden" name="csrfToken" value="<%= HtmlUtil.escape(csrfToken) %>">

            <div class="grid-3">
                <div>
                    <label for="idCuenta">Cuenta:</label>
                    <select id="idCuenta" name="idCuenta" required>
                        <% if (cuentas != null) {
                               for (Cuenta c : cuentas) { %>
                            <option value="<%= c.getIdCuenta() %>">
                                <%= HtmlUtil.escape(c.getNumeroCuenta()) %> (<%= HtmlUtil.escape(c.getTipo()) %> - <%= c.getMoneda() %> <%= c.getSaldo() %>)
                            </option>
                        <%     }
                           } %>
                    </select>
                </div>

                <div>
                    <label for="tipo">Tipo de operación:</label>
                    <select id="tipo" name="tipo" required>
                        <option value="DEPOSITO">Depósito</option>
                        <option value="RETIRO">Retiro</option>
                    </select>
                </div>

                <div>
                    <label for="valor">Valor (USD):</label>
                    <input id="valor" type="number" name="valor" min="0.01" step="0.01" placeholder="Ej. 100.00" required>
                </div>
            </div>

            <label for="descripcion">Descripción (opcional):</label>
            <input id="descripcion" type="text" name="descripcion" maxlength="200" placeholder="Ej. Depósito en ventanilla / Retiro cajero">

            <button type="submit">Ejecutar operación</button>
        </form>
    </section>
</main>
<script src="${pageContext.request.contextPath}/js/app.js"></script>
</body>
</html>
