using Microsoft.EntityFrameworkCore;

namespace CityFlow.Models
{
    /// <summary>
    /// Contexto principal de Entity Framework Core para CityFlow.
    /// Expone todas las tablas de la base de datos y configura datos semilla iniciales.
    /// </summary>
    public class AppDbContext : DbContext
    {
        /// <summary>
        /// Constructor que recibe las opciones de conexión (inyectadas por el DI container).
        /// </summary>
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // ─── Tablas de la base de datos ───────────────────────────────────────────

        /// <summary>Eventos de tráfico activos e históricos en Bogotá.</summary>
        public DbSet<TrafficEvent>   TrafficEvents   { get; set; }

        /// <summary>Reportes de incidentes enviados por los usuarios.</summary>
        public DbSet<IncidentReport> IncidentReports { get; set; }

        /// <summary>Rutas calculadas con su duración base y duración ajustada por eventos.</summary>
        public DbSet<Route>          Routes          { get; set; }

        /// <summary>Snapshots de estadísticas del dashboard (no se usa en la versión actual).</summary>
        public DbSet<TrafficStats>   TrafficStats    { get; set; }

        /// <summary>Usuarios del sistema (administradores).</summary>
        public DbSet<AppUser>        Users           { get; set; }

        /// <summary>
        /// Configura el modelo de datos y siembra datos iniciales en la base de datos.
        /// Se ejecuta una sola vez al crear la base de datos por primera vez.
        /// </summary>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Admin seed: usuario "admin", contraseña "cityflow2025"
            // La contraseña se almacena como hash SHA-256, nunca en texto plano
            modelBuilder.Entity<AppUser>().HasData(new AppUser
            {
                Id = 1,
                Username = "admin",
                PasswordHash = AppUser.Hash("cityflow2025")
            });

            // Datos semilla: eventos iniciales en Usaquén / Chapinero
            // Permiten que la app tenga contenido visible desde el primer lanzamiento
            modelBuilder.Entity<TrafficEvent>().HasData(
                new TrafficEvent
                {
                    Id = 1, Type = "hora_pico",
                    Description = "Hora pico matutina Calle 72 con Caracas",
                    Latitude = 4.6486, Longitude = -74.0628,
                    DelayFactor = 1.6,  // +60% de tiempo de viaje
                    IsActive = true,
                    CreatedAt = new DateTime(2024, 1, 1, 7, 0, 0, DateTimeKind.Utc)
                },
                new TrafficEvent
                {
                    Id = 2, Type = "obra",
                    Description = "Obra vial Carrera 15 con Calle 90",
                    Latitude = 4.6760, Longitude = -74.0521,
                    DelayFactor = 1.4,  // +40% de tiempo de viaje
                    IsActive = true,
                    CreatedAt = new DateTime(2024, 1, 1, 8, 0, 0, DateTimeKind.Utc)
                },
                new TrafficEvent
                {
                    Id = 3, Type = "accidente",
                    Description = "Accidente reportado Autopista Norte con Calle 100",
                    Latitude = 4.6890, Longitude = -74.0461,
                    DelayFactor = 1.8,  // +80% de tiempo de viaje
                    IsActive = false,   // Ya resuelto, se muestra como inactivo
                    CreatedAt = new DateTime(2024, 1, 1, 9, 0, 0, DateTimeKind.Utc)
                }
            );
        }
    }
}
