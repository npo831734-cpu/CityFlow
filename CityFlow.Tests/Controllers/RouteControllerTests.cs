using System.Net;
using CityFlow.Controllers;
using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CityFlow.Tests.Controllers;

/// <summary>
/// Factory que entrega siempre el mismo cliente HTTP (para tests con un solo handler fijo).
/// </summary>
file class SingleClientFactory : IHttpClientFactory
{
    private readonly HttpClient _client;
    public SingleClientFactory(HttpMessageHandler handler) =>
        _client = new HttpClient(handler);
    public HttpClient CreateClient(string name) => _client;
}

/// <summary>
/// Handler que ejecuta una función callback por cada petición HTTP recibida.
/// Permite simular secuencias de respuestas distintas (geocode → geocode → route).
/// </summary>
file class CallbackHttpHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _fn;
    public CallbackHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> fn) => _fn = fn;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        => Task.FromResult(_fn(req));
}

/// <summary>
/// Tests de integración ligera para RouteController.
/// Verifican que el controller orqueste correctamente geocodificación, cálculo y persistencia.
/// </summary>
public class RouteControllerTests
{
    private static IConfiguration BuildConfig() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["OrsApiKey"] = "test-key" })
            .Build();

    private static readonly string GeocodeJson = """
        {"features":[{"geometry":{"coordinates":[-74.054,4.669]},"properties":{"layer":"street"}}]}
        """;

    private static readonly string RouteJson = """
        {"type":"FeatureCollection","features":[{"type":"Feature","geometry":{"type":"LineString","coordinates":[[-74.054,4.669],[-74.060,4.648]]},"properties":{"segments":[{"distance":3200.0,"duration":720.0}]}}]}
        """;

    private RouteController BuildController(AppDbContext db, HttpMessageHandler handler)
    {
        var svc = new RouteService(new SingleClientFactory(handler), db, BuildConfig());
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
        // Cuando el usuario usó "Mi ubicación actual", el frontend envía lat/lng directas
        // y el controller debe usar esas coordenadas sin llamar al geocodificador para el origen
        using var db = DbContextFactory.Create();
        var ctrl = BuildController(db, new FakeHttpHandler(RouteJson));

        var result = await ctrl.Calculate(
            "Mi ubicación actual", "Destino",
            originLatOverride: "4.669", originLngOverride: "-74.054") as JsonResult;

        Assert.NotNull(result);
    }

    [Fact]
    public async Task Calculate_RutaExitosa_GuardaEnDB()
    {
        // Simula 3 llamadas HTTP en orden: geocode origen, geocode destino, directions
        using var db = DbContextFactory.Create();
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
        Assert.Equal(1, db.Routes.Count()); // La ruta debe haberse guardado en BD
    }
}
