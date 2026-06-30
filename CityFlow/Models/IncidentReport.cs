namespace CityFlow.Models
{
    /// <summary>
    /// Representa un reporte de incidente enviado por un ciudadano.
    /// Los reportes se muestran en el mapa con un ícono de alerta y contribuyen
    /// a las estadísticas del dashboard.
    /// </summary>
    public class IncidentReport
    {
        /// <summary>Identificador único del reporte (clave primaria).</summary>
        public int Id { get; set; }

        /// <summary>
        /// Tipo de entrada usado para crear el reporte.
        /// Valores posibles: "text" | "voice"
        /// </summary>
        public string InputType { get; set; } = "text";

        /// <summary>Descripción del incidente redactada o transcrita.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Texto transcrito de la nota de voz, si el usuario usó audio.
        /// Null cuando InputType es "text".
        /// </summary>
        public string? VoiceTranscription { get; set; }

        /// <summary>Latitud geográfica donde ocurrió el incidente (WGS-84).</summary>
        public double Latitude { get; set; }

        /// <summary>Longitud geográfica donde ocurrió el incidente (WGS-84).</summary>
        public double Longitude { get; set; }

        /// <summary>Nombre del sector o zona de la ciudad donde ocurrió el incidente.</summary>
        public string Zone { get; set; } = "Usaquén/Chapinero";

        /// <summary>
        /// Categoría del incidente. Valores posibles:
        /// accidente | trancón | derrumbe | manifestación | semáforo dañado | otro
        /// </summary>
        public string Category { get; set; } = "otro";

        /// <summary>Fecha y hora (UTC) en que se envió el reporte.</summary>
        public DateTime ReportedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indica si el reporte fue verificado por un administrador.
        /// Los reportes no verificados aún son visibles en el mapa.
        /// </summary>
        public bool IsVerified { get; set; } = false;
    }
}
