// ======================================
// 1. INICIALIZAR MAPA (Leaflet + OpenStreetMap)
// ======================================
const mapa = L.map('map').setView([-0.220164, -78.485610], 12);

L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19,
    attribution: '&copy; OpenStreetMap contributors'
}).addTo(mapa);

// Iconos SVG locales (evitan peticiones externas de imágenes y bloqueos de Tracking Prevention)
function crearIconoPin(colorFondo, etiqueta) {
    const svg = `
        <svg xmlns="http://www.w3.org/2000/svg" width="34" height="44" viewBox="0 0 34 44">
            <path d="M17 1C8.7 1 2 7.7 2 16c0 10.6 15 26 15 26s15-15.4 15-26C32 7.7 25.3 1 17 1z"
                  fill="${colorFondo}" stroke="#ffffff" stroke-width="2.5"/>
            <circle cx="17" cy="16" r="7.5" fill="#ffffff"/>
            <text x="17" y="19.5" text-anchor="middle" font-size="10" font-weight="bold"
                  font-family="Arial, sans-serif" fill="${colorFondo}">${etiqueta}</text>
        </svg>`;
    return L.divIcon({
        className: 'custom-pin',
        html: svg,
        iconSize: [34, 44],
        iconAnchor: [17, 42],
        popupAnchor: [0, -38]
    });
}

const iconoAgencia = crearIconoPin('#123c69', 'B');
const iconoAgenciaActiva = crearIconoPin('#dc2626', 'B');
const iconoCliente = crearIconoPin('#16a34a', 'Tú');

// Variables globales de la aplicación
let ubicacionCliente = null;
let marcadorCliente = null;
let marcadorAgencia = null;
let agencias = [];
let rutasDibujadas = [];
let rutasDisponibles = [];
let rutaSeleccionada = null;

function fijarUbicacionCliente(latitud, longitud, origenTexto) {
    ubicacionCliente = [latitud, longitud];
    document.getElementById('latManual').value = latitud.toFixed(6);
    document.getElementById('lngManual').value = longitud.toFixed(6);
    document.getElementById('estadoUbicacion').textContent =
        `${origenTexto}: (${latitud.toFixed(5)}, ${longitud.toFixed(5)})`;

    if (marcadorCliente) {
        mapa.removeLayer(marcadorCliente);
    }

    marcadorCliente = L.marker(ubicacionCliente, { icon: iconoCliente })
        .addTo(mapa)
        .bindPopup('<b>Mi ubicación actual</b>');

    marcadorCliente.openPopup();
    mapa.setView(ubicacionCliente, 13);
}

// Permitir seleccionar punto de partida haciendo clic en el mapa (respaldo si no hay GPS)
mapa.on('click', function(e) {
    fijarUbicacionCliente(e.latlng.lat, e.latlng.lng, 'Ubicación marcada en el mapa');
});

// ======================================
// 2. OBTENER UBICACIÓN DEL CLIENTE (Geolocation API)
// ======================================
document.getElementById('btnUbicacion').addEventListener('click', obtenerUbicacion);

document.getElementById('btnManual').addEventListener('click', () => {
    const lat = parseFloat(document.getElementById('latManual').value);
    const lng = parseFloat(document.getElementById('lngManual').value);
    if (Number.isNaN(lat) || Number.isNaN(lng) || lat < -90 || lat > 90 || lng < -180 || lng > 180) {
        alert('Ingrese coordenadas geográficas válidas (Latitud entre -90 y 90, Longitud entre -180 y 180).');
        return;
    }
    fijarUbicacionCliente(lat, lng, 'Ubicación manual establecida');
});

function obtenerUbicacion() {
    const estado = document.getElementById('estadoUbicacion');
    if (!navigator.geolocation) {
        estado.textContent = 'El navegador no soporta geolocalización. Haga clic en el mapa o ingrese coordenadas.';
        return;
    }

    estado.textContent = 'Obteniendo ubicación actual...';
    navigator.geolocation.getCurrentPosition(
        function(position) {
            fijarUbicacionCliente(
                position.coords.latitude,
                position.coords.longitude,
                'Ubicación obtenida correctamente'
            );
        },
        function(error) {
            let mensaje;
            switch (error.code) {
                case error.PERMISSION_DENIED:
                    mensaje = 'Permiso de ubicación denegado. Haga clic en el mapa o ingrese coordenadas manualmente.';
                    break;
                case error.POSITION_UNAVAILABLE:
                    mensaje = 'Ubicación no disponible en este dispositivo. Haga clic en el mapa o ingrese coordenadas.';
                    break;
                case error.TIMEOUT:
                    mensaje = 'Tiempo agotado para detectar ubicación. Haga clic directamente en el mapa para fijar su origen.';
                    break;
                default:
                    mensaje = 'No se pudo obtener la ubicación. Haga clic en el mapa para elegir su punto de partida.';
            }
            estado.textContent = mensaje;
        },
        {
            enableHighAccuracy: false,
            timeout: 10000,
            maximumAge: 60000
        }
    );
}

// ======================================
// 3. CONSULTAR AGENCIAS DESDE MySQL (/api/agencias)
// ======================================
async function cargarAgencias() {
    const base = window.EUREKA_CONTEXT_PATH || '';
    try {
        const respuesta = await fetch(`${base}/api/agencias`);
        if (!respuesta.ok) {
            throw new Error('Error al consultar agencias');
        }
        agencias = await respuesta.json();
        const combo = document.getElementById('agencia');
        const puntos = [];

        agencias.forEach(a => {
            const opcion = document.createElement('option');
            opcion.value = a.idAgencia;
            opcion.textContent = `${a.nombre} - ${a.ciudad}`;
            combo.appendChild(opcion);

            const lat = Number(a.latitud);
            const lng = Number(a.longitud);
            puntos.push([lat, lng]);

            const marcador = L.marker([lat, lng], { icon: iconoAgencia }).addTo(mapa);
            marcador.bindPopup(
                `<b>${escapeHTML(a.nombre)}</b><br>` +
                `${escapeHTML(a.direccion)}<br>` +
                `<small>${escapeHTML(a.horario || '')}</small>`
            );
            marcador.on('click', () => {
                combo.value = a.idAgencia;
                mostrarAgencia();
            });
        });

        if (puntos.length > 0) {
            mapa.fitBounds(puntos, { padding: [45, 45] });
        }
    } catch (error) {
        console.error(error);
        document.getElementById('estadoUbicacion').textContent =
            'No fue posible cargar las agencias desde el servidor.';
    }
}

function escapeHTML(valor) {
    return String(valor ?? '').replace(/[&<>"']/g, caracter => ({
        '&': '&amp;',
        '<': '&lt;',
        '>': '&gt;',
        '"': '&quot;',
        "'": '&#39;'
    })[caracter]);
}

document.addEventListener('DOMContentLoaded', cargarAgencias);

// ======================================
// 4. SELECCIONAR AGENCIA
// ======================================
document.getElementById('agencia').addEventListener('change', mostrarAgencia);

function mostrarAgencia() {
    const id = document.getElementById('agencia').value;
    const caja = document.getElementById('datosAgencia');
    const agencia = agencias.find(a => String(a.idAgencia) === id);
    if (!agencia) {
        caja.style.display = 'none';
        return;
    }

    const posicion = [Number(agencia.latitud), Number(agencia.longitud)];
    if (marcadorAgencia) {
        mapa.removeLayer(marcadorAgencia);
    }

    marcadorAgencia = L.marker(posicion, { icon: iconoAgenciaActiva })
        .addTo(mapa)
        .bindPopup(`<b>${escapeHTML(agencia.nombre)}</b><br>${escapeHTML(agencia.direccion)}`);
    marcadorAgencia.openPopup();

    caja.style.display = 'block';
    caja.textContent =
        `${agencia.nombre} (${agencia.codigo})\n` +
        `Dirección: ${agencia.direccion}, ${agencia.ciudad}\n` +
        `Teléfono: ${agencia.telefono || 'No disponible'}\n` +
        `Horario: ${agencia.horario || 'No disponible'}\n` +
        `Servicios: ${agencia.servicios || 'No disponibles'}`;

    mapa.setView(posicion, 14);
}

// ======================================
// 5. CALCULAR RUTAS ALTERNATIVAS (OSRM)
// ======================================
document.getElementById('btnRutas').addEventListener('click', calcularRutas);

async function calcularRutas() {
    if (!ubicacionCliente) {
        alert('Primero debe obtener su ubicación actual (GPS, clic en el mapa o coordenadas manuales).');
        return;
    }

    const id = document.getElementById('agencia').value;
    const agencia = agencias.find(a => String(a.idAgencia) === id);
    if (!agencia) {
        alert('Seleccione una agencia bancaria.');
        return;
    }

    const origen = ubicacionCliente;
    const destino = [Number(agencia.latitud), Number(agencia.longitud)];

    // OSRM requiere longitud,latitud (inverso a Leaflet)
    const coordenadas = `${origen[1]},${origen[0]};${destino[1]},${destino[0]}`;
    const url =
        `https://router.project-osrm.org/route/v1/driving/${coordenadas}` +
        `?alternatives=true&overview=full&geometries=geojson&steps=true`;

    try {
        document.getElementById('resultadosRutas').textContent = 'Calculando rutas con OSRM...';
        const respuesta = await fetch(url);
        if (!respuesta.ok) {
            throw new Error('Error de comunicación con OSRM');
        }
        const datos = await respuesta.json();
        if (datos.code !== 'Ok' || !datos.routes || datos.routes.length === 0) {
            throw new Error('No se encontraron rutas disponibles.');
        }
        mostrarRutas(datos.routes);
    } catch (error) {
        console.error(error);
        document.getElementById('resultadosRutas').textContent =
            'No fue posible calcular las rutas en este momento. Intente nuevamente.';
    }
}

// ======================================
// 6. MOSTRAR Y COMPARAR RUTAS
// ======================================
function mostrarRutas(rutas) {
    limpiarRutas();
    rutasDisponibles = rutas;
    rutaSeleccionada = null;
    seleccionarMejorRuta(rutas);
}

function renderizarTarjetasRutas(rutas, indiceActivo) {
    const contenedor = document.getElementById('resultadosRutas');
    contenedor.replaceChildren();

    rutas.forEach((ruta, indice) => {
        const distanciaKm = ruta.distance / 1000;
        const minutos = ruta.duration / 60;

        const tarjeta = document.createElement('div');
        tarjeta.className = 'ruta' + (indice === indiceActivo ? ' seleccionada' : '');

        const titulo = document.createElement('h4');
        titulo.textContent = `Ruta alternativa ${indice + 1}` + (indice === indiceActivo ? ' (Seleccionada)' : '');

        const distancia = document.createElement('p');
        distancia.textContent = `Distancia: ${distanciaKm.toFixed(2)} km`;

        const tiempo = document.createElement('p');
        tiempo.textContent = `Tiempo estimado: ${Math.max(1, Math.round(minutos))} minutos`;

        const boton = document.createElement('button');
        boton.type = 'button';
        boton.textContent = indice === indiceActivo ? 'Ruta activa en el mapa' : 'Seleccionar esta ruta';
        boton.addEventListener('click', () => {
            seleccionarRuta(indice, rutas);
        });

        tarjeta.append(titulo, distancia, tiempo, boton);
        contenedor.appendChild(tarjeta);
    });
}

// ======================================
// 7. SELECCIONAR Y DIBUJAR RUTA + INSTRUCCIONES
// ======================================
function seleccionarMejorRuta(rutas) {
    const criterio = document.getElementById('criterio').value;
    let indiceMejor = 0;

    if (criterio === 'equilibrada') {
        const maxDur = Math.max(...rutas.map(r => r.duration || 1));
        const maxDist = Math.max(...rutas.map(r => r.distance || 1));
        let mejorPuntaje = Infinity;
        rutas.forEach((ruta, indice) => {
            const puntaje = (ruta.duration / maxDur) * 0.5 + (ruta.distance / maxDist) * 0.5;
            if (puntaje < mejorPuntaje) {
                mejorPuntaje = puntaje;
                indiceMejor = indice;
            }
        });
    } else {
        rutas.forEach((ruta, indice) => {
            const valorActual = criterio === 'tiempo' ? ruta.duration : ruta.distance;
            const valorMejor = criterio === 'tiempo'
                ? rutas[indiceMejor].duration
                : rutas[indiceMejor].distance;
            if (valorActual < valorMejor) {
                indiceMejor = indice;
            }
        });
    }

    seleccionarRuta(indiceMejor, rutas);
}

function seleccionarRuta(indice, rutas) {
    limpiarRutas();
    rutaSeleccionada = rutas[indice];

    // Dibujar primero alternativas secundarias en gris tenue para comparar visualmente
    rutas.forEach((r, idx) => {
        if (idx !== indice) {
            const altLinea = L.geoJSON(r.geometry, {
                style: { color: '#94a3b8', weight: 4, opacity: 0.65, dashArray: '6, 6' }
            }).addTo(mapa);
            rutasDibujadas.push(altLinea);
        }
    });

    // Dibujar la ruta seleccionada destacada en azul
    const linea = L.geoJSON(rutaSeleccionada.geometry, {
        style: { color: '#0066cc', weight: 6, opacity: 0.9 }
    }).addTo(mapa);
    rutasDibujadas.push(linea);

    mapa.fitBounds(linea.getBounds(), { padding: [35, 35] });

    const distancia = (rutaSeleccionada.distance / 1000).toFixed(2);
    const tiempo = Math.max(1, Math.round(rutaSeleccionada.duration / 60));
    document.getElementById('estadoUbicacion').textContent =
        `Ruta ${indice + 1} seleccionada: ${distancia} km, ${tiempo} minutos aproximadamente.`;

    renderizarTarjetasRutas(rutas, indice);
    mostrarInstrucciones(rutaSeleccionada);
}

function mostrarInstrucciones(ruta) {
    const contenedor = document.getElementById('resultadosRutas');
    const instrucciones = document.createElement('div');
    instrucciones.className = 'instrucciones';

    const titulo = document.createElement('h4');
    titulo.textContent = 'Instrucciones del recorrido';
    instrucciones.appendChild(titulo);

    const traducciones = {
        depart: 'Salida',
        turn: 'Girar',
        'new name': 'Continuar hacia',
        merge: 'Incorporarse a',
        roundabout: 'Rotonda hacia',
        rotary: 'Rotonda hacia',
        continue: 'Seguir por',
        arrive: 'Llegada al destino'
    };

    (ruta.legs || []).forEach((tramo, indice) => {
        const subtitulo = document.createElement('p');
        subtitulo.style.fontWeight = 'bold';
        subtitulo.textContent = `Tramo ${indice + 1} (${(tramo.distance / 1000).toFixed(2)} km)`;
        instrucciones.appendChild(subtitulo);

        (tramo.steps || []).forEach(paso => {
            const texto = document.createElement('p');
            const tipo = traducciones[paso.maneuver?.type] || paso.maneuver?.type || 'Seguir';
            const calle = paso.name || 'la vía';
            texto.textContent = `${tipo} — ${calle} (${(paso.distance / 1000).toFixed(2)} km)`;
            instrucciones.appendChild(texto);
        });
    });

    contenedor.appendChild(instrucciones);
}

function limpiarRutas() {
    rutasDibujadas.forEach(linea => mapa.removeLayer(linea));
    rutasDibujadas = [];
}

document.getElementById('criterio').addEventListener('change', () => {
    if (rutasDisponibles.length > 0) {
        seleccionarMejorRuta(rutasDisponibles);
    }
});
