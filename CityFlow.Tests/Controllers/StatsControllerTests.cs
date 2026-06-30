using CityFlow.Controllers;
using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;
using Microsoft.AspNetCore.Mvc;
using Xunit;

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
