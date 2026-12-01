<%@ page contentType="text/html;charset=UTF-8" %>
<%@ page import="com.eurekabank.config.HtmlUtil" %>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Acceso - EurekaBank Mashup</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<div class="login-container">
    <h1 style="margin-top:0; color:#123c69;">EurekaBank</h1>
    <p style="margin-top:-8px; color:#64748b;">Portal Bancario Mashup Web (Java + MySQL + APIs)</p>

    <% if (request.getAttribute("error") != null) { %>
        <div class="alert alert-error">
            <%= HtmlUtil.escape(request.getAttribute("error")) %>
        </div>
    <% } %>

    <form method="POST" action="${pageContext.request.contextPath}/login">
        <label for="username">Usuario:</label>
        <input id="username" type="text" name="username" placeholder="Ej. monster" required autofocus>

        <label for="password">Contraseña:</label>
        <input id="password" type="password" name="password" placeholder="Ingrese su contraseña" required>

        <button type="submit" style="width:100%;">Iniciar sesión</button>
    </form>

    <hr style="margin:22px 0; border:none; border-top:1px solid #e2e8f0;">

    <div class="alert alert-info" style="font-size:0.86rem; margin-bottom:14px;">
        <strong>Credenciales de prueba:</strong><br>
        Cliente: <code>monster</code> / <code>eureka123</code><br>
        Administrador: <code>admin</code> / <code>admin123</code>
    </div>

    <a class="btn btn-secondary" style="width:100%; text-align:center;"
       href="${pageContext.request.contextPath}/agencias.jsp">
        Ver mapa de agencias EurekaBank
    </a>
</div>
</body>
</html>
