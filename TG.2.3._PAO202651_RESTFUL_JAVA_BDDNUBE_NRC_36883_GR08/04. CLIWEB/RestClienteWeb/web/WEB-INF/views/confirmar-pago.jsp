<%@ page contentType="text/html;charset=UTF-8" pageEncoding="UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<%@ taglib prefix="fmt" uri="jakarta.tags.fmt" %>
<c:set var="seccion" value="pago"/>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Confirmar pago QR - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<%@ include file="_cabecera.jspf" %>
<main>
    <h1>Confirmación de pago</h1>
    <p class="sub">Revise el establecimiento y el importe antes de confirmar.</p>
    <div class="rejilla">
        <section class="card">
            <h2>Establecimiento receptor</h2>
            <h3><c:out value="${establecimiento.nombre}"/></h3>
            <div class="dato"><span>RUC</span><b><c:out value="${establecimiento.ruc}"/></b></div>
            <div class="dato"><span>Dirección</span><b><c:out value="${establecimiento.direccion}"/></b></div>
            <div class="dato"><span>Teléfono</span><b><c:out value="${establecimiento.telefono}"/></b></div>
        </section>
        <section class="card">
            <h2>Datos de la operación</h2>
            <form method="POST" action="${ctx}/pago/confirmar" id="formPago">
                <input type="hidden" name="csrf" value="${sessionScope.CSRF_TOKEN}">
                <input type="hidden" name="token" value="<c:out value='${token}'/>">
                <input type="hidden" name="claveIdempotencia" value="<c:out value='${claveIdempotencia}'/>">
                <label for="idCuenta">Cuenta de origen:</label>
                <select name="idCuenta" id="idCuenta" required>
                    <c:forEach var="cu" items="${cuentas}">
                        <option value="${cu.cuenta}">${cu.cuenta} - ${cu.moneda} - saldo <fmt:formatNumber value="${cu.saldo}" pattern="#,##0.00"/></option>
                    </c:forEach>
                </select>
                <label for="importe">Importe del pago (USD):</label>
                <input type="number" name="importe" id="importe" min="0.01" max="9999999999999.99" step="0.01" required>
                <p class="nota">Moneda: USD. El pago debita su cuenta y acredita al establecimiento en una sola transacción.</p>
                <button type="submit" id="btnPagar">Confirmar pago</button>
                <a href="${ctx}/pago-qr" class="boton gris">Cancelar</a>
            </form>
        </section>
    </div>
</main>
<script>
    // Evita el doble envío accidental; el servidor además controla la idempotencia.
    document.getElementById('formPago').addEventListener('submit', function () {
        const b = document.getElementById('btnPagar');
        b.disabled = true;
        b.textContent = 'Procesando...';
    });
</script>
</body>
</html>
