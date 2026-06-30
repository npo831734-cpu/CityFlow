using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;
using Xunit;

namespace CityFlow.Tests.Services;

public class ReportServiceTests
{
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
