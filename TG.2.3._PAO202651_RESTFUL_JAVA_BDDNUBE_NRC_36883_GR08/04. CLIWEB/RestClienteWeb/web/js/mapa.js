// =====================================================================
// EurekaBank - Localizador de agencias (Mashup GR08)
// Integra: geolocalización del navegador, servicio /api/agencias de
// EurekaBank (MySQL vía REST + Hibernate) y el servicio de rutas OSRM.
// =====================================================================

// ======================================
// 1. INICIALIZAR MAPA
// ======================================
const mapa = L.map('map').setView([-0.180653, -78.467834], 12);

L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
    attribution: '&copy; OpenStreetMap contributors'
}).addTo(mapa);

// Variables globales de la aplicación
let ubicacionCliente = null;
let marcadorCliente = null;
let marcadorAgencia = null;
let agencias = [];
let rutasDibujadas = [];
let rutaSeleccionada = null;
let rutasDisponibles = [];

// ======================================
// 2. OBTENER UBICACIÓN DEL CLIENTE
// ======================================
document.getElementById('btnUbicacion').addEventListener('click', obtenerUbicacion);

function obtenerUbicacion() {
    const estado = document.getElementById('estadoUbicacion');
    if (!navigator.geolocation) {
        estado.textContent = 'El navegador no soporta geolocalización.';
        return;
    }
    estado.textContent = 'Obteniendo ubicación actual...';
    navigator.geolocation.getCurrentPosition(
        function (position) {
            fijarUbicacion([position.coords.latitude, position.coords.longitude], 'Mi ubicación actual');
            estado.textContent = 'Ubicación obtenida correctamente.';
        },
        function (error) {
            let mensaje;
            switch (error.code) {
                case error.PERMISSION_DENIED:
                    mensaje = 'El cliente no autorizó la ubicación.';
                    break;
                case error.POSITION_UNAVAILABLE:
                    mensaje = 'No se pudo determinar la ubicación.';
                    break;
                case error.TIMEOUT:
                    mensaje = 'Se agotó el tiempo para obtener la ubicación.';
                    break;
                default:
                    mensaje = 'Error desconocido de geolocalización.';
            }
            estado.textContent = mensaje + ' Puede hacer clic en el mapa para indicar su ubicación.';
        },
        { enableHighAccuracy: true, timeout: 15000, maximumAge: 0 }
    );
}

// Ubicación manual: el cliente marca un punto en el mapa (alternativa si deniega el permiso).
mapa.on('click', function (e) {
    fijarUbicacion([e.latlng.lat, e.latlng.lng], 'Ubicación seleccionada manualmente');
    document.getElementById('estadoUbicacion').textContent = 'Ubicación indicada manualmente en el mapa.';
});

function fijarUbicacion(posicion, texto) {
    ubicacionCliente = posicion;
    if (marcadorCliente) {
        mapa.removeLayer(marcadorCliente);
    }
    marcadorCliente = L.circleMarker(ubicacionCliente, {
        radius: 9, color: '#ffffff', weight: 3, fillColor: '#DC2626', fillOpacity: 1
    }).addTo(mapa).bindPopup('<b>' + escapeHTML(texto) + '</b>');
    marcadorCliente.openPopup();
    mapa.setView(ubicacionCliente, 15);
}

// ======================================
// 3. CONSULTAR AGENCIAS
// ======================================
async function cargarAgencias() {
    try {
        const respuesta = await fetch('api/agencias');
        if (!respuesta.ok) {
            throw new Error('Error al consultar agencias');
        }
        agencias = await respuesta.json();
        const combo = document.getElementById('agencia');
        agencias.forEach(a => {
            const opcion = document.createElement('option');
            opcion.value = a.idAgencia;
            opcion.textContent = a.nombre + ' - ' + a.ciudad;
            combo.appendChild(opcion);

            const marcador = L.marker([Number(a.latitud), Number(a.longitud)]).addTo(mapa);
            marcador.bindPopup(`<b>${escapeHTML(a.nombre)}</b><br>${escapeHTML(a.direccion)}`);
        });
    } catch (error) {
        console.error(error);
        alert('No fue posible cargar las agencias.');
    }
}

function escapeHTML(valor) {
    return String(valor ?? '').replace(/[&<>"']/g, caracter => ({
        '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
    })[caracter]);
}

document.addEventListener('DOMContentLoaded', cargarAgencias);

// ======================================
// 4. SELECCIONAR AGENCIA
// ======================================
document.getElementById('agencia').addEventListener('change', mostrarAgencia);

function mostrarAgencia() {
    const id = document.getElementById('agencia').value;
    const agencia = agencias.find(a => String(a.idAgencia) === id);
    if (!agencia) {
        return;
    }
    const posicion = [Number(agencia.latitud), Number(agencia.longitud)];
    if (marcadorAgencia) {
        mapa.removeLayer(marcadorAgencia);
    }
    marcadorAgencia = L.marker(posicion).addTo(mapa).bindPopup(`<b>${escapeHTML(agencia.nombre)}</b>`);
    marcadorAgencia.openPopup();

    document.getElementById('datosAgencia').textContent =
        `${agencia.nombre}\n` +
        `${agencia.direccion}\n` +
        `Teléfono: ${agencia.telefono || 'No disponible'}\n` +
        `Horario: ${agencia.horario || 'No disponible'}\n` +
        `Servicios: ${agencia.servicios || 'No disponibles'}`;
    mapa.setView(posicion, 15);
}

// ======================================
// 5. CALCULAR RUTAS ALTERNATIVAS (OSRM)
// ======================================
document.getElementById('btnRutas').addEventListener('click', calcularRutas);

async function calcularRutas() {
    if (!ubicacionCliente) {
        alert('Primero debe obtener su ubicación actual (o marcarla en el mapa).');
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
    // OSRM recibe las coordenadas como longitud,latitud.
    const coordenadas = `${origen[1]},${origen[0]};${destino[1]},${destino[0]}`;
    const url = `https://router.project-osrm.org/route/v1/driving/${coordenadas}` +
        `?alternatives=true&overview=full&geometries=geojson&steps=true`;
    try {
        document.getElementById('resultadosRutas').textContent = 'Calculando rutas...';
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
        limpiarRutas();
        rutasDisponibles = [];
        document.getElementById('resultadosRutas').textContent =
            'No fue posible calcular las rutas. Intente nuevamente.';
    }
}

// ======================================
// 6. MOSTRAR RUTAS
// ======================================
function mostrarRutas(rutas) {
    limpiarRutas();
    const contenedor = document.getElementById('resultadosRutas');
    contenedor.replaceChildren();
    rutaSeleccionada = null;
    rutasDisponibles = rutas;

    rutas.forEach((ruta, indice) => {
        const tarjeta = document.createElement('div');
        tarjeta.className = 'ruta';
        tarjeta.id = 'ruta-' + indice;

        const titulo = document.createElement('h4');
        titulo.textContent = `Ruta alternativa ${indice + 1}`;
        const distancia = document.createElement('p');
        distancia.textContent = `Distancia: ${(ruta.distance / 1000).toFixed(2)} km`;
        const tiempo = document.createElement('p');
        tiempo.textContent = `Tiempo estimado: ${(ruta.duration / 60).toFixed(0)} minutos`;
        const boton = document.createElement('button');
        boton.textContent = 'Seleccionar esta ruta';
        boton.addEventListener('click', () => seleccionarRuta(indice, rutas));

        tarjeta.append(titulo, distancia, tiempo, boton);
        contenedor.appendChild(tarjeta);
    });
    seleccionarMejorRuta(rutas);
}

// ======================================
// 7. SELECCIONAR Y DIBUJAR RUTA
// ======================================
function seleccionarRuta(indice, rutas) {
    limpiarRutas();
    rutaSeleccionada = rutas[indice];
    const linea = L.geoJSON(rutaSeleccionada.geometry, {
        style: { color: '#0066cc', weight: 6, opacity: 0.85 }
    }).addTo(mapa);
    rutasDibujadas.push(linea);
    mapa.fitBounds(linea.getBounds(), { padding: [30, 30] });

    document.querySelectorAll('.ruta').forEach(t => t.classList.remove('seleccionada'));
    const tarjeta = document.getElementById('ruta-' + indice);
    if (tarjeta) {
        tarjeta.classList.add('seleccionada');
    }
    const distancia = (rutaSeleccionada.distance / 1000).toFixed(2);
    const tiempo = (rutaSeleccionada.duration / 60).toFixed(0);
    document.getElementById('estadoUbicacion').textContent =
        `Ruta seleccionada: ${distancia} km, ${tiempo} minutos aproximadamente.`;
    mostrarInstrucciones(rutaSeleccionada);
}

function limpiarRutas() {
    rutasDibujadas.forEach(linea => mapa.removeLayer(linea));
    rutasDibujadas = [];
}

// Selecciona la ruta más rápida (menor duración) o la más corta (menor distancia).
function seleccionarMejorRuta(rutas) {
    const criterio = document.getElementById('criterio').value;
    let indiceMejor = 0;
    rutas.forEach((ruta, indice) => {
        const valorActual = criterio === 'tiempo' ? ruta.duration : ruta.distance;
        const valorMejor = criterio === 'tiempo' ? rutas[indiceMejor].duration : rutas[indiceMejor].distance;
        if (valorActual < valorMejor) {
            indiceMejor = indice;
        }
    });
    seleccionarRuta(indiceMejor, rutas);
}

document.getElementById('criterio').addEventListener('change', () => {
    if (rutasDisponibles.length > 0) {
        seleccionarMejorRuta(rutasDisponibles);
    }
});

// ======================================
// 8. INSTRUCCIONES DEL RECORRIDO
// ======================================
function mostrarInstrucciones(ruta) {
    const contenedor = document.getElementById('resultadosRutas');
    const anterior = document.getElementById('instrucciones');
    if (anterior) {
        anterior.remove();
    }
    const instrucciones = document.createElement('div');
    instrucciones.id = 'instrucciones';
    instrucciones.className = 'instrucciones';
    const titulo = document.createElement('h3');
    titulo.textContent = 'Instrucciones del recorrido';
    instrucciones.appendChild(titulo);

    ruta.legs.forEach((tramo, indice) => {
        const subtitulo = document.createElement('h4');
        subtitulo.textContent = `Tramo ${indice + 1}`;
        instrucciones.appendChild(subtitulo);
        tramo.steps.forEach(paso => {
            const texto = document.createElement('p');
            texto.textContent = `${paso.maneuver.type} - ${paso.name || 'Continuar por la vía'} ` +
                `(${(paso.distance / 1000).toFixed(2)} km)`;
            instrucciones.appendChild(texto);
        });
    });
    contenedor.appendChild(instrucciones);
}
