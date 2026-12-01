<%@ page contentType="text/html;charset=UTF-8" %>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <title>EurekaBank - Localizar agencias y mejor ruta</title>
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/leaflet@1.9.4/dist/leaflet.css">
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/mapa.css">
</head>
<body>
<header>
    <div>
        <h1>EurekaBank — Localizador de Agencias</h1>
        <p>Mashup Web: MySQL + Leaflet + OpenStreetMap + Geolocation API + OSRM</p>
    </div>
    <div class="header-links">
        <% if (session != null && session.getAttribute("clienteId") != null) { %>
            <a href="${pageContext.request.contextPath}/dashboard">Volver al Dashboard</a>
            <a href="${pageContext.request.contextPath}/cuentas">Mis Cuentas</a>
            <a href="${pageContext.request.contextPath}/pago-qr">Pagos QR</a>
        <% } else { %>
            <a href="${pageContext.request.contextPath}/login">Iniciar sesión</a>
        <% } %>
    </div>
</header>

<main>
    <section class="panel">
        <h3>1. Mi ubicación actual</h3>
        <button id="btnUbicacion" type="button">Obtener mi ubicación actual (GPS)</button>
        <p id="estadoUbicacion" class="estado">
            Presione el botón de GPS o haga clic directamente en el mapa para fijar su punto de partida.
        </p>

        <div class="manual-coords">
            <small>O ingrese coordenadas manualmente (ej. Conocoto: -0.2910, -78.4770):</small>
            <div class="coord-row">
                <input type="number" id="latManual" step="0.000001" placeholder="Latitud">
                <input type="number" id="lngManual" step="0.000001" placeholder="Longitud">
            </div>
            <button id="btnManual" type="button" class="btn-sec">Fijar ubicación manual</button>
        </div>

        <hr>

        <h3>2. Seleccionar agencia bancaria</h3>
        <label for="agencia">Agencias activas (desde MySQL):</label>
        <select id="agencia">
            <option value="">Seleccione una agencia</option>
        </select>

        <div id="datosAgencia" class="datos-agencia"></div>

        <h3>3. Criterio de mejor ruta</h3>
        <label for="criterio">Criterio para seleccionar la ruta:</label>
        <select id="criterio">
            <option value="tiempo">Ruta más rápida (menor tiempo)</option>
            <option value="distancia">Ruta más corta (menor distancia)</option>
            <option value="equilibrada">Ruta equilibrada (tiempo + distancia)</option>
        </select>

        <button id="btnRutas" type="button" class="btn-primary">Calcular rutas alternativas (OSRM)</button>

        <h3>4. Rutas disponibles</h3>
        <div id="resultadosRutas"></div>
    </section>

    <section class="mapa">
        <div id="map"></div>
    </section>
</main>

<script>
    window.EUREKA_CONTEXT_PATH = "${pageContext.request.contextPath}";
</script>
<script src="https://cdn.jsdelivr.net/npm/leaflet@1.9.4/dist/leaflet.js"></script>
<script src="${pageContext.request.contextPath}/js/mapa.js"></script>
</body>
</html>
