<%@ page contentType="text/html;charset=UTF-8" %>
<%@ page import="java.time.format.DateTimeFormatter" %>
<%@ page import="com.eurekabank.model.Pago" %>
<%@ page import="com.eurekabank.config.HtmlUtil" %>
<%
    Pago pago = (Pago) request.getAttribute("pago");
    DateTimeFormatter fmt = DateTimeFormatter.ofPattern("yyyy-MM-dd HH:mm:ss");
%>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Comprobante de Pago - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<main>
    <section class="card receipt">
        <div style="text-align:center; margin-bottom:18px;">
            <span class="badge badge-ok" style="font-size:0.9rem; padding:6px 14px;">PAGO CONFIRMADO</span>
            <h1 style="margin:10px 0 4px; color:#123c69;">Comprobante Electrónico</h1>
            <p style="margin:0; color:#64748b;">EurekaBank — Pago mediante Código QR</p>
        </div>

        <div class="receipt-row">
            <span>Institución</span>
            <strong>EurekaBank</strong>
        </div>
        <div class="receipt-row">
            <span>Referencia</span>
            <strong><%= HtmlUtil.escape(pago.getReferencia()) %></strong>
        </div>
        <div class="receipt-row">
            <span>Cliente</span>
            <strong><%= HtmlUtil.escape(pago.getCliente().getNombreCompleto()) %></strong>
        </div>
        <div class="receipt-row">
            <span>Establecimiento</span>
            <strong><%= HtmlUtil.escape(pago.getEstablecimiento().getNombre()) %></strong>
        </div>
        <div class="receipt-row">
            <span>RUC Comercio</span>
            <strong><%= HtmlUtil.escape(pago.getEstablecimiento().getRuc()) %></strong>
        </div>
        <div class="receipt-row">
            <span>Cuenta de origen</span>
            <strong><%= HtmlUtil.escape(pago.getCuentaOrigen().getNumeroCuenta()) %></strong>
        </div>
        <div class="receipt-row">
            <span>Tipo de operación</span>
            <strong>Pago QR</strong>
        </div>
        <div class="receipt-row">
            <span>Importe pagado</span>
            <strong style="font-size:1.25rem; color:#15803d;">
                <%= HtmlUtil.escape(pago.getMoneda()) %> <%= pago.getImporte() %>
            </strong>
        </div>
        <div class="receipt-row">
            <span>Estado</span>
            <strong><%= HtmlUtil.escape(pago.getEstado()) %></strong>
        </div>
        <div class="receipt-row">
            <span>Fecha y hora</span>
            <strong><%= pago.getFechaPago() != null ? pago.getFechaPago().format(fmt) : "" %></strong>
        </div>

        <div class="no-print" style="display:flex; gap:10px; justify-content:center; margin-top:24px; flex-wrap:wrap;">
            <button type="button" onclick="window.print()">Imprimir comprobante</button>
            <a class="btn btn-secondary" href="${pageContext.request.contextPath}/pagos/historial">Historial de pagos</a>
            <a class="btn btn-secondary" href="${pageContext.request.contextPath}/dashboard">Volver al inicio</a>
        </div>
    </section>
</main>
</body>
</html>
