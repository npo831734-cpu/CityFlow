using CityFlow.Controllers;
using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;
using Microsoft.AspNetCore.Mvc;
using Xunit;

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
