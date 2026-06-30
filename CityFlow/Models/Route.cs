namespace CityFlow.Models
{
    /// <summary>
    /// Representa una ruta calculada entre dos puntos de Bogotá.
    /// Almacena tanto la duración base (sin tráfico) como la ajustada
    /// según los eventos activos cercanos al origen.
    /// </summary>
    public class Route
    {
        /// <summary>Identificador único de la ruta (clave primaria).</summary>
        public int Id { get; set; }

        /// <summary>Dirección de texto del punto de origen tal como la ingresó el usuario.</summary>
        public string OriginAddress { get; set; } = string.Empty;

        /// <summary>Dirección de texto del punto de destino tal como la ingresó el usuario.</summary>
        public string DestinationAddress { get; set; } = string.Empty;

        /// <summary>Latitud del punto de origen, obtenida por geocodificación (WGS-84).</summary>
        public double OriginLat { get; set; }

        /// <summary>Longitud del punto de origen, obtenida por geocodificación (WGS-84).</summary>
        public double OriginLng { get; set; }

        /// <summary>Latitud del punto de destino, obtenida por geocodificación (WGS-84).</summary>
        public double DestinationLat { get; set; }

        /// <summary>Longitud del punto de destino, obtenida por geocodificación (WGS-84).</summary>
        public double DestinationLng { get; set; }

        /// <summary>
        /// Duración base en segundos, tal como la devuelve la API de OpenRouteService.
        /// No incluye el impacto de eventos de tráfico.
        /// </summary>
        public int DurationSeconds { get; set; }

        /// <summary>
        /// Duración ajustada en segundos, calculada multiplicando DurationSeconds
        /// por el mayor DelayFactor de los eventos activos a menos de 3 km del origen.
        /// </summary>
        public int AdjustedDurationSeconds { get; set; }

        /// <summary>Distancia total de la ruta en metros.</summary>
        public double DistanceMeters { get; set; }

        /// <summary>
        /// Geometría de la ruta en formato GeoJSON (LineString).
        /// Se usa en el cliente para dibujar el trayecto sobre el mapa Leaflet.
        /// </summary>
        public string? RouteGeoJson { get; set; }

        /// <summary>Fecha y hora (UTC) en que se calculó esta ruta.</summary>
        public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;
    }
}
