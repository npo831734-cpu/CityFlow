# 🚦 CityFlow — Gestión de Tráfico en Bogotá

Aplicación web para monitorear y gestionar eventos de tráfico en Bogotá en tiempo real.
Permite a los ciudadanos reportar incidentes y calcular rutas con estimación de demoras según los eventos activos en la ciudad.

---

## Características principales

- **Mapa interactivo** con eventos de tráfico en tiempo real (Leaflet + OpenStreetMap)
- **Cálculo de rutas** en vehículo con estimación de tiempo ajustada por tráfico
- **Reportes ciudadanos** de incidentes geolocalizados
- **Panel de administración** para crear, activar/desactivar y eliminar eventos
- **Dashboard de estadísticas** con métricas de la ciudad
- **Geolocalización** del usuario para usar su posición como punto de origen

---

## Tecnologías

| Capa | Tecnología |
|---|---|
| Backend | ASP.NET Core MVC (.NET 8) |
| Base de datos | PostgreSQL + Entity Framework Core |
| Mapas | Leaflet.js + OpenStreetMap |
| Geocodificación y rutas | OpenRouteService API (ORS) |
| Autenticación | Cookie Authentication (ASP.NET Core) |
| Tests | xUnit + EF Core InMemory |

---

## Requisitos previos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [PostgreSQL 15+](https://www.postgresql.org/download/)
- Visual Studio 2022 o VS Code

---

## Instalación y configuración

### 1. Clonar el repositorio

```bash
git clone https://github.com/tu-usuario/CityFlow.git
cd CityFlow
```

### 2. Configurar la base de datos

Crea una base de datos en PostgreSQL:

```sql
CREATE DATABASE cityflow;
```

### 3. Configurar la cadena de conexión

Edita el archivo `CityFlow/appsettings.json` y reemplaza la cadena de conexión:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=cityflow;Username=tu_usuario;Password=tu_contraseña"
  }
}
```

### 4. Aplicar las migraciones

```bash
cd CityFlow
dotnet ef database update
```

Esto crea las tablas e inserta los datos semilla (3 eventos de ejemplo + usuario admin).

### 5. Ejecutar la aplicación

```bash
dotnet run
```

La app estará disponible en `http://localhost:5000`

---

## Credenciales de administrador

| Campo | Valor |
|---|---|
| Usuario | `admin` |
| Contraseña | `cityflow2025` |

El administrador puede crear eventos de tráfico, activarlos/desactivarlos y eliminarlos desde la pestaña **Eventos**.

---

## Estructura del proyecto

```
CityFlow/
├── Controllers/          # Controladores MVC (Home, Event, Report, Route, Stats, Account)
├── Models/               # Entidades de la BD y AppDbContext
├── Services/             # Lógica de negocio (EventService, RouteService, etc.)
├── Views/                # Vistas Razor (.cshtml)
├── wwwroot/              # Archivos estáticos (CSS, JS, imágenes)
│   └── js/map.js         # Lógica del mapa Leaflet
└── Migrations/           # Migraciones de Entity Framework

CityFlow.Tests/
├── Services/             # Tests unitarios de servicios
├── Controllers/          # Tests de controladores
└── Helpers/              # FakeHttpHandler y DbContextFactory
```

---

## Ejecutar los tests

```bash
cd CityFlow.Tests
dotnet test
```

**58 tests** cubriendo servicios y controladores: EventService, ReportService, StatsService, RouteService, HomeController, EventController, ReportController, StatsController y RouteController.

---

## Funcionalidades por rol

### Ciudadano (sin login)
- Ver el mapa con eventos activos en tiempo real
- Calcular una ruta con tiempo estimado según el tráfico
- Reportar un incidente (accidente, trancón, derrumbe, etc.)

### Administrador (con login)
- Todo lo anterior
- Crear nuevos eventos de tráfico con tipo, descripción, coordenadas y factor de demora
- Activar / desactivar eventos existentes
- Eliminar eventos del mapa

---

## Autor

**Nicolas Ponce** — [estudiantepi269@gmail.com](mailto:estudiantepi269@gmail.com)
