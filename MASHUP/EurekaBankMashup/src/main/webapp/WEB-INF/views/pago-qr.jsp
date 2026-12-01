<%@ page contentType="text/html;charset=UTF-8" %>
<%@ page import="java.util.List" %>
<%@ page import="com.eurekabank.model.CodigoQR" %>
<%@ page import="com.eurekabank.config.HtmlUtil" %>
<%
    List<CodigoQR> codigosDemo = (List<CodigoQR>) request.getAttribute("codigosDemo");
    String rol = (String) session.getAttribute("rol");
%>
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
<main>
    <header>
        <div>
            <h1>Pagos mediante Códigos QR</h1>
            <p>Escanee el código QR del establecimiento comercial o ingrese su identificador</p>
        </div>
    </header>

    <nav>
        <a href="${pageContext.request.contextPath}/dashboard">Inicio</a>
        <a href="${pageContext.request.contextPath}/cuentas">Mis cuentas</a>
        <a href="${pageContext.request.contextPath}/movimientos">Movimientos</a>
        <a href="${pageContext.request.contextPath}/conversion">Conversión monetaria</a>
        <a class="active" href="${pageContext.request.contextPath}/pago-qr">Pagar mediante QR</a>
        <a href="${pageContext.request.contextPath}/pagos/historial">Historial QR</a>
        <a href="${pageContext.request.contextPath}/agencias.jsp">Agencias y rutas</a>
        <% if ("ADMIN".equals(rol)) { %>
            <a href="${pageContext.request.contextPath}/admin/qr">Admin QR</a>
        <% } %>
        <a class="logout-link" href="${pageContext.request.contextPath}/logout">Cerrar sesión</a>
    </nav>

    <div class="grid-2">
        <section class="card">
            <h2>1. Escanear código QR con cámara</h2>
            <p>Coloque el código QR del establecimiento frente a la cámara de su dispositivo (o suba una imagen QR).</p>
            <div id="reader" style="max-width:420px;"></div>
            <p id="mensaje" style="color:#b91c1c; font-weight:600;"></p>
        </section>

        <section class="card">
            <h2>2. Introducir código QR manualmente</h2>
            <p>Puede ingresar únicamente el token UUID o la cadena completa <code>EUREKABANK|PAY|&lt;token&gt;</code>.</p>
            <form id="formManual">
                <label for="tokenManual">Token QR del establecimiento:</label>
                <input type="text" id="tokenManual"
                       placeholder="Ej. a3f15d8e-9a21-4e72-8d51-3c7f6b2a91d0" required>
                <button type="submit">Buscar establecimiento</button>
            </form>

            <% if (codigosDemo != null && !codigosDemo.isEmpty()) { %>
                <hr style="margin:22px 0; border:none; border-top:1px solid #e2e8f0;">
                <h3>Comercios habilitados para prueba rápida</h3>
                <% for (CodigoQR q : codigosDemo) { %>
                    <div style="border:1px solid #e2e8f0; border-radius:8px; padding:12px; margin-bottom:10px; background:#f8fafc;">
                        <strong><%= HtmlUtil.escape(q.getEstablecimiento().getNombre()) %></strong>
                        <div style="font-size:0.85rem; color:#475569;">
                            RUC: <%= HtmlUtil.escape(q.getEstablecimiento().getRuc()) %> |
                            <%= HtmlUtil.escape(q.getEstablecimiento().getDireccion()) %>
                        </div>
                        <div class="token-box"><%= HtmlUtil.escape(q.getToken()) %></div>
                        <a class="btn btn-sm btn-success"
                           href="${pageContext.request.contextPath}/pago/qr?token=<%= HtmlUtil.escape(q.getToken()) %>">
                            Simular escaneo de este comercio
                        </a>
                    </div>
                <% } %>
            <% } %>
        </section>
    </div>
</main>

<script>
const baseUrl = "${pageContext.request.contextPath}";

function procesarQR(contenido) {
    const limpio = (contenido || "").trim();
    const partes = limpio.split("|");
    if (partes.length !== 3 || partes[0] !== "EUREKABANK" || partes[1] !== "PAY") {
        document.getElementById("mensaje").innerText = "Código QR no válido (formato esperado: EUREKABANK|PAY|UUID)";
        return;
    }
    const token = partes[2].trim();
    window.location.href = baseUrl + "/pago/qr?token=" + encodeURIComponent(token);
}

try {
    if (typeof Html5QrcodeScanner !== "undefined") {
        const scanner = new Html5QrcodeScanner("reader", {
            fps: 10,
            qrbox: { width: 250, height: 250 }
        });
        scanner.render(
            (decodedText) => {
                scanner.clear();
                procesarQR(decodedText);
            },
            () => {}
        );
    }
} catch (err) {
    document.getElementById("mensaje").innerText =
        "No fue posible iniciar la cámara. Puede ingresar el código manualmente.";
}

document.getElementById("formManual").addEventListener("submit", function(e) {
    e.preventDefault();
    const entrada = document.getElementById("tokenManual").value.trim();
    if (entrada.startsWith("EUREKABANK|PAY|")) {
        procesarQR(entrada);
    } else {
        procesarQR("EUREKABANK|PAY|" + entrada);
    }
});
</script>
</body>
</html>
