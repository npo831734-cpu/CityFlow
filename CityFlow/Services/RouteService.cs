using System.Text.Json;
using System.Text.RegularExpressions;
using CityFlow.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CityFlow.Services
{
    /// <summary>
    /// Servicio principal de cálculo de rutas. Usa la API de OpenRouteService (ORS)
    /// para geocodificar direcciones y calcular trayectos en vehículo.
    /// También aplica los factores de demora de los eventos activos en la BD.
    /// </summary>
    public class RouteService
    {
        private readonly HttpClient _http;
        private readonly AppDbContext _db;
        private readonly string _apiKey;

        public RouteService(IHttpClientFactory factory, AppDbContext db, IConfiguration config)
        {
            _http = factory.CreateClient();
            _db = db;
            // La key se lee desde appsettings.json (no viaja al repositorio de GitHub)
            _apiKey = config["OrsApiKey"] ?? throw new InvalidOperationException("OrsApiKey no configurada en appsettings.json");
        }

        /// <summary>
        /// Convierte una dirección de texto en coordenadas geográficas usando ORS Pelias.
        /// Aplica dos filtros para evitar resultados imprecisos:
        ///   1. Elimina la palabra "Bogotá" del input para que ORS no resuelva al centroide de la ciudad.
        ///   2. Rechaza resultados cuyo layer sea "locality", "region" o "country" (demasiado genérico).
        /// </summary>
        /// <returns>Tupla (lat, lng, error). Si error != "", las coordenadas son inválidas.</returns>
        public async Task<(double lat, double lng, string error)> GeocodeAsync(string address)
        {
            try
            {
                // Quitar "bogota"/"bogotá" del texto para evitar que ORS devuelva el centroide
                var cleaned = Regex.Replace(address, @"\bbogot[aá]\b", "", RegexOptions.IgnoreCase).Trim();
                var encoded = Uri.EscapeDataString(cleaned + ", Bogotá, Colombia");

                // focus.point orienta la búsqueda hacia el centro de Bogotá
                var url = $"https://api.openrouteservice.org/geocode/search?api_key={_apiKey}&text={encoded}&boundary.country=CO&focus.point.lat=4.6097&focus.point.lon=-74.0817&size=1";
                var req = new HttpRequestMessage(HttpMethod.Get, url);
                req.Headers.Add("Accept", "application/json");
                var resp = await _http.SendAsync(req);
                resp.EnsureSuccessStatusCode();
                var json = await resp.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);
                var features = doc.RootElement.GetProperty("features");
                if (features.GetArrayLength() == 0)
                    return (0, 0, $"No se encontró la dirección: {address}");

                var feature = features[0];
                var layer = feature.GetProperty("properties").GetProperty("layer").GetString() ?? "";

                // Solo aceptamos resultados a nivel de calle o lugar específico.
                // "locality", "region", "country" indican que ORS no encontró la dirección concreta.
                string[] acceptedLayers = ["address", "street", "venue", "neighbourhood"];
                if (!acceptedLayers.Contains(layer))
                    return (0, 0, $"Dirección demasiado imprecisa, intenta ser más específico: {address}");

                // ORS devuelve [lng, lat] (GeoJSON), hay que invertir el orden
                var coords = feature.GetProperty("geometry").GetProperty("coordinates");
                double lng = coords[0].GetDouble();
                double lat = coords[1].GetDouble();
                return (lat, lng, "");
            }
            catch (Exception ex)
            {
                return (0, 0, $"Error geocodificando: {ex.Message}");
            }
        }

        /// <summary>
        /// Calcula la ruta en vehículo entre dos coordenadas usando ORS Directions.
        /// Luego ajusta la duración según el mayor DelayFactor de los eventos activos
        /// que estén a menos de 3 km del punto de origen.
        /// </summary>
        public async Task<RouteResult> CalculateAsync(double originLat, double originLng,
                                                       double destLat, double destLng)
        {
            RouteResult result = new();
            try
            {
                // Formatear coordenadas con InvariantCulture para que el decimal sea "." y no ","
                var oLng = originLng.ToString("F6", System.Globalization.CultureInfo.InvariantCulture);
                var oLat = originLat.ToString("F6", System.Globalization.CultureInfo.InvariantCulture);
                var dLng = destLng.ToString("F6", System.Globalization.CultureInfo.InvariantCulture);
                var dLat = destLat.ToString("F6", System.Globalization.CultureInfo.InvariantCulture);
                var url = $"https://api.openrouteservice.org/v2/directions/driving-car?api_key={_apiKey}&start={oLng},{oLat}&end={dLng},{dLat}";

                var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("Accept", "application/json, application/geo+json");
                var httpResponse = await _http.SendAsync(request);
                var response = await httpResponse.Content.ReadAsStringAsync();

                if (!httpResponse.IsSuccessStatusCode)
                {
                    // ORS devuelve el error dentro del body JSON, no en el status text
                    result.Error = ExtractOrsError(response);
                    return result;
                }

                using var doc = JsonDocument.Parse(response);
                var feature = doc.RootElement.GetProperty("features")[0];
                var props = feature.GetProperty("properties").GetProperty("segments")[0];
                var geom = feature.GetProperty("geometry");

                result.DurationSeconds = (int)props.GetProperty("duration").GetDouble();
                result.DistanceMeters  = props.GetProperty("distance").GetDouble();
                result.RouteGeoJson    = geom.ToString();

                // Aplicar el factor de demora máximo de los eventos activos cercanos al origen.
                // Solo se considera el mayor factor (peor caso), no se suman.
                var events = await _db.TrafficEvents.Where(e => e.IsActive).ToListAsync();
                double maxFactor = 1.0;
                foreach (var ev in events)
                {
                    double dist = HaversineKm(originLat, originLng, ev.Latitude, ev.Longitude);
                    if (dist < 3.0 && ev.DelayFactor > maxFactor)
                        maxFactor = ev.DelayFactor;
                }
                result.AdjustedDurationSeconds = (int)(result.DurationSeconds * maxFactor);
                result.DelayFactor = maxFactor;
                result.Success = true;
            }
            catch (Exception ex)
            {
                result.Error = $"Error calculando ruta: {ex.Message}";
            }
            return result;
        }

        /// <summary>
        /// Extrae el mensaje de error del cuerpo JSON que devuelve ORS cuando falla.
        /// ORS puede devolver el error como objeto {"error":{"message":"..."}}
        /// o como cadena {"error":"..."}.
        /// </summary>
        private static string ExtractOrsError(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("error", out var err))
                {
                    if (err.ValueKind == JsonValueKind.Object &&
                        err.TryGetProperty("message", out var msgProp))
                        return $"No se pudo calcular la ruta: {msgProp.GetString()}";
                    if (err.ValueKind == JsonValueKind.String)
                        return $"No se pudo calcular la ruta: {err.GetString()}";
                }
            }
            catch { }
            return "No se pudo calcular la ruta. Verifica que las direcciones sean accesibles en vehículo.";
        }

        /// <summary>
        /// Calcula la distancia en kilómetros entre dos coordenadas usando la fórmula de Haversine.
        /// Se usa para determinar si un evento de tráfico está "cerca" del origen de la ruta (< 3 km).
        /// </summary>
        private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371; // Radio de la Tierra en km
            var dLat = (lat2 - lat1) * Math.PI / 180;
            var dLon = (lon2 - lon1) * Math.PI / 180;
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }
    }

    /// <summary>
    /// Resultado de un cálculo de ruta. Incluye datos crudos y propiedades formateadas
    /// listas para mostrar al usuario.
    /// </summary>
    public class RouteResult
    {
        public bool    Success                { get; set; }
        public string? Error                  { get; set; }
        public int     DurationSeconds        { get; set; }
        public int     AdjustedDurationSeconds{ get; set; }
        public double  DistanceMeters         { get; set; }
        public double  DelayFactor            { get; set; } = 1.0;
        public string? RouteGeoJson           { get; set; }

        /// <summary>Duración base formateada como "Xmin" o "Xh Ymin".</summary>
        public string DurationFormatted =>
            DurationSeconds >= 3600
                ? $"{DurationSeconds / 3600}h {(DurationSeconds % 3600) / 60}min"
                : $"{DurationSeconds / 60}min";

        /// <summary>Duración ajustada por tráfico formateada como "Xmin" o "Xh Ymin".</summary>
        public string AdjustedDurationFormatted =>
            AdjustedDurationSeconds >= 3600
                ? $"{AdjustedDurationSeconds / 3600}h {(AdjustedDurationSeconds % 3600) / 60}min"
                : $"{AdjustedDurationSeconds / 60}min";

        /// <summary>
        /// Distancia formateada en metros o kilómetros.
        /// InvariantCulture asegura que el decimal sea "." (ej: "3.2 km" no "3,2 km").
        /// </summary>
        public string DistanceFormatted =>
            DistanceMeters >= 1000
                ? $"{(DistanceMeters / 1000).ToString("F1", System.Globalization.CultureInfo.InvariantCulture)} km"
                : $"{(int)DistanceMeters} m";
    }
}
