<%@ page contentType="text/html;charset=UTF-8" pageEncoding="UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="fmt" uri="jakarta.tags.fmt" %>
<c:set var="seccion" value="historial"/>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Historial de pagos - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<%@ include file="_cabecera.jspf" %>
<main>
    <h1>Historial de pagos QR</h1>
    <p class="sub">Pagos realizados con sus cuentas mediante códigos QR.</p>
    <section class="card">
        <c:choose>
            <c:when test="${empty pagos}"><p class="nota">No hay pagos QR registrados.</p></c:when>
            <c:otherwise>
                <table>
                    <thead><tr><th>Referencia</th><th>Establecimiento</th><th>Cuenta</th><th class="num">Importe</th>
                        <th>Moneda</th><th>Fecha</th><th>Estado</th></tr></thead>
                    <tbody>
                    <c:forEach var="p" items="${pagos}">
                        <tr>
                            <td><c:choose>
                                <c:when test="${p.estado == 'CONFIRMADO'}"><a href="${ctx}/pago/comprobante?referencia=${p.referencia}"><code>${p.referencia}</code></a></c:when>
                                <c:otherwise><code>${p.referencia}</code></c:otherwise>
                            </c:choose></td>
                            <td><c:out value="${p.establecimiento}"/></td>
                            <td>${p.cuentaOrigen}</td>
                            <td class="num"><fmt:formatNumber value="${p.importe}" pattern="#,##0.00"/></td>
                            <td>${p.moneda}</td>
                            <td>${p.fechaPago}</td>
                            <td><span class="estado ${p.estado}">${p.estado}</span></td>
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
