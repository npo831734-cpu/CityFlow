using Microsoft.AspNetCore.Mvc;
using CityFlow.Services;
using CityFlow.Models;

namespace CityFlow.Controllers
{
    /// <summary>
    /// Controlador para el reporte de incidentes por parte de los ciudadanos.
    /// No requiere autenticación: cualquier usuario puede reportar.
    /// </summary>
    public class ReportController : Controller
    {
        private readonly ReportService _reportService;

        public ReportController(ReportService reportService)
        {
            _reportService = reportService;
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.Categories = ReportService.Categories;
            return View();
        }

        /// <summary>
        /// Guarda un reporte. Detecta si la petición viene de AJAX para responder con JSON,
        /// o de un formulario HTML clásico para redirigir con mensaje de éxito.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Create(IncidentReport report)
        {
            await _reportService.CreateAsync(report);
            if (Request.Headers.ContainsKey("X-Requested-With"))
                return Json(new { success = true });
            TempData["Success"] = "Reporte enviado. ¡Gracias por contribuir a CityFlow!";
            return RedirectToAction(nameof(Create));
        }

        public async Task<IActionResult> Index()
        {
            var reports = await _reportService.GetRecentAsync(24);
            return View(reports);
        }

        /// <summary>
        /// Endpoint AJAX para el mapa: devuelve reportes de las últimas 6 horas.
        /// El mapa lo llama cada 5 segundos para actualizar los marcadores de incidentes.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> RecentJson()
        {
            var reports = await _reportService.GetRecentAsync(6);
            return Json(reports);
        }
    }
}
