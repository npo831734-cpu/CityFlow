// Variables globales del mapa y marcadores
let _map, routeLayer, originMarker, destMarker, eventTempMarker;
let _userLat = null, _userLng = null; // Guardadas cuando el usuario activa geolocalización

// Iconos emoji por tipo de evento (deben coincidir con los tipos en EventService.EventTypes)
const EVENT_ICONS = {
    lluvia: '🌧', accidente: '🚗', cierre: '🚧',
    marcha: '📢', hora_pico: '⏰', obra: '🏗'
};

/**
 * Inicializa el mapa Leaflet centrado en la vista dada.
 * Se llama desde Index.cshtml al cargar la página, pasando los eventos activos
 * como JSON para renderizar los marcadores sin necesidad de una llamada AJAX extra.
 * @param {Array} center - [lat, lng] del centro inicial del mapa
 * @param {number} zoom - Nivel de zoom inicial
 * @param {Array} initialEvents - Lista de eventos activos pre-cargados desde el servidor
 */
function initMap(center, zoom, initialEvents) {
    _map = L.map('map').setView(center, zoom);
    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
        attribution: '© OpenStreetMap contributors', maxZoom: 19
    }).addTo(_map);

    // Modo "colocar evento": al hacer clic en el mapa, rellena los campos lat/lng del formulario
    _map.on('click', e => {
        if (window.clickMode !== 'evento') return;

        const lat = e.latlng.lat.toFixed(6);
        const lng = e.latlng.lng.toFixed(6);
        const evLat = document.getElementById('evLat');
        const evLng = document.getElementById('evLng');
        if (evLat) evLat.value = lat;
        if (evLng) evLng.value = lng;

        // Reemplazar el marcador temporal con el del tipo actualmente seleccionado
        if (eventTempMarker) _map.removeLayer(eventTempMarker);
        const selectedType = (document.getElementById('evType') || {}).value || 'obra';
        const tempIcon = L.divIcon({
            className: '',
            html: `<div class="event-marker ${selectedType}" style="border-style:dashed;opacity:.85">${EVENT_ICONS[selectedType] || '⚠️'}</div>`,
            iconSize: [32, 32]
        });
        eventTempMarker = L.marker([lat, lng], { icon: tempIcon }).addTo(_map);
    });

    if (initialEvents) renderEventMarkers(initialEvents);
    window._map = _map; // Exponer para depuración desde la consola del navegador
}

/**
 * Obtiene la ubicación GPS del usuario y coloca un marcador verde en el mapa.
 * Guarda las coordenadas en _userLat/_userLng para enviarlas como override
 * al calcular la ruta (más precisas que geocodificar "Mi ubicación actual").
 */
function useMyLocation() {
    if (!navigator.geolocation) { alert('Tu navegador no soporta geolocalización.'); return; }
    navigator.geolocation.getCurrentPosition(
        pos => {
            const lat = pos.coords.latitude;
            const lng = pos.coords.longitude;
            _userLat = lat;
            _userLng = lng;
            const inp = document.getElementById('originInput');
            if (inp) inp.value = 'Mi ubicación actual';
            if (originMarker) _map.removeLayer(originMarker);
            originMarker = L.marker([lat, lng], { icon: greenIcon() })
                .addTo(_map).bindPopup('Tú estás aquí').openPopup();
            _map.setView([lat, lng], 15);
        },
        err => {
            if (err.code === 1) alert('Permiso denegado. Activa la ubicación en el navegador.');
            else alert('No se pudo obtener la ubicación.');
        },
        { enableHighAccuracy: true, timeout: 10000 }
    );
}

/**
 * Envía la petición de cálculo de ruta al servidor y dibuja el resultado en el mapa.
 * Si el origen es "Mi ubicación actual", incluye las coordenadas GPS como override
 * para que el servidor no intente geocodificar esa cadena de texto.
 * Muestra la fila de demora solo si el factor es mayor a 1.05 (5% de tolerancia).
 */
async function calculateRoute() {
    const originAddress = document.getElementById('originInput').value.trim();
    const destAddress   = document.getElementById('destInput').value.trim();
    if (!originAddress || !destAddress) { alert('Ingresa origen y destino.'); return; }

    const btn = document.getElementById('btnCalcular');
    btn.textContent = 'Calculando...'; btn.disabled = true;

    try {
        const params = new URLSearchParams({ originAddress, destAddress });
        if (_userLat !== null && originAddress === 'Mi ubicación actual') {
            params.append('originLatOverride', _userLat);
            params.append('originLngOverride', _userLng);
        }
        const res = await fetch('/Route/Calculate?' + params.toString(), {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: params.toString()
        });
        const data = await res.json();
        if (!data.success) { alert('Error: ' + data.error); return; }

        // Colocar marcadores de origen (A) y destino (B)
        if (originMarker) _map.removeLayer(originMarker);
        if (destMarker)   _map.removeLayer(destMarker);
        originMarker = L.marker([data.originLat, data.originLng], { icon: greenIcon() }).addTo(_map).bindPopup('Origen');
        destMarker   = L.marker([data.destLat,   data.destLng],   { icon: pinkIcon()  }).addTo(_map).bindPopup('Destino');

        // Dibujar la polilínea de la ruta en azul claro
        if (routeLayer) _map.removeLayer(routeLayer);
        const geom = typeof data.routeGeoJson === 'string' ? JSON.parse(data.routeGeoJson) : data.routeGeoJson;
        routeLayer = L.geoJSON(geom, { style: { color: '#00e5ff', weight: 4, opacity: .9 } }).addTo(_map);
        _map.fitBounds(routeLayer.getBounds(), { padding: [40, 40] });

        // Mostrar los resultados de tiempo y distancia
        document.getElementById('routeResult').classList.remove('hidden');
        document.getElementById('routeDuration').textContent = data.durationFormatted;
        document.getElementById('routeDistance').textContent = data.distanceFormatted;

        // Mostrar tiempo ajustado solo si hay demora significativa (> 5%)
        if (data.delayFactor > 1.05) {
            document.getElementById('delayRow').style.display = 'flex';
            document.getElementById('routeAdjusted').textContent =
                data.adjustedDurationFormatted + ` (+${((data.delayFactor - 1) * 100).toFixed(0)}%)`;
        } else {
            document.getElementById('delayRow').style.display = 'none';
        }
    } finally {
        btn.textContent = 'Calcular ruta'; btn.disabled = false;
    }
}

// Arrays globales para rastrear los marcadores activos en el mapa y poder limpiarlos
let eventMarkers = [], reportMarkers2 = [];

/**
 * Reemplaza todos los marcadores de eventos en el mapa con la lista recibida.
 * Acepta tanto propiedades en camelCase (JSON del servidor) como PascalCase (objeto C# serializado).
 */
function renderEventMarkers(events) {
    eventMarkers.forEach(m => _map.removeLayer(m));
    eventMarkers = [];
    events.forEach(ev => {
        const t   = ev.type        || ev.Type;
        const d   = ev.description || ev.Description;
        const lat = ev.latitude    ?? ev.Latitude;
        const lng = ev.longitude   ?? ev.Longitude;
        if (!lat || !lng) return; // Ignorar eventos con coordenadas inválidas
        const icon = L.divIcon({
            className: '',
            html: `<div class="event-marker ${t}">${EVENT_ICONS[t] || '⚠️'}</div>`,
            iconSize: [32, 32]
        });
        const m = L.marker([lat, lng], { icon })
            .addTo(_map)
            .bindPopup(`<strong>${t.replace('_', ' ')}</strong><br>${d}`);
        eventMarkers.push(m);
    });
}

/**
 * Reemplaza todos los marcadores de reportes de incidentes en el mapa.
 * Los reportes se muestran con ícono 🚨 para diferenciarlos de los eventos.
 */
function renderReportMarkers(reports) {
    reportMarkers2.forEach(m => _map.removeLayer(m));
    reportMarkers2 = [];
    reports.forEach(rp => {
        const lat = rp.latitude  ?? rp.Latitude;
        const lng = rp.longitude ?? rp.Longitude;
        if (!lat || !lng) return;
        const icon = L.divIcon({
            className: '',
            html: `<div class="event-marker accidente">🚨</div>`,
            iconSize: [32, 32]
        });
        const m = L.marker([lat, lng], { icon })
            .addTo(_map)
            .bindPopup(`<strong>Reporte</strong><br>${rp.category ?? rp.Category}<br>${rp.description ?? rp.Description}`);
        reportMarkers2.push(m);
    });
}

/**
 * Inicia el polling de eventos e incidentes cada 5 segundos.
 * Mantiene el mapa actualizado en tiempo real sin recargar la página.
 * Los errores de red se ignoran silenciosamente para no interrumpir al usuario.
 */
function startPolling() {
    setInterval(async () => {
        try { const r = await fetch('/Event/ActiveJson'); renderEventMarkers(await r.json()); } catch (_) { }
    }, 5000);
    setInterval(async () => {
        try { const r = await fetch('/Report/RecentJson'); renderReportMarkers(await r.json()); } catch (_) { }
    }, 5000);
}

// Iconos personalizados tipo "pin" para origen (A) y destino (B)
function greenIcon() { return L.divIcon({ className: '', html: '<div class="pin pin-green">A</div>', iconSize: [26, 26] }); }
function pinkIcon()  { return L.divIcon({ className: '', html: '<div class="pin pin-red">B</div>',   iconSize: [26, 26] }); }

/** Elimina el marcador temporal que se coloca al hacer clic para crear un evento. */
function clearEventTempMarker() {
    if (eventTempMarker) { _map.removeLayer(eventTempMarker); eventTempMarker = null; }
}
