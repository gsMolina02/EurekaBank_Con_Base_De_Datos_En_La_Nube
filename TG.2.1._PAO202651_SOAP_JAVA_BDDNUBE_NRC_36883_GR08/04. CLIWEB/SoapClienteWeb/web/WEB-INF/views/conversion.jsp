<%@ page contentType="text/html;charset=UTF-8" pageEncoding="UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="fmt" uri="jakarta.tags.fmt" %>
<c:set var="seccion" value="conversion"/>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Conversión monetaria - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<%@ include file="_cabecera.jspf" %>
<main>
    <h1>Conversor monetario EurekaBank</h1>
    <p class="sub">Saldo de EurekaBank (MySQL) combinado con la tasa de referencia del servicio REST externo Frankfurter.</p>

    <c:if test="${not empty aviso}"><div class="alerta aviso"><c:out value="${aviso}"/></div></c:if>

    <div class="rejilla">
        <section class="card">
            <h2>Convertir</h2>
            <form method="POST" action="${ctx}/conversion">
                <input type="hidden" name="csrf" value="${sessionScope.CSRF_TOKEN}">
                <label for="cuenta">Importe a convertir:</label>
                <select name="cuenta" id="cuenta">
                    <option value="">Ingresar un importe</option>
                    <c:forEach var="cu" items="${cuentas}">
                        <option value="${cu.cuenta}" ${cuentaSel == cu.cuenta ? 'selected' : ''}>
                            Saldo de la cuenta ${cu.cuenta} (<fmt:formatNumber value="${cu.saldo}" pattern="#,##0.00"/> ${cu.moneda})
                        </option>
                    </c:forEach>
                </select>
                <div id="bloqueImporte">
                    <label for="importe">Importe:</label>
                    <input type="number" id="importe" name="importe" min="0" step="0.01" value="${cuentaSel == null || cuentaSel == '' ? importe : ''}">
                </div>
                <label for="origen">Moneda de origen:</label>
                <input id="origen" name="origen" list="monedas" maxlength="3" required value="${empty origen ? 'USD' : origen}">
                <label for="destino">Moneda de destino:</label>
                <input id="destino" name="destino" list="monedas" maxlength="3" required value="${empty destino ? 'EUR' : destino}">
                <datalist id="monedas">
                    <option value="USD">Dólar estadounidense</option>
                    <option value="EUR">Euro</option>
                    <option value="GBP">Libra esterlina</option>
                    <option value="JPY">Yen japonés</option>
                    <option value="CAD">Dólar canadiense</option>
                    <option value="CHF">Franco suizo</option>
                    <option value="MXN">Peso mexicano</option>
                    <option value="BRL">Real brasileño</option>
                    <option value="COP">Peso colombiano</option>
                    <option value="CNY">Yuan chino</option>
                </datalist>
                <button type="submit">Convertir</button>
            </form>
        </section>

        <section class="card">
            <h2>Resultado de conversión</h2>
            <c:choose>
                <c:when test="${not empty conversion}">
                    <div class="dato"><span>Importe</span>
                        <b><fmt:formatNumber value="${conversion.importe}" pattern="#,##0.00"/> <c:out value="${conversion.origen}"/></b></div>
                    <div class="dato"><span>Tasa de cambio</span>
                        <b>1 <c:out value="${conversion.origen}"/> = <c:out value="${conversion.tasa}"/> <c:out value="${conversion.destino}"/></b></div>
                    <div class="monto"><fmt:formatNumber value="${conversion.resultado}" pattern="#,##0.00"/> <c:out value="${conversion.destino}"/></div>
                    <p class="nota">
                        <c:choose>
                            <c:when test="${empty conversion.fecha}">Monedas iguales: se devuelve el importe original.</c:when>
                            <c:otherwise>Tasa de referencia del <b><c:out value="${conversion.fecha}"/></b> publicada por Frankfurter
                                (no es una cotización en tiempo real). Cálculo realizado en Java con BigDecimal.</c:otherwise>
                        </c:choose>
                    </p>
                </c:when>
                <c:when test="${not empty importe}">
                    <div class="dato"><span>Importe consultado</span>
                        <b><fmt:formatNumber value="${importe}" pattern="#,##0.00"/> <c:out value="${origen}"/></b></div>
                    <p class="nota">No se pudo calcular el equivalente.</p>
                </c:when>
                <c:otherwise><p class="nota">Elija el importe y las monedas, y presione «Convertir».</p></c:otherwise>
            </c:choose>
        </section>
    </div>

    <section class="card">
        <h2>Mis cuentas</h2>
        <c:choose>
            <c:when test="${empty cuentas}"><p class="nota">Su usuario no tiene cuentas de cliente en EurekaBank.</p></c:when>
            <c:otherwise>
                <table>
                    <thead><tr><th>Número</th><th>Titular</th><th>Moneda</th><th>Estado</th><th class="num">Saldo</th></tr></thead>
                    <tbody>
                    <c:forEach var="cu" items="${cuentas}">
                        <tr><td>${cu.cuenta}</td><td><c:out value="${cu.cliente}"/></td><td>${cu.moneda}</td>
                            <td><span class="estado">${cu.estado}</span></td>
                            <td class="num"><fmt:formatNumber value="${cu.saldo}" pattern="#,##0.00"/></td></tr>
                    </c:forEach>
                    </tbody>
                </table>
            </c:otherwise>
        </c:choose>
    </section>
</main>
<script>
    // Si se convierte el saldo de una cuenta, la moneda de origen es la de esa cuenta (USD).
    const combo = document.getElementById('cuenta');
    function actualizar() {
        const porCuenta = combo.value !== '';
        document.getElementById('bloqueImporte').style.display = porCuenta ? 'none' : '';
        document.getElementById('importe').required = !porCuenta;
        document.getElementById('origen').readOnly = porCuenta;
        if (porCuenta) { document.getElementById('origen').value = 'USD'; }
    }
    combo.addEventListener('change', actualizar);
    actualizar();
</script>
</body>
</html>
