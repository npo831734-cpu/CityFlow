using CityFlow.Models;
using Microsoft.EntityFrameworkCore;

namespace CityFlow.Services
{
    /// <summary>
    /// Servicio para gestionar los reportes de incidentes enviados por ciudadanos.
    /// </summary>
    public class ReportService
    {
        private readonly AppDbContext _db;

        public ReportService(AppDbContext db) => _db = db;

        /// <summary>
        /// Guarda un nuevo reporte en la BD, asignando la fecha actual en UTC.
        /// </summary>
        public async Task<IncidentReport> CreateAsync(IncidentReport report)
        {
            report.ReportedAt = DateTime.UtcNow;
            _db.IncidentReports.Add(report);
            await _db.SaveChangesAsync();
            return report;
        }

        /// <summary>
        /// Devuelve reportes recientes dentro de la ventana de tiempo indicada,
        /// ordenados del más nuevo al más antiguo.
        /// </summary>
        /// <param name="hours">Cuántas horas hacia atrás buscar (por defecto 24).</param>
        public async Task<List<IncidentReport>> GetRecentAsync(int hours = 24) =>
            await _db.IncidentReports
                .Where(r => r.ReportedAt >= DateTime.UtcNow.AddHours(-hours))
                .OrderByDescending(r => r.ReportedAt)
                .ToListAsync();

        /// <summary>Devuelve todos los reportes históricos ordenados por fecha descendente.</summary>
        public async Task<List<IncidentReport>> GetAllAsync() =>
            await _db.IncidentReports.OrderByDescending(r => r.ReportedAt).ToListAsync();

        /// <summary>
        /// Lista de categorías válidas para un reporte.
        /// Se usa para poblar el selector del formulario de reporte.
        /// </summary>
        public static List<string> Categories => new()
        {
            "accidente", "trancón", "derrumbe", "manifestación", "semáforo dañado", "otro"
        };
    }
}
