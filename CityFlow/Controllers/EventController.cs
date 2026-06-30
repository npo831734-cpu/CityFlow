using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CityFlow.Services;
using CityFlow.Models;

namespace CityFlow.Controllers
{
    /// <summary>
    /// Controlador de eventos de tráfico. Requiere autenticación de administrador
    /// para todas las acciones excepto ActiveJson (que alimenta el mapa público).
    /// </summary>
    [Authorize]
    public class EventController : Controller
    {
        private readonly EventService _eventService;

        public EventController(EventService eventService)
        {
            _eventService = eventService;
        }

        /// <summary>Muestra la lista de eventos activos con el formulario para crear nuevos.</summary>
        public async Task<IActionResult> Index()
        {
            var events = await _eventService.GetActiveAsync();
            ViewBag.EventTypes = EventService.EventTypes;
            return View(events);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.EventTypes = EventService.EventTypes;
            return View();
        }

        /// <summary>
        /// Crea un nuevo evento. Soporta dos modos:
        /// - AJAX (cabecera X-Requested-With): devuelve JSON para actualizar el mapa sin recargar.
        /// - Formulario normal: redirige a Index tras guardar.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Create(TrafficEvent ev)
        {
            await _eventService.CreateAsync(ev);
            if (Request.Headers["Content-Type"].ToString().Contains("application/x-www-form-urlencoded")
                && !Request.Headers["X-Requested-With"].ToString().Contains("XMLHttpRequest"))
                return RedirectToAction(nameof(Index));
            return Json(new { success = true });
        }

        /// <summary>Activa o desactiva un evento. Redirige a Index al terminar.</summary>
        [HttpPost]
        public async Task<IActionResult> Toggle(int id)
        {
            await _eventService.ToggleActiveAsync(id);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Elimina un evento permanentemente. Llamado vía AJAX desde el mapa.</summary>
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            await _eventService.DeleteAsync(id);
            return Json(new { success = true });
        }

        /// <summary>
        /// Endpoint público (no requiere login) que devuelve los eventos activos en JSON.
        /// El mapa lo llama cada 5 segundos para mantener los marcadores actualizados.
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> ActiveJson()
        {
            var events = await _eventService.GetActiveAsync();
            return Json(events);
        }
    }
}
