// =============================================================================
// Encuentra tu agencia EurekaBank (taller MASHUP .NET, Parte Práctica Tres)
// Leaflet + OpenStreetMap + Geolocation API + OSRM Table (agencia más conveniente)
// + OSRM Route (rutas alternativas; la recomendada se resalta en verde).
// Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
// =============================================================================

const OSRM = "https://router.project-osrm.org";
const UBICACION_PRUEBA = { lat: -0.3125, lon: -78.4453 }; // ESPE Sangolquí

const mapa = L.map("mapa").setView([-0.1807, -78.4678], 12);
L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
    attribution: "&copy; OpenStreetMap contributors"
}).addTo(mapa);

let ubicacionCliente = null;
let marcadorCliente = null;
let marcadoresAgencias = [];
let capasRutas = [];

document.getElementById("btnUbicacion").addEventListener("click", obtenerUbicacion);
document.getElementById("btnBuscar").addEventListener("click", buscarAgencias);
document.getElementById("btnCampus").addEventListener("click", () => fijarUbicacion(UBICACION_PRUEBA.lat, UBICACION_PRUEBA.lon));

// Los datos que se insertan en HTML se escapan para prevenir inyección de contenido.
function esc(texto) {
    return String(texto ?? "").replace(/[&<>"']/g, c =>
        ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
}

function aviso(mensaje, tipo) {
    const colores = { error: "text-red-700", ok: "text-emerald-700", info: "text-gray-600" };
    const div = document.getElementById("aviso");
    div.className = "mt-3 text-sm font-semibold " + (colores[tipo] || colores.info);
    div.textContent = mensaje || "";
}

// Fetch con tiempo máximo: si OSRM no responde, la página no queda bloqueada.
async function fetchJson(url, ms = 12000) {
    const control = new AbortController();
    const t = setTimeout(() => control.abort(), ms);
    try {
        const r = await fetch(url, { signal: control.signal });
        if (!r.ok) throw new Error("HTTP " + r.status);
        return await r.json();
    } finally {
        clearTimeout(t);
    }
}

// ---------------------------------------------------------------- 6. Geolocalización

function obtenerUbicacion() {
    if (!navigator.geolocation) {
        aviso("El navegador no soporta geolocalización.", "error");
        return;
    }
    aviso("Solicitando permiso de ubicación...", "info");
    navigator.geolocation.getCurrentPosition(
        posicion => fijarUbicacion(posicion.coords.latitude, posicion.coords.longitude),
        () => aviso("No fue posible obtener su ubicación. Revise los permisos del navegador "
            + "(requiere HTTPS o localhost) o use la ubicación de prueba.", "error"),
        { enableHighAccuracy: true, timeout: 15000, maximumAge: 30000 }
    );
}

function fijarUbicacion(lat, lon) {
    ubicacionCliente = { lat, lon };
    if (marcadorCliente) mapa.removeLayer(marcadorCliente);
    marcadorCliente = L.circleMarker([lat, lon], { radius: 9, color: "#7c3aed", fillColor: "#a78bfa", fillOpacity: 0.9 })
        .addTo(mapa)
        .bindPopup("Usted se encuentra aquí")
        .openPopup();
    mapa.setView([lat, lon], 14);
    aviso("Ubicación detectada: " + lat.toFixed(5) + ", " + lon.toFixed(5), "ok");
}

// ---------------------------------------------------------------- 7. Agencias en el mapa

async function buscarAgencias() {
    if (!ubicacionCliente) {
        aviso("Primero debe detectar su ubicación.", "error");
        return;
    }
    let agencias;
    try {
        agencias = await fetchJson("/api/agencias");
    } catch (e) {
        aviso("No se pudieron consultar las agencias.", "error");
        return;
    }

    limpiarMarcadoresAgencias();
    agencias.forEach(agencia => {
        const marcador = L.marker([agencia.latitud, agencia.longitud]).addTo(mapa);
        const popup = document.createElement("div");
        popup.innerHTML = `<b>${esc(agencia.nombre)}</b><br>${esc(agencia.direccion)}<br>${esc(agencia.ciudad)}<br>`
            + `<small>${esc(agencia.horario)}</small><br>`;
        const boton = document.createElement("button");
        boton.textContent = "Ver rutas";
        boton.className = "mt-1 px-2 py-1 rounded bg-purple-600 text-white text-xs";
        boton.onclick = () => calcularRutas(agencia.idAgencia, agencia.latitud, agencia.longitud, agencia.nombre);
        popup.appendChild(boton);
        marcador.bindPopup(popup);
        marcadoresAgencias.push(marcador);
    });

    await buscarAgenciaMasConveniente(agencias);
}

function limpiarMarcadoresAgencias() {
    marcadoresAgencias.forEach(m => mapa.removeLayer(m));
    marcadoresAgencias = [];
}

// ---------------------------------------------------------------- 8. Agencia más conveniente (OSRM Table)

async function buscarAgenciaMasConveniente(agencias) {
    const contenedor = document.getElementById("resultados");
    if (!agencias.length) {
        contenedor.innerHTML = "<p class='text-sm text-gray-500'>No existen agencias activas.</p>";
        return;
    }

    const origen = `${ubicacionCliente.lon},${ubicacionCliente.lat}`;
    const destinos = agencias.map(a => `${a.longitud},${a.latitud}`);
    const url = `${OSRM}/table/v1/driving/${[origen, ...destinos].join(";")}`
        + `?sources=0&destinations=${agencias.map((_, i) => i + 1).join(";")}`
        + `&annotations=duration,distance`;

    let comparacion;
    try {
        const datos = await fetchJson(url);
        if (datos.code !== "Ok" || !datos.durations || !datos.durations[0]) throw new Error(datos.code);
        const duraciones = datos.durations[0];
        const distancias = datos.distances[0];
        comparacion = agencias.map((agencia, i) => ({ agencia, duracion: duraciones[i], distancia: distancias[i] }))
            .filter(x => x.duracion !== null)
            .sort((a, b) => a.duracion - b.duracion);
        aviso("Comparación calculada con OSRM Table (menor tiempo estimado de conducción).", "ok");
    } catch (e) {
        // ¿Qué pasa si OSRM no responde? Se informa al usuario y se ordena por distancia en línea recta.
        comparacion = agencias.map(agencia => ({
            agencia, duracion: null, distancia: distanciaLineal(ubicacionCliente, agencia)
        })).sort((a, b) => a.distancia - b.distancia);
        aviso("OSRM no respondió: las agencias se ordenan por distancia en línea recta (aproximada).", "error");
    }

    mostrarComparacion(comparacion);
    if (comparacion.length > 0) {
        const mejor = comparacion[0].agencia;
        await calcularRutas(mejor.idAgencia, mejor.latitud, mejor.longitud, mejor.nombre, true);
    }
}

function distanciaLineal(a, agencia) {
    const R = 6371000, rad = Math.PI / 180;
    const dLat = (agencia.latitud - a.lat) * rad, dLon = (agencia.longitud - a.lon) * rad;
    const h = Math.sin(dLat / 2) ** 2 + Math.cos(a.lat * rad) * Math.cos(agencia.latitud * rad) * Math.sin(dLon / 2) ** 2;
    return 2 * R * Math.asin(Math.sqrt(h));
}

// ---------------------------------------------------------------- 9. Comparación de agencias

function mostrarComparacion(comparacion) {
    const contenedor = document.getElementById("resultados");
    contenedor.innerHTML = "<h4 class='font-semibold text-gray-800'>Comparación de agencias</h4>";
    comparacion.forEach((item, index) => {
        const km = (item.distancia / 1000).toFixed(2);
        const tiempo = item.duracion === null ? "no disponible" : Math.round(item.duracion / 60) + " minutos";
        const div = document.createElement("div");
        div.className = "rounded-lg border p-3 " + (index === 0 ? "border-emerald-400 bg-emerald-50" : "border-gray-200");
        div.innerHTML = `
            <h5 class="font-bold text-sm">${index === 0 ? "⭐ Agencia recomendada" : "Agencia alternativa"}</h5>
            <b>${esc(item.agencia.nombre)}</b>
            <p class="text-xs text-gray-600">${esc(item.agencia.direccion)}, ${esc(item.agencia.ciudad)}</p>
            <p class="text-sm">Distancia estimada: ${km} km</p>
            <p class="text-sm">Tiempo estimado: ${tiempo}</p>`;
        const boton = document.createElement("button");
        boton.className = "mt-1 px-3 py-1 rounded border border-purple-600 text-purple-700 text-sm hover:bg-purple-50";
        boton.textContent = "Seleccionar agencia";
        boton.onclick = () => calcularRutas(item.agencia.idAgencia, item.agencia.latitud, item.agencia.longitud, item.agencia.nombre);
        div.appendChild(boton);
        contenedor.appendChild(div);
    });
}

// ---------------------------------------------------------------- 10. Rutas alternativas (OSRM Route)

async function calcularRutas(idAgencia, latDestino, lonDestino, nombreAgencia, conservarComparacion) {
    if (!ubicacionCliente) {
        aviso("Primero obtenga su ubicación.", "error");
        return;
    }
    capasRutas.forEach(capa => mapa.removeLayer(capa));
    capasRutas = [];

    const coordenadas = `${ubicacionCliente.lon},${ubicacionCliente.lat};${lonDestino},${latDestino}`;
    const url = `${OSRM}/route/v1/driving/${coordenadas}?alternatives=3&steps=true&geometries=geojson&overview=full`;

    let datos;
    try {
        datos = await fetchJson(url);
    } catch (e) {
        aviso("OSRM no respondió: no fue posible calcular las rutas hacia " + nombreAgencia + ". Intente más tarde.", "error");
        return;
    }
    if (datos.code !== "Ok" || !datos.routes || !datos.routes.length) {
        aviso("No se encontraron rutas disponibles hacia " + nombreAgencia + ".", "error");
        return;
    }

    const rutas = datos.routes;
    // Criterio de recomendación: menor tiempo estimado.
    const indiceMejor = rutas.reduce((mejor, ruta, i, arr) => ruta.duration < arr[mejor].duration ? i : mejor, 0);
    mostrarRutas(rutas, indiceMejor, nombreAgencia, conservarComparacion);
}

function mostrarRutas(rutas, indiceMejor, nombreAgencia, conservarComparacion) {
    const contenedor = document.getElementById("resultados");
    const bloque = document.createElement("div");
    bloque.id = "bloque-rutas";
    bloque.innerHTML = `<h4 class="font-semibold text-gray-800 mt-3">Destino: ${esc(nombreAgencia)}</h4>
        <p class="text-xs text-gray-600">Seleccione una de las rutas propuestas (${rutas.length}).</p>`;

    // Se dibujan primero las alternativas y al final la recomendada, para que quede encima.
    const orden = rutas.map((_, i) => i).sort((a, b) => (a === indiceMejor) - (b === indiceMejor));
    const capas = [];
    orden.forEach(index => {
        const esMejor = index === indiceMejor;
        capas[index] = L.geoJSON(rutas[index].geometry, {
            style: {
                color: esMejor ? "#14833b" : "#2878c7",
                weight: esMejor ? 7 : 4,
                opacity: esMejor ? 0.95 : 0.65,
                dashArray: esMejor ? null : "8 8"
            }
        }).addTo(mapa);
        capasRutas.push(capas[index]);
    });

    rutas.forEach((ruta, index) => {
        const esMejor = index === indiceMejor;
        const km = (ruta.distance / 1000).toFixed(2);
        const minutos = Math.round(ruta.duration / 60);
        const pasos = (ruta.legs[0]?.steps || []).filter(s => s.name).slice(0, 6).map(s => esc(s.name));
        const div = document.createElement("div");
        div.className = "rounded-lg border p-3 mt-2 " + (esMejor ? "border-emerald-500 bg-emerald-50" : "border-blue-200");
        div.innerHTML = `
            <h5 class="font-bold text-sm">${esMejor ? "⭐ Ruta recomendada" : "Ruta alternativa " + (index + 1)}</h5>
            <p class="text-sm">Distancia: ${km} km</p>
            <p class="text-sm">Tiempo estimado: ${minutos} minutos</p>
            ${pasos.length ? `<p class="text-xs text-gray-600">Por: ${[...new Set(pasos)].join(" → ")}</p>` : ""}`;
        const boton = document.createElement("button");
        boton.className = "mt-1 px-3 py-1 rounded text-sm " + (esMejor ? "bg-emerald-600 text-white" : "border border-blue-600 text-blue-700");
        boton.textContent = "Mostrar esta ruta";
        boton.onclick = () => mapa.fitBounds(capas[index].getBounds());
        div.appendChild(boton);
        bloque.appendChild(div);
    });

    const anterior = document.getElementById("bloque-rutas");
    if (anterior) anterior.remove();
    if (conservarComparacion) contenedor.appendChild(bloque);
    else contenedor.prepend(bloque);

    mapa.fitBounds(capas[indiceMejor].getBounds(), { padding: [30, 30] });
}

// Prueba sin GPS: /Agencias?lat=-0.3125&lon=-78.4453&buscar=1
(function () {
    const p = new URLSearchParams(window.location.search);
    const lat = parseFloat(p.get("lat")), lon = parseFloat(p.get("lon"));
    if (!isNaN(lat) && !isNaN(lon)) {
        fijarUbicacion(lat, lon);
        if (p.get("buscar") === "1") buscarAgencias();
    }
})();
