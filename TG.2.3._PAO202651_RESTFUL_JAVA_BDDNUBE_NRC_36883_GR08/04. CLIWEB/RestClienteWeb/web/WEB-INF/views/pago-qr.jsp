<%@ page contentType="text/html;charset=UTF-8" pageEncoding="UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<c:set var="seccion" value="pago"/>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Pagos QR - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
    <script src="https://unpkg.com/html5-qrcode@2.3.8/html5-qrcode.min.js"></script>
</head>
<body>
<%@ include file="_cabecera.jspf" %>
<main>
    <h1>Pagos mediante códigos QR</h1>
    <p class="sub">Escanee el código QR del establecimiento para pagar con una de sus cuentas EurekaBank.</p>
    <c:if test="${empty perfil.idCliente}">
        <div class="alerta aviso">Su usuario no tiene cuentas de cliente: no puede realizar pagos QR.</div>
    </c:if>
    <div class="rejilla">
        <section class="card">
            <h2>Escanear código QR</h2>
            <p class="nota">Coloque el código QR del establecimiento frente a la cámara de su dispositivo.
                La cámara requiere HTTPS, salvo en localhost, y su autorización.</p>
            <div id="reader" style="max-width:400px"></div>
            <p id="mensaje" class="err"></p>
        </section>
        <section class="card">
            <h2>También puede introducir el código manualmente</h2>
            <form id="formManual">
                <label for="tokenManual">Token del código QR:</label>
                <input type="text" id="tokenManual" placeholder="a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0" required>
                <button type="submit">Buscar establecimiento</button>
            </form>
        </section>
    </div>
</main>
<script>
    const baseUrl = "${ctx}";

    function procesarQR(contenido) {
        const partes = contenido.trim().split("|");
        if (partes.length !== 3 || partes[0] !== "EUREKABANK" || partes[1] !== "PAY") {
            document.getElementById("mensaje").innerText = "Código QR no válido";
            return;
        }
        window.location.href = baseUrl + "/pago/qr?token=" + encodeURIComponent(partes[2]);
    }

    if (window.Html5QrcodeScanner) {
        const scanner = new Html5QrcodeScanner("reader", { fps: 10, qrbox: { width: 250, height: 250 } });
        scanner.render((decodedText) => { scanner.clear(); procesarQR(decodedText); }, () => {});
    } else {
        document.getElementById("mensaje").innerText =
            "No se pudo cargar el lector de QR. Introduzca el código manualmente.";
    }

    document.getElementById("formManual").addEventListener("submit", function (e) {
        e.preventDefault();
        const valor = document.getElementById("tokenManual").value.trim();
        procesarQR(valor.startsWith("EUREKABANK|") ? valor : "EUREKABANK|PAY|" + valor);
    });
</script>
</body>
</html>
