using CityFlow.Controllers;
using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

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
