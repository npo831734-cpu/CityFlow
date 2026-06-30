namespace CityFlow.Models
{
    /// <summary>
    /// Snapshot de estadísticas de tráfico en un momento dado.
    /// Esta tabla permite guardar históricos del estado de la ciudad
    /// (no se usa activamente en la versión actual; el dashboard lee en tiempo real).
    /// </summary>
    public class TrafficStats
    {
        /// <summary>Identificador único del snapshot (clave primaria).</summary>
        public int Id { get; set; }

        /// <summary>Fecha y hora (UTC) en que se registró este snapshot de estadísticas.</summary>
        public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Número de eventos de tráfico activos al momento del registro.</summary>
        public int ActiveEventsCount { get; set; }

        /// <summary>Cantidad de reportes de incidentes recibidos en la última hora.</summary>
        public int ReportsLastHour { get; set; }

        /// <summary>Número de rutas calculadas durante el día actual (desde medianoche UTC).</summary>
        public int RoutesCalculatedToday { get; set; }

        /// <summary>Tiempo promedio de ruta en segundos, calculado sobre todas las rutas del día.</summary>
        public double AvgRouteDurationSeconds { get; set; }

        /// <summary>
        /// Tipo de evento más reportado durante las últimas 24 horas.
        /// Puede ser null si no hay reportes recientes.
        /// </summary>
        public string? MostCommonEventType { get; set; }
    }
}
