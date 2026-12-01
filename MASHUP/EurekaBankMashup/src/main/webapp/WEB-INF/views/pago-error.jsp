<%@ page contentType="text/html;charset=UTF-8" %>
<%@ page import="com.eurekabank.config.HtmlUtil" %>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Error en Pago QR - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<main>
    <section class="card" style="max-width:560px; margin:48px auto; text-align:center;">
        <h1 style="color:#b91c1c; margin-top:0;">No se pudo completar el pago</h1>
        <div class="alert alert-error">
            <%= HtmlUtil.escape(request.getAttribute("mensajeError")) %>
        </div>
        <p>Si hubo un error durante la transacción, el sistema aplicó rollback automático para proteger su saldo.</p>
        <div style="display:flex; gap:10px; justify-content:center; margin-top:20px;">
            <a class="btn" href="${pageContext.request.contextPath}/pago-qr">Intentar nuevamente</a>
            <a class="btn btn-secondary" href="${pageContext.request.contextPath}/dashboard">Volver al inicio</a>
        </div>
    </section>
</main>
</body>
</html>
