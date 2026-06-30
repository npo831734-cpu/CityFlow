using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;
using Xunit;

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
            new TrafficEvent { Type = "obra",   Description = "T", Latitude = 4.6, Longitude = -74.0, IsActive = true },
            new TrafficEvent { Type = "obra",   Description = "T", Latitude = 4.6, Longitude = -74.0, IsActive = true },
            new TrafficEvent { Type = "lluvia", Description = "T", Latitude = 4.6, Longitude = -74.0, IsActive = true }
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
