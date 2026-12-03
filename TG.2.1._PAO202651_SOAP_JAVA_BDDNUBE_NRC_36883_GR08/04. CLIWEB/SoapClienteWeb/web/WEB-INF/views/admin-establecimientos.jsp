<%@ page contentType="text/html;charset=UTF-8" pageEncoding="UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="fmt" uri="jakarta.tags.fmt" %>
<c:set var="seccion" value="admin"/>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Administración QR - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<%@ include file="_cabecera.jspf" %>
<main>
    <h1>Administración de pagos QR</h1>
    <p class="sub">Registrar establecimientos (RF11), generar sus códigos QR (RF12) y anular pagos (RF21).</p>

    <c:if test="${not empty resultado}">
        <div class="alerta ${resultado.exito == 'true' ? 'ok' : 'error'}"><c:out value="${resultado.mensaje}"/></div>
    </c:if>

    <section class="card">
        <h2>Establecimientos</h2>
        <table>
            <thead><tr><th>Id</th><th>Nombre</th><th>RUC</th><th>Cuenta receptora</th><th>Estado</th><th>QR</th><th></th></tr></thead>
            <tbody>
            <c:forEach var="e" items="${establecimientos}">
                <tr>
                    <td>${e.idEstablecimiento}</td>
                    <td><c:out value="${e.nombre}"/><br><small class="nota"><c:out value="${e.direccion}"/></small></td>
                    <td>${e.ruc}</td><td>${e.cuentaReceptora}</td>
                    <td><span class="estado ${e.estado}">${e.estado}</span></td>
                    <td><c:if test="${not empty e.idQR}"><a href="${ctx}/qr/imagen?id=${e.idQR}" target="_blank">Ver QR #${e.idQR}</a></c:if></td>
                    <td>
                        <form method="POST" action="${ctx}/admin/establecimientos">
                            <input type="hidden" name="csrf" value="${sessionScope.CSRF_TOKEN}">
                            <input type="hidden" name="accion" value="generarQR">
                            <input type="hidden" name="idEstablecimiento" value="${e.idEstablecimiento}">
                            <button type="submit" class="chico">Generar QR</button>
                        </form>
                    </td>
                </tr>
            </c:forEach>
            </tbody>
        </table>
    </section>

    <div class="rejilla">
        <section class="card">
            <h2>Registrar establecimiento</h2>
            <form method="POST" action="${ctx}/admin/establecimientos">
                <input type="hidden" name="csrf" value="${sessionScope.CSRF_TOKEN}">
                <input type="hidden" name="accion" value="registrar">
                <label>Nombre:</label><input name="nombre" required maxlength="120">
                <label>RUC (13 dígitos):</label><input name="ruc" required pattern="[0-9]{13}" maxlength="13">
                <label>Dirección:</label><input name="direccion" maxlength="200">
                <label>Teléfono:</label><input name="telefono" maxlength="20">
                <label>Correo:</label><input name="correo" type="email" maxlength="120">
                <label>Cuenta receptora (8 dígitos, debe existir y estar activa):</label>
                <input name="cuentaReceptora" required pattern="[0-9]{8}" maxlength="8">
                <button type="submit">Registrar y generar QR</button>
            </form>
        </section>
        <section class="card">
            <h2>Códigos QR</h2>
            <c:forEach var="q" items="${codigos}">
                <div class="dato">
                    <span>#${q.idQR} · <c:out value="${q.establecimiento}"/><br><code>${q.contenido}</code></span>
                    <b><span class="estado ${q.estado}">${q.estado}</span>
                        <c:if test="${q.estado == 'ACTIVO'}"><br><a href="${ctx}/qr/imagen?id=${q.idQR}" target="_blank">Imagen</a></c:if></b>
                </div>
            </c:forEach>
        </section>
    </div>

    <section class="card">
        <h2>Pagos QR registrados</h2>
        <c:choose>
            <c:when test="${empty pagos}"><p class="nota">No hay pagos registrados.</p></c:when>
            <c:otherwise>
                <table>
                    <thead><tr><th>Referencia</th><th>Cliente</th><th>Establecimiento</th><th class="num">Importe</th><th>Fecha</th><th>Estado</th><th></th></tr></thead>
                    <tbody>
                    <c:forEach var="p" items="${pagos}">
                        <tr>
                            <td><code>${p.referencia}</code></td>
                            <td><c:out value="${p.cliente}"/><br><small class="nota">${p.cuentaOrigen}</small></td>
                            <td><c:out value="${p.establecimiento}"/></td>
                            <td class="num"><fmt:formatNumber value="${p.importe}" pattern="#,##0.00"/></td>
                            <td>${p.fechaPago}</td>
                            <td><span class="estado ${p.estado}">${p.estado}</span></td>
                            <td><c:if test="${p.estado == 'CONFIRMADO'}">
                                <form method="POST" action="${ctx}/admin/establecimientos"
                                      onsubmit="return confirm('¿Anular el pago ${p.referencia}? Se devolverá el importe al cliente.');">
                                    <input type="hidden" name="csrf" value="${sessionScope.CSRF_TOKEN}">
                                    <input type="hidden" name="accion" value="anular">
                                    <input type="hidden" name="referencia" value="${p.referencia}">
                                    <button type="submit" class="peligro">Anular</button>
                                </form>
                            </c:if></td>
                        </tr>
                    </c:forEach>
                    </tbody>
                </table>
            </c:otherwise>
        </c:choose>
    </section>
</main>
</body>
</html>
