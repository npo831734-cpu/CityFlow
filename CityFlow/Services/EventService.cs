using CityFlow.Models;
using Microsoft.EntityFrameworkCore;

namespace CityFlow.Services
{
    /// <summary>
    /// Servicio de acceso a datos para eventos de tráfico.
    /// Centraliza toda la lógica de consulta y modificación de la tabla TrafficEvents.
    /// </summary>
    public class EventService
    {
        private readonly AppDbContext _db;

        /// <summary>
        /// Constructor. El contexto de BD se inyecta automáticamente por el DI container.
        /// </summary>
        public EventService(AppDbContext db) => _db = db;

        /// <summary>
        /// Obtiene todos los eventos activos ordenados del más reciente al más antiguo.
        /// Se usa para alimentar el mapa y la lista de eventos en el dashboard.
        /// </summary>
        /// <returns>Lista de eventos donde IsActive == true.</returns>
        public async Task<List<TrafficEvent>> GetActiveAsync() =>
            await _db.TrafficEvents.Where(e => e.IsActive).OrderByDescending(e => e.CreatedAt).ToListAsync();

        /// <summary>
        /// Busca un evento por su ID.
        /// </summary>
        /// <param name="id">ID del evento a buscar.</param>
        /// <returns>El evento si existe, null si no se encuentra.</returns>
        public async Task<TrafficEvent?> GetByIdAsync(int id) =>
            await _db.TrafficEvents.FindAsync(id);

        /// <summary>
        /// Crea y persiste un nuevo evento de tráfico en la base de datos.
        /// Asigna la fecha de creación en UTC antes de guardar.
        /// </summary>
        /// <param name="ev">Datos del evento a crear (sin ID).</param>
        /// <returns>El evento guardado con su ID asignado por la BD.</returns>
        public async Task<TrafficEvent> CreateAsync(TrafficEvent ev)
        {
            ev.CreatedAt = DateTime.UtcNow;
            _db.TrafficEvents.Add(ev);
            await _db.SaveChangesAsync();
            return ev;
        }

        /// <summary>
        /// Invierte el estado activo/inactivo de un evento.
        /// Permite al admin desactivar un evento sin eliminarlo (preserva el historial).
        /// </summary>
        /// <param name="id">ID del evento a alternar.</param>
        /// <returns>true si el evento fue encontrado y actualizado; false si no existe.</returns>
        public async Task<bool> ToggleActiveAsync(int id)
        {
            var ev = await _db.TrafficEvents.FindAsync(id);
            if (ev == null) return false;
            ev.IsActive = !ev.IsActive;
            await _db.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Elimina permanentemente un evento de la base de datos.
        /// Si el ID no existe, no lanza excepción (operación idempotente).
        /// </summary>
        /// <param name="id">ID del evento a eliminar.</param>
        public async Task DeleteAsync(int id)
        {
            var ev = await _db.TrafficEvents.FindAsync(id);
            if (ev != null) { _db.TrafficEvents.Remove(ev); await _db.SaveChangesAsync(); }
        }

        /// <summary>
        /// Diccionario con los tipos de evento válidos y sus etiquetas legibles en español.
        /// Se usa para poblar listas desplegables en los formularios del frontend.
        /// Clave: valor interno; Valor: texto para mostrar al usuario.
        /// </summary>
        public static Dictionary<string, string> EventTypes => new()
        {
            { "lluvia",     "Lluvia intensa" },
            { "accidente",  "Accidente vial" },
            { "cierre",     "Cierre vial" },
            { "marcha",     "Marcha / manifestación" },
            { "hora_pico",  "Hora pico" },
            { "obra",       "Obra en la vía" }
        };
    }
}
