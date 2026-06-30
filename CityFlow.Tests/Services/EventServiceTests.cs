using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;
using Xunit;

namespace CityFlow.Tests.Services;

/// <summary>
/// Tests unitarios para EventService.
/// Cada test crea su propia BD en memoria aislada vía DbContextFactory.
/// </summary>
public class EventServiceTests
{
    [Fact]
    public async Task GetActiveAsync_SoloDevuelveEventosActivos()
    {
        using var db = DbContextFactory.Create();
        db.TrafficEvents.AddRange(
            new TrafficEvent { Type = "obra",   Description = "Activo",   Latitude = 4.6, Longitude = -74.0, IsActive = true  },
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

        // El más reciente debe estar primero
        Assert.Equal("Segundo", result[0].Description);
    }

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

        // Delete con ID inexistente debe ser silencioso (no idempotente lanza excepción)
        var ex = await Record.ExceptionAsync(() => svc.DeleteAsync(999));

        Assert.Null(ex);
    }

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
