<%@ page contentType="text/html;charset=UTF-8" pageEncoding="UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="fmt" uri="jakarta.tags.fmt" %>
<c:set var="seccion" value="historial"/>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Comprobante de pago - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<%@ include file="_cabecera.jspf" %>
<main>
    <section class="card comprobante">
        <div class="alerta ok">Pago realizado correctamente</div>
        <h2>EurekaBank · Comprobante electrónico</h2>
        <div class="monto"><c:out value="${pago.moneda}"/> <fmt:formatNumber value="${pago.importe}" pattern="#,##0.00"/></div>
        <div class="dato"><span>Institución</span><b>EurekaBank</b></div>
        <div class="dato"><span>Referencia</span><b><c:out value="${pago.referencia}"/></b></div>
        <div class="dato"><span>Cliente</span><b><c:out value="${pago.cliente}"/></b></div>
        <div class="dato"><span>Establecimiento</span><b><c:out value="${pago.establecimiento}"/></b></div>
        <div class="dato"><span>RUC</span><b><c:out value="${pago.rucEstablecimiento}"/></b></div>
        <div class="dato"><span>Tipo de operación</span><b><c:out value="${pago.tipoOperacion}"/></b></div>
        <div class="dato"><span>Cuenta de origen</span><b><c:out value="${pago.cuentaOrigen}"/></b></div>
        <div class="dato"><span>Estado</span><b><span class="estado ${pago.estado}"><c:out value="${pago.estado}"/></span></b></div>
        <div class="dato"><span>Fecha</span><b><c:out value="${pago.fechaPago}"/></b></div>
        <div class="no-imprimir">
            <button type="button" onclick="window.print()">Imprimir</button>
            <a href="${ctx}/pagos/historial" class="boton gris">Historial de pagos</a>
        </div>
    </section>
</main>
</body>
</html>
