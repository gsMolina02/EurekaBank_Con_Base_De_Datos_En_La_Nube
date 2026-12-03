<%@ page contentType="text/html;charset=UTF-8" pageEncoding="UTF-8" %>
<%@ taglib prefix="c" uri="jakarta.tags.core" %>
<c:set var="seccion" value="agencias"/>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>EurekaBank - Localizar agencias</title>
    <link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css">
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/mapa.css">
</head>
<body>
<%@ include file="_cabecera.jspf" %>
<div class="mapa-contenedor">
    <section class="panel">
        <h3>Buscar una agencia</h3>
        <button id="btnUbicacion">Obtener mi ubicación actual</button>
        <p id="estadoUbicacion">Esperando ubicación del cliente...</p>
        <p class="nota">Si no autoriza la geolocalización, haga clic en el mapa para marcar su ubicación manualmente.</p>

        <label for="agencia">Seleccione una agencia:</label>
        <select id="agencia">
            <option value="">Seleccione una agencia</option>
        </select>

        <label for="criterio">Criterio para seleccionar la ruta:</label>
        <select id="criterio">
            <option value="tiempo">Ruta más rápida</option>
            <option value="distancia">Ruta más corta</option>
        </select>

        <button id="btnRutas">Calcular rutas</button>
        <div id="datosAgencia"></div>
        <h3>Rutas disponibles</h3>
        <div id="resultadosRutas"></div>
    </section>
    <section class="mapa">
        <div id="map"></div>
    </section>
</div>
<script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script>
<script src="${ctx}/js/mapa.js"></script>
</body>
</html>
