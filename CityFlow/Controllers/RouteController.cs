using Microsoft.AspNetCore.Mvc;
using CityFlow.Services;
using CityFlow.Models;

namespace CityFlow.Controllers
{
    /// <summary>
    /// Controlador para el cálculo de rutas en vehículo dentro de Bogotá.
    /// Recibe origen y destino, los geocodifica, calcula la ruta con ORS
    /// y devuelve el resultado en JSON para que el mapa lo dibuje.
    /// </summary>
    public class RouteController : Controller
    {
        private readonly RouteService _routeService;
        private readonly AppDbContext _db;

        public RouteController(RouteService routeService, AppDbContext db)
        {
            _routeService = routeService;
            _db = db;
        }

        /// <summary>
        /// GET /Route/Calculate — redirige al home porque esta ruta no tiene vista propia.
        /// Evita el error 500 si alguien accede directamente por URL.
        /// </summary>
        [HttpGet]
        public IActionResult Calculate() => RedirectToAction("Index", "Home");

        /// <summary>
        /// POST /Route/Calculate — calcula la ruta y devuelve JSON con la geometría,
        /// duraciones y coordenadas para centrar el mapa.
        ///
        /// Si el usuario usó "Mi ubicación actual", el frontend envía las coordenadas GPS
        /// como originLatOverride/originLngOverride para saltar el geocodificador
        /// (las coordenadas del navegador son más precisas que geocodificar "Mi ubicación actual").
        /// Esos parámetros se reciben como string y se parsean con InvariantCulture
        /// para manejar correctamente el separador decimal ".".
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Calculate(string originAddress, string destAddress,
            string? originLatOverride = null, string? originLngOverride = null)
        {
            if (string.IsNullOrWhiteSpace(originAddress) || string.IsNullOrWhiteSpace(destAddress))
                return Json(new { success = false, error = "Debes ingresar origen y destino." });

            double oLat, oLng;

            // Si el frontend envió coordenadas GPS directas, usarlas en lugar de geocodificar
            if (double.TryParse(originLatOverride, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var parsedLat) &&
                double.TryParse(originLngOverride, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var parsedLng))
            {
                oLat = parsedLat;
                oLng = parsedLng;
            }
            else
            {
                // Geocodificar la dirección de origen con ORS
                var (lat, lng, oErr) = await _routeService.GeocodeAsync(originAddress);
                if (!string.IsNullOrEmpty(oErr))
                    return Json(new { success = false, error = oErr });
                oLat = lat;
                oLng = lng;
            }

            // Geocodificar destino
            var (dLat, dLng, dErr) = await _routeService.GeocodeAsync(destAddress);
            if (!string.IsNullOrEmpty(dErr))
                return Json(new { success = false, error = dErr });

            // Calcular ruta con ORS y aplicar factores de demora por eventos activos
            var result = await _routeService.CalculateAsync(oLat, oLng, dLat, dLng);

            if (result.Success)
            {
                // Guardar la ruta en BD para las estadísticas del dashboard
                _db.Routes.Add(new CityFlow.Models.Route
                {
                    OriginAddress           = originAddress,
                    DestinationAddress      = destAddress,
                    OriginLat               = oLat,
                    OriginLng               = oLng,
                    DestinationLat          = dLat,
                    DestinationLng          = dLng,
                    DurationSeconds         = result.DurationSeconds,
                    AdjustedDurationSeconds = result.AdjustedDurationSeconds,
                    DistanceMeters          = result.DistanceMeters,
                    RouteGeoJson            = result.RouteGeoJson
                });
                await _db.SaveChangesAsync();

                // Devolver también las coordenadas para que el mapa coloque los marcadores
                return Json(new
                {
                    result.Success,
                    result.Error,
                    result.DurationFormatted,
                    result.AdjustedDurationFormatted,
                    result.DistanceFormatted,
                    result.DelayFactor,
                    result.RouteGeoJson,
                    originLat = oLat,
                    originLng = oLng,
                    destLat   = dLat,
                    destLng   = dLng
                });
            }

            return Json(result);
        }
    }
}
