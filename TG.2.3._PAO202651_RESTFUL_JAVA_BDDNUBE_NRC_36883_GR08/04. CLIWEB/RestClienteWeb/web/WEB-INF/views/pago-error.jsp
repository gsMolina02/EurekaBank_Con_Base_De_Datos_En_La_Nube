<%@ page contentType="text/html;charset=UTF-8" pageEncoding="UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Aviso - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<%@ include file="_cabecera.jspf" %>
<main>
    <section class="card comprobante">
        <h2>No se pudo completar la operación</h2>
        <div class="alerta error"><c:out value="${mensaje}"/></div>
        <c:if test="${not empty detalle}"><p>Motivo: <b><c:out value="${detalle}"/></b></p></c:if>
        <a href="${ctx}/pago-qr" class="boton">Volver a Pagos QR</a>
        <a href="${ctx}/index.jsp" class="boton gris">Ir a Mis cuentas</a>
    </section>
</main>
</body>
</html>
