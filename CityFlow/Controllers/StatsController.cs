using Microsoft.AspNetCore.Mvc;
using CityFlow.Services;

namespace CityFlow.Controllers
{
    /// <summary>
    /// Controlador del dashboard de estadísticas de tráfico.
    /// Expone la vista y un endpoint JSON para actualización en tiempo real.
    /// </summary>
    public class StatsController : Controller
    {
        private readonly StatsService _statsService;

        public StatsController(StatsService statsService)
        {
            _statsService = statsService;
        }

        /// <summary>Renderiza el dashboard con las métricas actuales de la ciudad.</summary>
        public async Task<IActionResult> Dashboard()
        {
            var stats = await _statsService.GetDashboardAsync();
            return View(stats);
        }

        /// <summary>
        /// Devuelve las estadísticas en JSON. Usado por el frontend para
        /// refrescar los contadores sin recargar la página completa.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> DashboardJson()
        {
            var stats = await _statsService.GetDashboardAsync();
            return Json(stats);
        }
    }
}
