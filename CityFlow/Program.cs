// Punto de entrada principal de la aplicación CityFlow.
// Configura servicios, middleware y rutas del servidor web ASP.NET Core.

using Microsoft.EntityFrameworkCore;
using CityFlow.Models;
using CityFlow.Services;

// Forzar cultura invariante globalmente para evitar problemas de localización
// en el model binding (p.ej. decimales con coma en español → 1,3 se leería como 13).
// Esto afecta a TODOS los controllers y el formateo de números en todo el proceso.
System.Globalization.CultureInfo.DefaultThreadCurrentCulture   = System.Globalization.CultureInfo.InvariantCulture;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = System.Globalization.CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// Registrar soporte para controladores MVC con vistas Razor
builder.Services.AddControllersWithViews();

// Configurar autenticación basada en cookies con el esquema "CityFlowCookie"
builder.Services.AddAuthentication("CityFlowCookie")
    .AddCookie("CityFlowCookie", o =>
    {
        o.LoginPath  = "/Account/Login";   // Redirige aquí si no está autenticado
        o.LogoutPath = "/Account/Logout";  // Endpoint para cerrar sesión
        o.ExpireTimeSpan = TimeSpan.FromHours(8); // La sesión dura 8 horas
    });

// Registrar el contexto de base de datos PostgreSQL usando la cadena de conexión del appsettings.json
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Registrar el cliente HTTP (necesario para que RouteService llame a la API de ORS)
builder.Services.AddHttpClient();

// Registrar los servicios de negocio con ciclo de vida Scoped (una instancia por request HTTP)
builder.Services.AddScoped<RouteService>();
builder.Services.AddScoped<EventService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<StatsService>();

var app = builder.Build();

// Aplicar migraciones automáticamente al iniciar.
// Esto crea las tablas e inserta los datos semilla sin necesidad de
// correr "dotnet ef database update" manualmente en el contenedor.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// En producción, capturar errores no controlados y mostrar página de error amigable
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

// Servir archivos estáticos desde wwwroot (CSS, JS, imágenes)
app.UseStaticFiles();

// Habilitar el enrutamiento de peticiones
app.UseRouting();

// El middleware de autenticación debe ir ANTES que el de autorización
app.UseAuthentication();
app.UseAuthorization();

// Ruta por defecto: {controller}/{action}/{id?}
// Si no se especifica controller, va a HomeController.Index
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
