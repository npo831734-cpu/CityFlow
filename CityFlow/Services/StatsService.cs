using CityFlow.Models;
using Microsoft.EntityFrameworkCore;

namespace CityFlow.Services
{
    /// <summary>
    /// Servicio que calcula las métricas del dashboard en tiempo real consultando la BD.
    /// Todas las consultas se hacen en paralelo conceptual dentro de un mismo método
    /// para minimizar el tiempo de respuesta.
    /// </summary>
    public class StatsService
    {
        private readonly AppDbContext _db;

        public StatsService(AppDbContext db) => _db = db;

        /// <summary>
        /// Construye un objeto <see cref="DashboardStats"/> con todas las métricas actuales.
        /// Se llama en cada visita al dashboard y en el endpoint JSON de polling.
        /// </summary>
        public async Task<DashboardStats> GetDashboardAsync()
        {
            var now = DateTime.UtcNow;

            var activeEvents    = await _db.TrafficEvents.CountAsync(e => e.IsActive);
            var reportsLastHour = await _db.IncidentReports.CountAsync(r => r.ReportedAt >= now.AddHours(-1));
            var routesToday     = await _db.Routes.CountAsync(r => r.CalculatedAt >= now.Date);

            // AverageAsync lanza excepción si no hay filas; el operador ?. retorna null → 0
            var avgDuration = await _db.Routes.AverageAsync(r => (double?)r.DurationSeconds) ?? 0;

            // Categoría de incidente más frecuente en las últimas 24 horas
            var mostCommon = await _db.IncidentReports
                .Where(r => r.ReportedAt >= now.AddDays(-1))
                .GroupBy(r => r.Category)
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key)
                .FirstOrDefaultAsync();

            // Desglose de eventos activos por tipo (para la gráfica de barras del dashboard)
            var eventsByType = await _db.TrafficEvents
                .Where(e => e.IsActive)
                .GroupBy(e => e.Type)
                .Select(g => new { Type = g.Key, Count = g.Count() })
                .ToListAsync();

            return new DashboardStats
            {
                ActiveEventsCount       = activeEvents,
                ReportsLastHour         = reportsLastHour,
                RoutesCalculatedToday   = routesToday,
                AvgRouteDurationSeconds = avgDuration,
                MostCommonEventType     = mostCommon ?? "N/A",
                EventsByType            = eventsByType.ToDictionary(x => x.Type, x => x.Count)
            };
        }
    }

    /// <summary>
    /// DTO con todas las métricas del dashboard para pasar a la vista y al endpoint JSON.
    /// </summary>
    public class DashboardStats
    {
        public int    ActiveEventsCount       { get; set; }
        public int    ReportsLastHour         { get; set; }
        public int    RoutesCalculatedToday   { get; set; }
        public double AvgRouteDurationSeconds { get; set; }
        public string MostCommonEventType     { get; set; } = "";

        /// <summary>Cantidad de eventos activos agrupados por tipo, para gráficas.</summary>
        public Dictionary<string, int> EventsByType { get; set; } = new();

        /// <summary>
        /// Duración promedio formateada como "Xmin" o "Xh Ymin" para mostrar en el dashboard.
        /// </summary>
        public string AvgDurationFormatted =>
            AvgRouteDurationSeconds >= 3600
                ? $"{(int)(AvgRouteDurationSeconds / 3600)}h {(int)(AvgRouteDurationSeconds % 3600) / 60}min"
                : $"{(int)(AvgRouteDurationSeconds / 60)}min";
    }
}
