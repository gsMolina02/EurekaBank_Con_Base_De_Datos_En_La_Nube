<%@ page contentType="text/html;charset=UTF-8" %>
<%@ page import="java.util.List" %>
<%@ page import="com.eurekabank.model.Establecimiento" %>
<%@ page import="com.eurekabank.model.Cuenta" %>
<%@ page import="com.eurekabank.config.HtmlUtil" %>
<%
    Establecimiento comercio = (Establecimiento) request.getAttribute("establecimiento");
    List<Cuenta> cuentas = (List<Cuenta>) request.getAttribute("cuentas");
    String token = (String) request.getAttribute("token");
    String clave = (String) request.getAttribute("claveIdempotencia");
    String csrfToken = (String) request.getAttribute("csrfToken");
%>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Confirmar Pago QR - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<main>
    <header>
        <div>
            <h1>Confirmación de Pago QR</h1>
            <p>Verifique cuidadosamente los datos del establecimiento antes de autorizar el débito</p>
        </div>
    </header>

    <section class="card" style="max-width:640px; margin:24px auto;">
        <h2>Establecimiento receptor</h2>
        <div class="stat-card accent" style="margin-bottom:18px;">
            <div class="stat-label">Comercio verificado en EurekaBank</div>
            <div class="stat-value" style="font-size:1.35rem;"><%= HtmlUtil.escape(comercio.getNombre()) %></div>
            <div class="stat-sub">
                <strong>RUC:</strong> <%= HtmlUtil.escape(comercio.getRuc()) %><br>
                <strong>Dirección:</strong> <%= HtmlUtil.escape(comercio.getDireccion()) %>
            </div>
        </div>

        <h2>Datos de la operación</h2>
        <form method="POST" action="${pageContext.request.contextPath}/pago/confirmar"
              data-confirm="¿Confirma que desea autorizar este pago QR?">
            <input type="hidden" name="csrfToken" value="<%= HtmlUtil.escape(csrfToken) %>">
            <input type="hidden" name="token" value="<%= HtmlUtil.escape(token) %>">
            <input type="hidden" name="claveIdempotencia" value="<%= HtmlUtil.escape(clave) %>">

            <label for="idCuenta">Cuenta de origen:</label>
            <select id="idCuenta" name="idCuenta" required>
                <% for (Cuenta cuenta : cuentas) { %>
                    <option value="<%= cuenta.getIdCuenta() %>">
                        <%= HtmlUtil.escape(cuenta.getNumeroCuenta()) %>
                        - <%= HtmlUtil.escape(cuenta.getTipo()) %>
                        - Saldo: <%= HtmlUtil.escape(cuenta.getMoneda()) %> <%= cuenta.getSaldo() %>
                    </option>
                <% } %>
            </select>

            <label for="importe">Importe del pago (USD):</label>
            <input id="importe" type="number" name="importe"
                   min="0.01" max="9999999999999.99" step="0.01" placeholder="Ej. 45.50" required>

            <p style="font-size:0.9rem; color:#475569;">
                Al confirmar, EurekaBank debitará el importe indicado de su cuenta seleccionada y lo acreditará
                en la cuenta comercial del establecimiento mediante una transacción atómica (ACID).
            </p>

            <div style="display:flex; gap:10px;">
                <button type="submit" class="btn-success">Confirmar pago</button>
                <a class="btn btn-secondary" href="${pageContext.request.contextPath}/pago-qr">Cancelar</a>
            </div>
        </form>
    </section>
</main>
<script src="${pageContext.request.contextPath}/js/app.js"></script>
</body>
</html>
