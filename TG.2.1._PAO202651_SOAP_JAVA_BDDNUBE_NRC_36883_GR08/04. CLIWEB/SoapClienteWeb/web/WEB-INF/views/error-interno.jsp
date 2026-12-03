<%@ page contentType="text/html;charset=UTF-8" pageEncoding="UTF-8" isErrorPage="true" %>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <title>Error - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<main>
    <section class="card comprobante">
        <h2>EurekaBank</h2>
        <div class="alerta error">Ocurrió un error inesperado. Intente nuevamente en unos minutos.</div>
        <a href="${pageContext.request.contextPath}/index.jsp" class="boton">Ir a Mis cuentas</a>
    </section>
</main>
</body>
</html>
