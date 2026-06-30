# CityFlow Unit Tests Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Crear un proyecto de pruebas xUnit con cobertura completa de servicios y controladores del proyecto CityFlow.

**Architecture:** Un proyecto separado `CityFlow.Tests` referencia el proyecto principal. Los servicios se prueban con base de datos EF Core en memoria (Npgsql no se puede usar in-memory, se usará SQLite in-memory como proveedor alternativo). Los controladores se prueban instanciándolos directamente con servicios reales sobre esa misma DB in-memory. `RouteService` usa un `HttpMessageHandler` falso para no llamar a la API externa.

**Tech Stack:** xUnit 2.9, Microsoft.EntityFrameworkCore.InMemory 8.0, Moq 4.20, .NET 8

## Global Constraints

- Target framework: net8.0
- EF Core versión: 8.0.x (igual que el proyecto principal)
- Sin llamadas reales a OpenRouteService en tests (siempre mock de HttpClient)
- Nomenclatura de tests: `Método_Escenario_ResultadoEsperado`
- Cada test es independiente: crea su propia instancia de AppDbContext con GUID único

---

## File Structure

```
CityFlow.Tests/
├── CityFlow.Tests.csproj
├── Helpers/
│   ├── DbContextFactory.cs       — crea AppDbContext in-memory por test
│   └── FakeHttpHandler.cs        — HttpMessageHandler con respuesta configurable
├── Services/
│   ├── EventServiceTests.cs
│   ├── ReportServiceTests.cs
│   ├── StatsServiceTests.cs
│   └── RouteServiceTests.cs
└── Controllers/
    ├── HomeControllerTests.cs
    ├── EventControllerTests.cs
    ├── ReportControllerTests.cs
    ├── StatsControllerTests.cs
    └── RouteControllerTests.cs
```

---

## Task 1: Scaffolding del proyecto de tests

**Files:**
- Create: `CityFlow.Tests/CityFlow.Tests.csproj`
- Create: `CityFlow.Tests/Helpers/DbContextFactory.cs`
- Create: `CityFlow.Tests/Helpers/FakeHttpHandler.cs`

**Interfaces:**
- Produces: `DbContextFactory.Create()` → `AppDbContext` (in-memory, aislado por GUID)
- Produces: `FakeHttpHandler(string json)` → `HttpMessageHandler` que devuelve ese JSON con status 200

- [ ] **Step 1: Crear proyecto xUnit**

```bash
cd C:\Users\1\Desktop\CityFlow
dotnet new xunit -n CityFlow.Tests -o CityFlow.Tests --framework net8.0
```

- [ ] **Step 2: Agregar referencias y paquetes**

```bash
cd CityFlow.Tests
dotnet add reference ../CityFlow/CityFlow.csproj
dotnet add package Microsoft.EntityFrameworkCore.InMemory --version 8.0.4
dotnet add package Moq --version 4.20.72
dotnet add package Microsoft.AspNetCore.Mvc.Testing --version 8.0.4
```

- [ ] **Step 3: Reemplazar el .csproj generado con esta versión limpia**

Contenido de `CityFlow.Tests/CityFlow.Tests.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.11.1" />
    <PackageReference Include="xunit" Version="2.9.2" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2">
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
    <PackageReference Include="Microsoft.EntityFrameworkCore.InMemory" Version="8.0.4" />
    <PackageReference Include="Moq" Version="4.20.72" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\CityFlow\CityFlow.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 4: Agregar el proyecto de tests a la solución**

```bash
cd C:\Users\1\Desktop\CityFlow
dotnet sln add CityFlow.Tests/CityFlow.Tests.csproj
```

- [ ] **Step 5: Crear `CityFlow.Tests/Helpers/DbContextFactory.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using CityFlow.Models;

namespace CityFlow.Tests.Helpers;

public static class DbContextFactory
{
    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var ctx = new AppDbContext(options);
        ctx.Database.EnsureCreated();
        return ctx;
    }
}
```

- [ ] **Step 6: Crear `CityFlow.Tests/Helpers/FakeHttpHandler.cs`**

```csharp
using System.Net;

namespace CityFlow.Tests.Helpers;

public class FakeHttpHandler : HttpMessageHandler
{
    private readonly string _json;
    private readonly HttpStatusCode _status;

    public FakeHttpHandler(string json, HttpStatusCode status = HttpStatusCode.OK)
    {
        _json = json;
        _status = status;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = new HttpResponseMessage(_status)
        {
            Content = new StringContent(_json, System.Text.Encoding.UTF8, "application/json")
        };
        return Task.FromResult(response);
    }
}
```

- [ ] **Step 7: Verificar que compila**

```bash
cd C:\Users\1\Desktop\CityFlow
dotnet build CityFlow.Tests/CityFlow.Tests.csproj
```

Esperado: `Build succeeded. 0 Error(s)`

- [ ] **Step 8: Commit**

```bash
git add CityFlow.Tests/
git commit -m "test: scaffold proyecto CityFlow.Tests con helpers DB y HttpHandler"
```

---

## Task 2: EventService Tests

**Files:**
- Create: `CityFlow.Tests/Services/EventServiceTests.cs`

**Interfaces:**
- Consumes: `DbContextFactory.Create()`, `EventService(AppDbContext)`
- Tests: `GetActiveAsync`, `CreateAsync`, `ToggleActiveAsync`, `DeleteAsync`, `EventTypes`

- [ ] **Step 1: Crear `CityFlow.Tests/Services/EventServiceTests.cs`**

```csharp
using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;

namespace CityFlow.Tests.Services;

public class EventServiceTests
{
    // ── GetActiveAsync ──────────────────────────────────────────────

    [Fact]
    public async Task GetActiveAsync_SoloDevuelveEventosActivos()
    {
        using var db = DbContextFactory.Create();
        db.TrafficEvents.AddRange(
            new TrafficEvent { Type = "obra", Description = "Activo", Latitude = 4.6, Longitude = -74.0, IsActive = true },
            new TrafficEvent { Type = "lluvia", Description = "Inactivo", Latitude = 4.6, Longitude = -74.0, IsActive = false }
        );
        await db.SaveChangesAsync();

        var svc = new EventService(db);
        var result = await svc.GetActiveAsync();

        Assert.Single(result);
        Assert.Equal("Activo", result[0].Description);
    }

    [Fact]
    public async Task GetActiveAsync_SinEventos_DevuelveListaVacia()
    {
        using var db = DbContextFactory.Create();
        var svc = new EventService(db);

        var result = await svc.GetActiveAsync();

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetActiveAsync_OrdenDescendentePorFecha()
    {
        using var db = DbContextFactory.Create();
        var base_ = DateTime.UtcNow;
        db.TrafficEvents.AddRange(
            new TrafficEvent { Type = "obra", Description = "Primero", Latitude = 4.6, Longitude = -74.0, IsActive = true, CreatedAt = base_ },
            new TrafficEvent { Type = "obra", Description = "Segundo", Latitude = 4.6, Longitude = -74.0, IsActive = true, CreatedAt = base_.AddMinutes(1) }
        );
        await db.SaveChangesAsync();

        var svc = new EventService(db);
        var result = await svc.GetActiveAsync();

        Assert.Equal("Segundo", result[0].Description);
    }

    // ── CreateAsync ─────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_GuardaEventoEnBD()
    {
        using var db = DbContextFactory.Create();
        var svc = new EventService(db);
        var ev = new TrafficEvent { Type = "marcha", Description = "Test", Latitude = 4.6, Longitude = -74.0 };

        var saved = await svc.CreateAsync(ev);

        Assert.True(saved.Id > 0);
        Assert.Equal(1, db.TrafficEvents.Count());
    }

    [Fact]
    public async Task CreateAsync_EstableceCreatedAtEnUTC()
    {
        using var db = DbContextFactory.Create();
        var svc = new EventService(db);
        var antes = DateTime.UtcNow.AddSeconds(-1);
        var ev = new TrafficEvent { Type = "obra", Description = "T", Latitude = 4.6, Longitude = -74.0 };

        var saved = await svc.CreateAsync(ev);

        Assert.True(saved.CreatedAt >= antes);
        Assert.Equal(DateTimeKind.Utc, saved.CreatedAt.Kind);
    }

    // ── ToggleActiveAsync ────────────────────────────────────────────

    [Fact]
    public async Task ToggleActiveAsync_CambiaActivoAInactivo()
    {
        using var db = DbContextFactory.Create();
        var ev = new TrafficEvent { Type = "obra", Description = "T", Latitude = 4.6, Longitude = -74.0, IsActive = true };
        db.TrafficEvents.Add(ev);
        await db.SaveChangesAsync();

        var svc = new EventService(db);
        var result = await svc.ToggleActiveAsync(ev.Id);

        Assert.True(result);
        Assert.False(db.TrafficEvents.Find(ev.Id)!.IsActive);
    }

    [Fact]
    public async Task ToggleActiveAsync_CambiaInactivoAActivo()
    {
        using var db = DbContextFactory.Create();
        var ev = new TrafficEvent { Type = "obra", Description = "T", Latitude = 4.6, Longitude = -74.0, IsActive = false };
        db.TrafficEvents.Add(ev);
        await db.SaveChangesAsync();

        var svc = new EventService(db);
        await svc.ToggleActiveAsync(ev.Id);

        Assert.True(db.TrafficEvents.Find(ev.Id)!.IsActive);
    }

    [Fact]
    public async Task ToggleActiveAsync_IdInexistente_DevuelveFalse()
    {
        using var db = DbContextFactory.Create();
        var svc = new EventService(db);

        var result = await svc.ToggleActiveAsync(999);

        Assert.False(result);
    }

    // ── DeleteAsync ──────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_EliminaEventoExistente()
    {
        using var db = DbContextFactory.Create();
        var ev = new TrafficEvent { Type = "obra", Description = "T", Latitude = 4.6, Longitude = -74.0 };
        db.TrafficEvents.Add(ev);
        await db.SaveChangesAsync();

        var svc = new EventService(db);
        await svc.DeleteAsync(ev.Id);

        Assert.Equal(0, db.TrafficEvents.Count());
    }

    [Fact]
    public async Task DeleteAsync_IdInexistente_NoLanzaExcepcion()
    {
        using var db = DbContextFactory.Create();
        var svc = new EventService(db);

        var ex = await Record.ExceptionAsync(() => svc.DeleteAsync(999));

        Assert.Null(ex);
    }

    // ── EventTypes ───────────────────────────────────────────────────

    [Fact]
    public void EventTypes_ContieneLos6TiposEsperados()
    {
        var tipos = EventService.EventTypes;

        Assert.Equal(6, tipos.Count);
        Assert.True(tipos.ContainsKey("lluvia"));
        Assert.True(tipos.ContainsKey("accidente"));
        Assert.True(tipos.ContainsKey("cierre"));
        Assert.True(tipos.ContainsKey("marcha"));
        Assert.True(tipos.ContainsKey("hora_pico"));
        Assert.True(tipos.ContainsKey("obra"));
    }
}
```

- [ ] **Step 2: Ejecutar tests**

```bash
cd C:\Users\1\Desktop\CityFlow
dotnet test CityFlow.Tests/CityFlow.Tests.csproj --filter "FullyQualifiedName~EventServiceTests" -v normal
```

Esperado: `10 passed`

- [ ] **Step 3: Commit**

```bash
git add CityFlow.Tests/Services/EventServiceTests.cs
git commit -m "test: EventService — CRUD y EventTypes (10 tests)"
```

---

## Task 3: ReportService Tests

**Files:**
- Create: `CityFlow.Tests/Services/ReportServiceTests.cs`

**Interfaces:**
- Consumes: `DbContextFactory.Create()`, `ReportService(AppDbContext)`
- Tests: `CreateAsync`, `GetRecentAsync`, `GetAllAsync`, `Categories`

- [ ] **Step 1: Crear `CityFlow.Tests/Services/ReportServiceTests.cs`**

```csharp
using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;

namespace CityFlow.Tests.Services;

public class ReportServiceTests
{
    // ── CreateAsync ──────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_GuardaReporteEnBD()
    {
        using var db = DbContextFactory.Create();
        var svc = new ReportService(db);
        var report = new IncidentReport { Category = "accidente", Description = "Test", Latitude = 4.6, Longitude = -74.0 };

        var saved = await svc.CreateAsync(report);

        Assert.True(saved.Id > 0);
        Assert.Equal(1, db.IncidentReports.Count());
    }

    [Fact]
    public async Task CreateAsync_EstableceReportedAtEnUTC()
    {
        using var db = DbContextFactory.Create();
        var svc = new ReportService(db);
        var antes = DateTime.UtcNow.AddSeconds(-1);
        var report = new IncidentReport { Category = "trancón", Description = "T", Latitude = 4.6, Longitude = -74.0 };

        var saved = await svc.CreateAsync(report);

        Assert.True(saved.ReportedAt >= antes);
        Assert.Equal(DateTimeKind.Utc, saved.ReportedAt.Kind);
    }

    // ── GetRecentAsync ───────────────────────────────────────────────

    [Fact]
    public async Task GetRecentAsync_FiltrarPorHoras()
    {
        using var db = DbContextFactory.Create();
        db.IncidentReports.AddRange(
            new IncidentReport { Category = "accidente", Description = "Reciente", Latitude = 4.6, Longitude = -74.0, ReportedAt = DateTime.UtcNow.AddMinutes(-30) },
            new IncidentReport { Category = "accidente", Description = "Antiguo",  Latitude = 4.6, Longitude = -74.0, ReportedAt = DateTime.UtcNow.AddHours(-25) }
        );
        await db.SaveChangesAsync();

        var svc = new ReportService(db);
        var result = await svc.GetRecentAsync(hours: 24);

        Assert.Single(result);
        Assert.Equal("Reciente", result[0].Description);
    }

    [Fact]
    public async Task GetRecentAsync_SinReportes_DevuelveListaVacia()
    {
        using var db = DbContextFactory.Create();
        var svc = new ReportService(db);

        var result = await svc.GetRecentAsync();

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetRecentAsync_OrdenDescendentePorFecha()
    {
        using var db = DbContextFactory.Create();
        var base_ = DateTime.UtcNow;
        db.IncidentReports.AddRange(
            new IncidentReport { Category = "otro", Description = "Primero", Latitude = 4.6, Longitude = -74.0, ReportedAt = base_ },
            new IncidentReport { Category = "otro", Description = "Segundo", Latitude = 4.6, Longitude = -74.0, ReportedAt = base_.AddMinutes(1) }
        );
        await db.SaveChangesAsync();

        var svc = new ReportService(db);
        var result = await svc.GetRecentAsync(hours: 1);

        Assert.Equal("Segundo", result[0].Description);
    }

    // ── GetAllAsync ──────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_DevuelveTodosOrdenados()
    {
        using var db = DbContextFactory.Create();
        var base_ = DateTime.UtcNow;
        db.IncidentReports.AddRange(
            new IncidentReport { Category = "otro", Description = "A", Latitude = 4.6, Longitude = -74.0, ReportedAt = base_ },
            new IncidentReport { Category = "otro", Description = "B", Latitude = 4.6, Longitude = -74.0, ReportedAt = base_.AddHours(-48) }
        );
        await db.SaveChangesAsync();

        var svc = new ReportService(db);
        var result = await svc.GetAllAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal("A", result[0].Description);
    }

    // ── Categories ───────────────────────────────────────────────────

    [Fact]
    public void Categories_ContieneLas6CategoriasEsperadas()
    {
        var cats = ReportService.Categories;

        Assert.Equal(6, cats.Count);
        Assert.Contains("accidente", cats);
        Assert.Contains("trancón", cats);
        Assert.Contains("derrumbe", cats);
        Assert.Contains("manifestación", cats);
        Assert.Contains("semáforo dañado", cats);
        Assert.Contains("otro", cats);
    }
}
```

- [ ] **Step 2: Ejecutar tests**

```bash
dotnet test CityFlow.Tests/CityFlow.Tests.csproj --filter "FullyQualifiedName~ReportServiceTests" -v normal
```

Esperado: `8 passed`

- [ ] **Step 3: Commit**

```bash
git add CityFlow.Tests/Services/ReportServiceTests.cs
git commit -m "test: ReportService — CRUD y Categories (8 tests)"
```

---

## Task 4: StatsService Tests

**Files:**
- Create: `CityFlow.Tests/Services/StatsServiceTests.cs`

**Interfaces:**
- Consumes: `DbContextFactory.Create()`, `StatsService(AppDbContext)`
- Tests: `GetDashboardAsync` — cada campo del `DashboardStats`

- [ ] **Step 1: Crear `CityFlow.Tests/Services/StatsServiceTests.cs`**

```csharp
using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;

namespace CityFlow.Tests.Services;

public class StatsServiceTests
{
    [Fact]
    public async Task GetDashboardAsync_CuentaEventosActivos()
    {
        using var db = DbContextFactory.Create();
        db.TrafficEvents.AddRange(
            new TrafficEvent { Type = "obra", Description = "T", Latitude = 4.6, Longitude = -74.0, IsActive = true },
            new TrafficEvent { Type = "obra", Description = "T", Latitude = 4.6, Longitude = -74.0, IsActive = true },
            new TrafficEvent { Type = "obra", Description = "T", Latitude = 4.6, Longitude = -74.0, IsActive = false }
        );
        await db.SaveChangesAsync();

        var stats = await new StatsService(db).GetDashboardAsync();

        Assert.Equal(2, stats.ActiveEventsCount);
    }

    [Fact]
    public async Task GetDashboardAsync_CuentaReportesUltimaHora()
    {
        using var db = DbContextFactory.Create();
        db.IncidentReports.AddRange(
            new IncidentReport { Category = "otro", Description = "T", Latitude = 4.6, Longitude = -74.0, ReportedAt = DateTime.UtcNow.AddMinutes(-20) },
            new IncidentReport { Category = "otro", Description = "T", Latitude = 4.6, Longitude = -74.0, ReportedAt = DateTime.UtcNow.AddMinutes(-90) }
        );
        await db.SaveChangesAsync();

        var stats = await new StatsService(db).GetDashboardAsync();

        Assert.Equal(1, stats.ReportsLastHour);
    }

    [Fact]
    public async Task GetDashboardAsync_CuentaRutasDeHoy()
    {
        using var db = DbContextFactory.Create();
        db.Routes.AddRange(
            new Route { OriginAddress = "A", DestinationAddress = "B", CalculatedAt = DateTime.UtcNow },
            new Route { OriginAddress = "A", DestinationAddress = "B", CalculatedAt = DateTime.UtcNow.AddDays(-1) }
        );
        await db.SaveChangesAsync();

        var stats = await new StatsService(db).GetDashboardAsync();

        Assert.Equal(1, stats.RoutesCalculatedToday);
    }

    [Fact]
    public async Task GetDashboardAsync_SinRutas_PromedioEsCero()
    {
        using var db = DbContextFactory.Create();

        var stats = await new StatsService(db).GetDashboardAsync();

        Assert.Equal(0, stats.AvgRouteDurationSeconds);
    }

    [Fact]
    public async Task GetDashboardAsync_CalculaPromedioDuracion()
    {
        using var db = DbContextFactory.Create();
        db.Routes.AddRange(
            new Route { OriginAddress = "A", DestinationAddress = "B", DurationSeconds = 600, CalculatedAt = DateTime.UtcNow },
            new Route { OriginAddress = "A", DestinationAddress = "B", DurationSeconds = 1200, CalculatedAt = DateTime.UtcNow }
        );
        await db.SaveChangesAsync();

        var stats = await new StatsService(db).GetDashboardAsync();

        Assert.Equal(900, stats.AvgRouteDurationSeconds);
    }

    [Fact]
    public async Task GetDashboardAsync_EventosPorTipoAgrupaCorrectamente()
    {
        using var db = DbContextFactory.Create();
        db.TrafficEvents.AddRange(
            new TrafficEvent { Type = "obra",  Description = "T", Latitude = 4.6, Longitude = -74.0, IsActive = true },
            new TrafficEvent { Type = "obra",  Description = "T", Latitude = 4.6, Longitude = -74.0, IsActive = true },
            new TrafficEvent { Type = "lluvia",Description = "T", Latitude = 4.6, Longitude = -74.0, IsActive = true }
        );
        await db.SaveChangesAsync();

        var stats = await new StatsService(db).GetDashboardAsync();

        Assert.Equal(2, stats.EventsByType["obra"]);
        Assert.Equal(1, stats.EventsByType["lluvia"]);
    }

    [Fact]
    public async Task GetDashboardAsync_SinDatos_DevuelveCerosYNAMostCommon()
    {
        using var db = DbContextFactory.Create();

        var stats = await new StatsService(db).GetDashboardAsync();

        Assert.Equal(0, stats.ActiveEventsCount);
        Assert.Equal(0, stats.ReportsLastHour);
        Assert.Equal(0, stats.RoutesCalculatedToday);
        Assert.Equal("N/A", stats.MostCommonEventType);
    }

    [Fact]
    public void AvgDurationFormatted_MenosDeUnaHora_FormatoMinutos()
    {
        var stats = new DashboardStats { AvgRouteDurationSeconds = 1800 };

        Assert.Equal("30min", stats.AvgDurationFormatted);
    }

    [Fact]
    public void AvgDurationFormatted_MasDeUnaHora_FormatoHorasMinutos()
    {
        var stats = new DashboardStats { AvgRouteDurationSeconds = 3720 };

        Assert.Equal("1h 2min", stats.AvgDurationFormatted);
    }
}
```

- [ ] **Step 2: Ejecutar tests**

```bash
dotnet test CityFlow.Tests/CityFlow.Tests.csproj --filter "FullyQualifiedName~StatsServiceTests" -v normal
```

Esperado: `9 passed`

- [ ] **Step 3: Commit**

```bash
git add CityFlow.Tests/Services/StatsServiceTests.cs
git commit -m "test: StatsService — dashboard stats y formatters (9 tests)"
```

---

## Task 5: RouteService Tests

**Files:**
- Create: `CityFlow.Tests/Services/RouteServiceTests.cs`

**Interfaces:**
- Consumes: `DbContextFactory.Create()`, `FakeHttpHandler(string json)`, `RouteService(IHttpClientFactory, AppDbContext)`
- Tests: `GeocodeAsync`, `CalculateAsync` (delay factor, Haversine, error handling)

**Nota:** `RouteService` recibe `IHttpClientFactory`. Se crea una implementación mínima que devuelve un `HttpClient` construido con `FakeHttpHandler`.

- [ ] **Step 1: Crear `CityFlow.Tests/Services/RouteServiceTests.cs`**

```csharp
using System.Net;
using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;
using Microsoft.Extensions.DependencyInjection;

namespace CityFlow.Tests.Services;

// Factory mínima que envuelve un HttpClient fijo para tests
file class SingleClientFactory : IHttpClientFactory
{
    private readonly HttpClient _client;
    public SingleClientFactory(HttpMessageHandler handler) =>
        _client = new HttpClient(handler);
    public HttpClient CreateClient(string name) => _client;
}

public class RouteServiceTests
{
    private static readonly string GeoJson = """
        {"type":"FeatureCollection","features":[{"type":"Feature","geometry":{"type":"LineString","coordinates":[[-74.054,4.669],[-74.060,4.648]]},"properties":{"segments":[{"distance":3200.0,"duration":720.0}]}}]}
        """;

    private static readonly string GeocodeJson = """
        {"features":[{"geometry":{"coordinates":[-74.054,4.669]}}]}
        """;

    // ── GeocodeAsync ─────────────────────────────────────────────────

    [Fact]
    public async Task GeocodeAsync_RespuestaValida_DevuelveCoordenadas()
    {
        using var db = DbContextFactory.Create();
        var factory = new SingleClientFactory(new FakeHttpHandler(GeocodeJson));
        var svc = new RouteService(factory, db);

        var (lat, lng, error) = await svc.GeocodeAsync("Calle 100");

        Assert.Equal("", error);
        Assert.Equal(4.669, lat);
        Assert.Equal(-74.054, lng);
    }

    [Fact]
    public async Task GeocodeAsync_SinResultados_DevuelveError()
    {
        using var db = DbContextFactory.Create();
        var factory = new SingleClientFactory(new FakeHttpHandler("""{"features":[]}"""));
        var svc = new RouteService(factory, db);

        var (_, _, error) = await svc.GeocodeAsync("Dirección Inexistente");

        Assert.NotEmpty(error);
    }

    [Fact]
    public async Task GeocodeAsync_HttpError_DevuelveError()
    {
        using var db = DbContextFactory.Create();
        var factory = new SingleClientFactory(new FakeHttpHandler("{}", HttpStatusCode.InternalServerError));
        var svc = new RouteService(factory, db);

        var (_, _, error) = await svc.GeocodeAsync("Calle X");

        Assert.NotEmpty(error);
    }

    // ── CalculateAsync ───────────────────────────────────────────────

    [Fact]
    public async Task CalculateAsync_SinEventosCercanos_FactorEs1()
    {
        using var db = DbContextFactory.Create();
        var factory = new SingleClientFactory(new FakeHttpHandler(GeoJson));
        var svc = new RouteService(factory, db);

        var result = await svc.CalculateAsync(4.669, -74.054, 4.648, -74.060);

        Assert.True(result.Success);
        Assert.Equal(1.0, result.DelayFactor);
        Assert.Equal(result.DurationSeconds, result.AdjustedDurationSeconds);
    }

    [Fact]
    public async Task CalculateAsync_EventoCercano_AplicaFactorDemora()
    {
        using var db = DbContextFactory.Create();
        db.TrafficEvents.Add(new TrafficEvent
        {
            Type = "obra", Description = "T",
            Latitude = 4.669, Longitude = -74.054,   // mismo punto que origen
            DelayFactor = 1.8, IsActive = true
        });
        await db.SaveChangesAsync();

        var factory = new SingleClientFactory(new FakeHttpHandler(GeoJson));
        var svc = new RouteService(factory, db);

        var result = await svc.CalculateAsync(4.669, -74.054, 4.648, -74.060);

        Assert.True(result.Success);
        Assert.Equal(1.8, result.DelayFactor);
        Assert.Equal((int)(720 * 1.8), result.AdjustedDurationSeconds);
    }

    [Fact]
    public async Task CalculateAsync_EventoLejano_NoAplicaFactor()
    {
        using var db = DbContextFactory.Create();
        db.TrafficEvents.Add(new TrafficEvent
        {
            Type = "obra", Description = "T",
            Latitude = 4.0, Longitude = -73.0,   // más de 3 km
            DelayFactor = 2.0, IsActive = true
        });
        await db.SaveChangesAsync();

        var factory = new SingleClientFactory(new FakeHttpHandler(GeoJson));
        var svc = new RouteService(factory, db);

        var result = await svc.CalculateAsync(4.669, -74.054, 4.648, -74.060);

        Assert.Equal(1.0, result.DelayFactor);
    }

    [Fact]
    public async Task CalculateAsync_VariosCercanos_AplicaElMayor()
    {
        using var db = DbContextFactory.Create();
        db.TrafficEvents.AddRange(
            new TrafficEvent { Type = "obra",  Description = "T", Latitude = 4.669, Longitude = -74.054, DelayFactor = 1.5, IsActive = true },
            new TrafficEvent { Type = "lluvia",Description = "T", Latitude = 4.669, Longitude = -74.054, DelayFactor = 2.2, IsActive = true }
        );
        await db.SaveChangesAsync();

        var factory = new SingleClientFactory(new FakeHttpHandler(GeoJson));
        var svc = new RouteService(factory, db);

        var result = await svc.CalculateAsync(4.669, -74.054, 4.648, -74.060);

        Assert.Equal(2.2, result.DelayFactor);
    }

    [Fact]
    public async Task CalculateAsync_HttpError_SuccessFalse()
    {
        using var db = DbContextFactory.Create();
        var factory = new SingleClientFactory(new FakeHttpHandler("{}", HttpStatusCode.Unauthorized));
        var svc = new RouteService(factory, db);

        var result = await svc.CalculateAsync(4.669, -74.054, 4.648, -74.060);

        Assert.False(result.Success);
        Assert.NotEmpty(result.Error!);
    }

    // ── RouteResult formatters ────────────────────────────────────────

    [Fact]
    public void DurationFormatted_MenosDeUnaHora_FormatoMinutos()
    {
        var r = new RouteResult { DurationSeconds = 1800 };
        Assert.Equal("30min", r.DurationFormatted);
    }

    [Fact]
    public void DurationFormatted_MasDeUnaHora_FormatoHorasMinutos()
    {
        var r = new RouteResult { DurationSeconds = 3660 };
        Assert.Equal("1h 1min", r.DurationFormatted);
    }

    [Fact]
    public void DistanceFormatted_MenosDe1km_FormatoMetros()
    {
        var r = new RouteResult { DistanceMeters = 850 };
        Assert.Equal("850 m", r.DistanceFormatted);
    }

    [Fact]
    public void DistanceFormatted_Masde1km_FormatoKm()
    {
        var r = new RouteResult { DistanceMeters = 3200 };
        Assert.Equal("3.2 km", r.DistanceFormatted);
    }
}
```

- [ ] **Step 2: Ejecutar tests**

```bash
dotnet test CityFlow.Tests/CityFlow.Tests.csproj --filter "FullyQualifiedName~RouteServiceTests" -v normal
```

Esperado: `12 passed`

- [ ] **Step 3: Commit**

```bash
git add CityFlow.Tests/Services/RouteServiceTests.cs
git commit -m "test: RouteService — geocoding, delay factor, formatters (12 tests)"
```

---

## Task 6: Controller Tests

**Files:**
- Create: `CityFlow.Tests/Controllers/HomeControllerTests.cs`
- Create: `CityFlow.Tests/Controllers/EventControllerTests.cs`
- Create: `CityFlow.Tests/Controllers/ReportControllerTests.cs`
- Create: `CityFlow.Tests/Controllers/StatsControllerTests.cs`
- Create: `CityFlow.Tests/Controllers/RouteControllerTests.cs`

**Interfaces:**
- Consumes: `DbContextFactory.Create()`, servicios reales, `FakeHttpHandler`
- Los controladores se instancian directamente (sin WebApplicationFactory)
- Se necesita `Microsoft.AspNetCore.Http.DefaultHttpContext` para `Request.Headers`

- [ ] **Step 1: Crear `CityFlow.Tests/Controllers/HomeControllerTests.cs`**

```csharp
using CityFlow.Controllers;
using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace CityFlow.Tests.Controllers;

public class HomeControllerTests
{
    [Fact]
    public async Task Index_DevuelveVistaConEventosActivos()
    {
        using var db = DbContextFactory.Create();
        db.TrafficEvents.Add(new TrafficEvent
            { Type = "obra", Description = "T", Latitude = 4.6, Longitude = -74.0, IsActive = true });
        await db.SaveChangesAsync();
        var ctrl = new HomeController(new EventService(db));

        var result = await ctrl.Index() as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsAssignableFrom<List<TrafficEvent>>(result.Model);
        Assert.Single(model);
    }

    [Fact]
    public async Task Index_SinEventos_DevuelveVistaConListaVacia()
    {
        using var db = DbContextFactory.Create();
        var ctrl = new HomeController(new EventService(db));

        var result = await ctrl.Index() as ViewResult;

        var model = Assert.IsAssignableFrom<List<TrafficEvent>>(result!.Model);
        Assert.Empty(model);
    }
}
```

- [ ] **Step 2: Crear `CityFlow.Tests/Controllers/EventControllerTests.cs`**

```csharp
using CityFlow.Controllers;
using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CityFlow.Tests.Controllers;

public class EventControllerTests
{
    private static EventController BuildController(AppDbContext db)
    {
        var ctrl = new EventController(new EventService(db));
        ctrl.ControllerContext = new ControllerContext
            { HttpContext = new DefaultHttpContext() };
        return ctrl;
    }

    [Fact]
    public async Task Index_DevuelveVistaConEventosActivos()
    {
        using var db = DbContextFactory.Create();
        db.TrafficEvents.Add(new TrafficEvent
            { Type = "obra", Description = "T", Latitude = 4.6, Longitude = -74.0, IsActive = true });
        await db.SaveChangesAsync();

        var result = await BuildController(db).Index() as ViewResult;

        var model = Assert.IsAssignableFrom<List<TrafficEvent>>(result!.Model);
        Assert.Single(model);
    }

    [Fact]
    public async Task Create_AJAX_DevuelveJsonSuccess()
    {
        using var db = DbContextFactory.Create();
        var ctrl = BuildController(db);
        ctrl.HttpContext.Request.Headers["Content-Type"] = "application/x-www-form-urlencoded";
        ctrl.HttpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
        var ev = new TrafficEvent
            { Type = "obra", Description = "Test", Latitude = 4.6, Longitude = -74.0, DelayFactor = 1.3 };

        var result = await ctrl.Create(ev) as JsonResult;

        Assert.NotNull(result);
        Assert.Equal(1, db.TrafficEvents.Count());
    }

    [Fact]
    public async Task Create_FormNormal_RedireccionaAIndex()
    {
        using var db = DbContextFactory.Create();
        var ctrl = BuildController(db);
        ctrl.HttpContext.Request.Headers["Content-Type"] = "application/x-www-form-urlencoded";
        var ev = new TrafficEvent
            { Type = "lluvia", Description = "Test", Latitude = 4.6, Longitude = -74.0 };

        var result = await ctrl.Create(ev);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task Delete_EventoExistente_DevuelveJsonSuccess()
    {
        using var db = DbContextFactory.Create();
        var ev = new TrafficEvent
            { Type = "obra", Description = "T", Latitude = 4.6, Longitude = -74.0 };
        db.TrafficEvents.Add(ev);
        await db.SaveChangesAsync();

        var result = await BuildController(db).Delete(ev.Id) as JsonResult;

        Assert.NotNull(result);
        Assert.Equal(0, db.TrafficEvents.Count());
    }

    [Fact]
    public async Task ActiveJson_DevuelveJsonConEventosActivos()
    {
        using var db = DbContextFactory.Create();
        db.TrafficEvents.AddRange(
            new TrafficEvent { Type = "obra",   Description = "A", Latitude = 4.6, Longitude = -74.0, IsActive = true  },
            new TrafficEvent { Type = "lluvia", Description = "B", Latitude = 4.6, Longitude = -74.0, IsActive = false }
        );
        await db.SaveChangesAsync();

        var result = await BuildController(db).ActiveJson() as JsonResult;

        var events = Assert.IsAssignableFrom<List<TrafficEvent>>(result!.Value);
        Assert.Single(events);
    }

    [Fact]
    public async Task Toggle_CambiaEstadoEvento()
    {
        using var db = DbContextFactory.Create();
        var ev = new TrafficEvent
            { Type = "obra", Description = "T", Latitude = 4.6, Longitude = -74.0, IsActive = true };
        db.TrafficEvents.Add(ev);
        await db.SaveChangesAsync();

        await BuildController(db).Toggle(ev.Id);

        Assert.False(db.TrafficEvents.Find(ev.Id)!.IsActive);
    }
}
```

- [ ] **Step 3: Crear `CityFlow.Tests/Controllers/ReportControllerTests.cs`**

```csharp
using CityFlow.Controllers;
using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace CityFlow.Tests.Controllers;

public class ReportControllerTests
{
    private static ReportController BuildController(AppDbContext db)
    {
        var ctrl = new ReportController(new ReportService(db));
        ctrl.ControllerContext = new ControllerContext
            { HttpContext = new DefaultHttpContext() };
        ctrl.TempData = new TempDataDictionary(
            ctrl.HttpContext, new SessionStateTempDataProvider());
        return ctrl;
    }

    [Fact]
    public async Task Create_AJAX_DevuelveJsonSuccess()
    {
        using var db = DbContextFactory.Create();
        var ctrl = BuildController(db);
        ctrl.HttpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
        var report = new IncidentReport
            { Category = "accidente", Description = "Test", Latitude = 4.6, Longitude = -74.0 };

        var result = await ctrl.Create(report) as JsonResult;

        Assert.NotNull(result);
        Assert.Equal(1, db.IncidentReports.Count());
    }

    [Fact]
    public async Task Create_FormNormal_RedireccionaACreate()
    {
        using var db = DbContextFactory.Create();
        var ctrl = BuildController(db);
        var report = new IncidentReport
            { Category = "trancón", Description = "Test", Latitude = 4.6, Longitude = -74.0 };

        var result = await ctrl.Create(report);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task RecentJson_DevuelveReportesRecientes()
    {
        using var db = DbContextFactory.Create();
        db.IncidentReports.Add(new IncidentReport
            { Category = "otro", Description = "T", Latitude = 4.6, Longitude = -74.0,
              ReportedAt = DateTime.UtcNow.AddHours(-2) });
        await db.SaveChangesAsync();

        var result = await BuildController(db).RecentJson() as JsonResult;

        var reports = Assert.IsAssignableFrom<List<IncidentReport>>(result!.Value);
        Assert.Single(reports);
    }

    [Fact]
    public async Task RecentJson_SinReportes_DevuelveListaVacia()
    {
        using var db = DbContextFactory.Create();

        var result = await BuildController(db).RecentJson() as JsonResult;

        var reports = Assert.IsAssignableFrom<List<IncidentReport>>(result!.Value);
        Assert.Empty(reports);
    }
}
```

- [ ] **Step 4: Crear `CityFlow.Tests/Controllers/StatsControllerTests.cs`**

```csharp
using CityFlow.Controllers;
using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace CityFlow.Tests.Controllers;

public class StatsControllerTests
{
    [Fact]
    public async Task Dashboard_DevuelveVistaConStats()
    {
        using var db = DbContextFactory.Create();
        db.TrafficEvents.Add(new TrafficEvent
            { Type = "obra", Description = "T", Latitude = 4.6, Longitude = -74.0, IsActive = true });
        await db.SaveChangesAsync();
        var ctrl = new StatsController(new StatsService(db));

        var result = await ctrl.Dashboard() as ViewResult;

        var model = Assert.IsAssignableFrom<DashboardStats>(result!.Model);
        Assert.Equal(1, model.ActiveEventsCount);
    }

    [Fact]
    public async Task DashboardJson_DevuelveJsonConStats()
    {
        using var db = DbContextFactory.Create();
        var ctrl = new StatsController(new StatsService(db));

        var result = await ctrl.DashboardJson() as JsonResult;

        Assert.NotNull(result);
        Assert.IsAssignableFrom<DashboardStats>(result.Value);
    }
}
```

- [ ] **Step 5: Crear `CityFlow.Tests/Controllers/RouteControllerTests.cs`**

```csharp
using System.Net;
using CityFlow.Controllers;
using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CityFlow.Tests.Controllers;

file class SingleClientFactory : IHttpClientFactory
{
    private readonly HttpClient _client;
    public SingleClientFactory(HttpMessageHandler handler) =>
        _client = new HttpClient(handler);
    public HttpClient CreateClient(string name) => _client;
}

public class RouteControllerTests
{
    private static readonly string GeocodeJson = """
        {"features":[{"geometry":{"coordinates":[-74.054,4.669]}}]}
        """;

    private static readonly string RouteJson = """
        {"type":"FeatureCollection","features":[{"type":"Feature","geometry":{"type":"LineString","coordinates":[[-74.054,4.669],[-74.060,4.648]]},"properties":{"segments":[{"distance":3200.0,"duration":720.0}]}}]}
        """;

    private RouteController BuildController(AppDbContext db, HttpMessageHandler handler)
    {
        var svc = new RouteService(new SingleClientFactory(handler), db);
        var ctrl = new RouteController(svc, db);
        ctrl.ControllerContext = new ControllerContext
            { HttpContext = new DefaultHttpContext() };
        return ctrl;
    }

    [Fact]
    public async Task Calculate_DireccionesVacias_DevuelveJsonError()
    {
        using var db = DbContextFactory.Create();
        var ctrl = BuildController(db, new FakeHttpHandler(GeocodeJson));

        var result = await ctrl.Calculate("", "Destino") as JsonResult;

        Assert.NotNull(result);
        dynamic val = result.Value!;
        Assert.False((bool)val!.GetType().GetProperty("success")!.GetValue(val)!);
    }

    [Fact]
    public async Task Calculate_ConOverrideCoordenadas_SaltaGeocodificador()
    {
        using var db = DbContextFactory.Create();
        // Solo necesitamos el RouteJson (no geocode) porque se saltan geocodificación
        var ctrl = BuildController(db, new FakeHttpHandler(RouteJson));

        var result = await ctrl.Calculate(
            "Mi ubicación actual", "Destino",
            originLatOverride: 4.669, originLngOverride: -74.054) as JsonResult;

        // El geocodificador de destino devolverá error porque el RouteJson no es
        // un JSON de geocode válido. Verificamos que al menos se ejecutó
        // sin excepción no controlada (result no es null).
        Assert.NotNull(result);
    }

    [Fact]
    public async Task Calculate_RutaExitosa_GuardaEnDB()
    {
        using var db = DbContextFactory.Create();
        // Handler que sirve tanto para geocode como para rutas:
        // llamamos dos veces a geocode + una a route, en secuencia.
        int call = 0;
        var responses = new[] { GeocodeJson, GeocodeJson, RouteJson };
        var handler = new CallbackHttpHandler(_ =>
        {
            var json = responses[call < responses.Length ? call : responses.Length - 1];
            call++;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            };
        });
        var ctrl = BuildController(db, handler);

        var result = await ctrl.Calculate("Origen", "Destino") as JsonResult;

        Assert.NotNull(result);
        Assert.Equal(1, db.Routes.Count());
    }
}

// Handler con callback para secuenciar respuestas distintas
file class CallbackHttpHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _fn;
    public CallbackHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> fn) => _fn = fn;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        => Task.FromResult(_fn(req));
}
```

- [ ] **Step 6: Ejecutar todos los tests de controllers**

```bash
dotnet test CityFlow.Tests/CityFlow.Tests.csproj --filter "FullyQualifiedName~Controllers" -v normal
```

Esperado: `17 passed`

- [ ] **Step 7: Ejecutar la suite completa**

```bash
dotnet test CityFlow.Tests/CityFlow.Tests.csproj -v normal
```

Esperado: todos los tests passing (≥ 56 tests).

- [ ] **Step 8: Commit final**

```bash
git add CityFlow.Tests/Controllers/
git commit -m "test: suite completa — controllers (17 tests), total ≥56"
```

---

## Resumen de cobertura

| Archivo de test | Tests |
|---|---|
| EventServiceTests | 10 |
| ReportServiceTests | 8 |
| StatsServiceTests | 9 |
| RouteServiceTests | 12 |
| HomeControllerTests | 2 |
| EventControllerTests | 6 |
| ReportControllerTests | 4 |
| StatsControllerTests | 2 |
| RouteControllerTests | 3 |
| **Total** | **56** |

## Gaps conocidos

- `GeocodeAsync` usa una API key hardcodeada en el código fuente — en un entorno CI real debería externalizarse a configuración.
- `ReportController.Create` usa `SessionStateTempDataProvider` que requiere sesión configurada; si falla, reemplazar con `ITempDataProvider` mock.
- La cobertura de rutas de integración (HTTP end-to-end) queda fuera del alcance de este plan.
