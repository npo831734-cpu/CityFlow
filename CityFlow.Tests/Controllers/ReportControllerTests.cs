using CityFlow.Controllers;
using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using Xunit;

namespace CityFlow.Tests.Controllers;

public class ReportControllerTests
{
    private static ReportController BuildController(AppDbContext db)
    {
        var ctrl = new ReportController(new ReportService(db));
        ctrl.ControllerContext = new ControllerContext
            { HttpContext = new DefaultHttpContext() };
        ctrl.TempData = new TempDataDictionary(
            ctrl.HttpContext, new Mock<ITempDataProvider>().Object);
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
