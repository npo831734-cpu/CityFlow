using Microsoft.AspNetCore.Mvc;
using CityFlow.Services;

namespace CityFlow.Controllers
{
    /// <summary>
    /// Controlador principal. Sirve la vista SPA (Index.cshtml) con los eventos activos
    /// para que el mapa Leaflet los renderice al cargar la página.
    /// </summary>
    public class HomeController : Controller
    {
        private readonly EventService _eventService;

        public HomeController(EventService eventService)
        {
            _eventService = eventService;
        }

        /// <summary>
        /// Página principal de la aplicación. Pasa la lista de eventos activos al modelo
        /// para que la vista los inyecte en el script de inicialización del mapa.
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var activeEvents = await _eventService.GetActiveAsync();
            return View(activeEvents);
        }
    }
}
