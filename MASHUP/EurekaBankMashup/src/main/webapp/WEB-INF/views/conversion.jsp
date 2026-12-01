<%@ page contentType="text/html;charset=UTF-8" %>
<%@ page import="java.util.List" %>
<%@ page import="com.eurekabank.model.Cuenta" %>
<%@ page import="com.eurekabank.model.Conversion" %>
<%@ page import="com.eurekabank.config.HtmlUtil" %>
<%
    List<Cuenta> cuentas = (List<Cuenta>) request.getAttribute("cuentas");
    Conversion conversion = (Conversion) request.getAttribute("conversion");
    Cuenta cuentaConsultada = (Cuenta) request.getAttribute("cuentaConsultada");
    String error = (String) request.getAttribute("error");
    String rol = (String) session.getAttribute("rol");
%>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Conversión Monetaria - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<main>
    <header>
        <div>
            <h1>Conversor Monetario EurekaBank</h1>
            <p>Mashup integrado con la API REST externa Frankfurter (api.frankfurter.dev)</p>
        </div>
    </header>

    <nav>
        <a href="${pageContext.request.contextPath}/dashboard">Inicio</a>
        <a href="${pageContext.request.contextPath}/cuentas">Mis cuentas</a>
        <a href="${pageContext.request.contextPath}/movimientos">Movimientos</a>
        <a class="active" href="${pageContext.request.contextPath}/conversion">Conversión monetaria</a>
        <a href="${pageContext.request.contextPath}/pago-qr">Pagar mediante QR</a>
        <a href="${pageContext.request.contextPath}/pagos/historial">Historial QR</a>
        <a href="${pageContext.request.contextPath}/agencias.jsp">Agencias y rutas</a>
        <% if ("ADMIN".equals(rol)) { %>
            <a href="${pageContext.request.contextPath}/admin/qr">Admin QR</a>
        <% } %>
        <a class="logout-link" href="${pageContext.request.contextPath}/logout">Cerrar sesión</a>
    </nav>

    <% if (error != null) { %>
        <div class="alert alert-error"><%= HtmlUtil.escape(error) %></div>
    <% } %>

    <% if (conversion != null) { %>
        <section class="card" style="border-left: 6px solid #0e7490;">
            <h2 style="margin-top:0;">Resultado de la Conversión (Informativa)</h2>
            <% if (cuentaConsultada != null) { %>
                <p><strong>Cuenta consultada (MySQL):</strong> <%= HtmlUtil.escape(cuentaConsultada.getNumeroCuenta()) %> (<%= HtmlUtil.escape(cuentaConsultada.getTipo()) %>)</p>
            <% } %>
            <div class="grid-3">
                <div class="stat-card">
                    <div class="stat-label">Importe Origen</div>
                    <div class="stat-value"><%= conversion.getImporte() %> <%= HtmlUtil.escape(conversion.getMonedaOrigen()) %></div>
                </div>
                <div class="stat-card accent">
                    <div class="stat-label">Saldo Equivalente</div>
                    <div class="stat-value"><%= conversion.getImporteConvertido() %> <%= HtmlUtil.escape(conversion.getMonedaDestino()) %></div>
                </div>
                <div class="stat-card">
                    <div class="stat-label">Tasa de Cambio (Frankfurter API)</div>
                    <div class="stat-value" style="font-size:1.3rem;">1 <%= HtmlUtil.escape(conversion.getMonedaOrigen()) %> = <%= conversion.getTasa() %> <%= HtmlUtil.escape(conversion.getMonedaDestino()) %></div>
                    <div class="stat-sub">Fecha de referencia: <%= HtmlUtil.escape(conversion.getFechaReferencia()) %></div>
                </div>
            </div>
        </section>
    <% } %>

    <div class="grid-2">
        <section class="card">
            <h2>Convertir saldo de mi cuenta (Mashup MySQL + API)</h2>
            <form method="POST" action="${pageContext.request.contextPath}/conversion">
                <label for="idCuenta">Seleccione su cuenta bancaria:</label>
                <select id="idCuenta" name="idCuenta" required>
                    <% if (cuentas != null) {
                           for (Cuenta c : cuentas) { %>
                        <option value="<%= c.getIdCuenta() %>">
                            <%= HtmlUtil.escape(c.getNumeroCuenta()) %> - <%= HtmlUtil.escape(c.getTipo()) %> (<%= HtmlUtil.escape(c.getMoneda()) %> <%= c.getSaldo() %>)
                        </option>
                    <%     }
                       } %>
                </select>

                <label for="destinoCuenta">Moneda de destino:</label>
                <select id="destinoCuenta" name="destino" required>
                    <option value="EUR">Euro (EUR)</option>
                    <option value="GBP">Libra Esterlina (GBP)</option>
                    <option value="JPY">Yen Japonés (JPY)</option>
                    <option value="CAD">Dólar Canadiense (CAD)</option>
                    <option value="MXN">Peso Mexicano (MXN)</option>
                    <option value="BRL">Real Brasileño (BRL)</option>
                    <option value="USD">Dólar Estadounidense (USD)</option>
                </select>

                <button type="submit">Calcular equivalente de saldo</button>
            </form>
        </section>

        <section class="card">
            <h2>Convertir importe personalizado</h2>
            <form method="POST" action="${pageContext.request.contextPath}/conversion">
                <label for="importe">Importe:</label>
                <input id="importe" type="number" name="importe" min="0" step="0.01" placeholder="Ej. 2500.00" required>

                <label for="origen">Moneda de origen:</label>
                <select id="origen" name="origen">
                    <option value="USD">Dólar (USD)</option>
                    <option value="EUR">Euro (EUR)</option>
                    <option value="GBP">Libra (GBP)</option>
                    <option value="CAD">Dólar Canadiense (CAD)</option>
                    <option value="MXN">Peso Mexicano (MXN)</option>
                </select>

                <label for="destino">Moneda de destino:</label>
                <select id="destino" name="destino">
                    <option value="EUR">Euro (EUR)</option>
                    <option value="USD">Dólar (USD)</option>
                    <option value="GBP">Libra (GBP)</option>
                    <option value="JPY">Yen Japonés (JPY)</option>
                    <option value="MXN">Peso Mexicano (MXN)</option>
                </select>

                <button type="submit">Convertir importe</button>
            </form>
        </section>
    </div>
</main>
</body>
</html>
