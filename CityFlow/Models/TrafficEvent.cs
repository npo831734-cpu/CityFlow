namespace CityFlow.Models
{
    /// <summary>
    /// Representa un evento de tráfico en la ciudad de Bogotá.
    /// Los eventos activos se muestran en el mapa y afectan el cálculo de rutas.
    /// </summary>
    public class TrafficEvent
    {
        /// <summary>Identificador único del evento (clave primaria).</summary>
        public int Id { get; set; }

        /// <summary>
        /// Tipo de evento. Valores posibles:
        /// lluvia | accidente | cierre | marcha | hora_pico | obra
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>Descripción legible del evento para mostrar en el mapa y en listas.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Latitud geográfica de la ubicación del evento (sistema WGS-84).</summary>
        public double Latitude { get; set; }

        /// <summary>Longitud geográfica de la ubicación del evento (sistema WGS-84).</summary>
        public double Longitude { get; set; }

        /// <summary>
        /// Factor de penalización que se aplica al tiempo de ruta cuando el evento
        /// está activo y a menos de 3 km del origen de la ruta calculada.
        /// Ejemplos: 1.0 = sin efecto, 1.5 = +50% de tiempo, 2.0 = doble del tiempo.
        /// </summary>
        public double DelayFactor { get; set; } = 1.0;

        /// <summary>
        /// Indica si el evento sigue vigente. Los eventos inactivos no afectan
        /// el cálculo de rutas y no aparecen en el mapa principal.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>Fecha y hora (UTC) en que se registró el evento.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Fecha y hora opcional (UTC) en que el evento expira automáticamente.
        /// Si es null, el evento no tiene expiración programada.
        /// </summary>
        public DateTime? ExpiresAt { get; set; }
    }
}
