using System.Net;
using CityFlow.Models;
using CityFlow.Services;
using CityFlow.Tests.Helpers;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CityFlow.Tests.Services;

/// <summary>
/// Factory mínima que entrega siempre el mismo HttpClient con un handler inyectado.
/// Permite testear RouteService sin hacer peticiones HTTP reales a ORS.
/// </summary>
file class SingleClientFactory : IHttpClientFactory
{
    private readonly HttpClient _client;
    public SingleClientFactory(HttpMessageHandler handler) =>
        _client = new HttpClient(handler);
    public HttpClient CreateClient(string name) => _client;
}

/// <summary>
/// Tests unitarios para RouteService.
/// Cubren geocodificación, cálculo de ruta, aplicación de DelayFactor y formatos de salida.
/// </summary>
public class RouteServiceTests
{
    // Configuración mínima con una API key de prueba
    private static IConfiguration BuildConfig() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["OrsApiKey"] = "test-key" })
            .Build();

    // Respuesta simulada de ORS Directions (GeoJSON con una ruta de 3.2 km / 720 seg)
    private static readonly string GeoJson = """
        {"type":"FeatureCollection","features":[{"type":"Feature","geometry":{"type":"LineString","coordinates":[[-74.054,4.669],[-74.060,4.648]]},"properties":{"segments":[{"distance":3200.0,"duration":720.0}]}}]}
        """;

    // Respuesta simulada de ORS Geocoding (calle a nivel "street")
    private static readonly string GeocodeJson = """
        {"features":[{"geometry":{"coordinates":[-74.054,4.669]},"properties":{"layer":"street"}}]}
        """;

    [Fact]
    public async Task GeocodeAsync_RespuestaValida_DevuelveCoordenadas()
    {
        using var db = DbContextFactory.Create();
        var factory = new SingleClientFactory(new FakeHttpHandler(GeocodeJson));
        var svc = new RouteService(factory, db, BuildConfig());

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
        var svc = new RouteService(factory, db, BuildConfig());

        var (_, _, error) = await svc.GeocodeAsync("Dirección Inexistente");

        Assert.NotEmpty(error);
    }

    [Fact]
    public async Task GeocodeAsync_LayerImpreciso_DevuelveError()
    {
        // "locality" es el centroide de una ciudad, no una dirección específica
        using var db = DbContextFactory.Create();
        var localityJson = """{"features":[{"geometry":{"coordinates":[-74.08768,4.635456]},"properties":{"layer":"locality"}}]}""";
        var factory = new SingleClientFactory(new FakeHttpHandler(localityJson));
        var svc = new RouteService(factory, db, BuildConfig());

        var (_, _, error) = await svc.GeocodeAsync("Bogota");

        Assert.NotEmpty(error);
    }

    [Fact]
    public async Task GeocodeAsync_HttpError_DevuelveError()
    {
        using var db = DbContextFactory.Create();
        var factory = new SingleClientFactory(new FakeHttpHandler("{}", HttpStatusCode.InternalServerError));
        var svc = new RouteService(factory, db, BuildConfig());

        var (_, _, error) = await svc.GeocodeAsync("Calle X");

        Assert.NotEmpty(error);
    }

    [Fact]
    public async Task CalculateAsync_SinEventosCercanos_FactorEs1()
    {
        using var db = DbContextFactory.Create();
        var factory = new SingleClientFactory(new FakeHttpHandler(GeoJson));
        var svc = new RouteService(factory, db, BuildConfig());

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
            Latitude = 4.669, Longitude = -74.054,
            DelayFactor = 1.8, IsActive = true
        });
        await db.SaveChangesAsync();

        var factory = new SingleClientFactory(new FakeHttpHandler(GeoJson));
        var svc = new RouteService(factory, db, BuildConfig());

        var result = await svc.CalculateAsync(4.669, -74.054, 4.648, -74.060);

        Assert.True(result.Success);
        Assert.Equal(1.8, result.DelayFactor);
        Assert.Equal((int)(720 * 1.8), result.AdjustedDurationSeconds);
    }

    [Fact]
    public async Task CalculateAsync_EventoLejano_NoAplicaFactor()
    {
        // Evento a más de 3 km del origen → no debe afectar la ruta
        using var db = DbContextFactory.Create();
        db.TrafficEvents.Add(new TrafficEvent
        {
            Type = "obra", Description = "T",
            Latitude = 4.0, Longitude = -73.0, // Lejos del origen (4.669, -74.054)
            DelayFactor = 2.0, IsActive = true
        });
        await db.SaveChangesAsync();

        var factory = new SingleClientFactory(new FakeHttpHandler(GeoJson));
        var svc = new RouteService(factory, db, BuildConfig());

        var result = await svc.CalculateAsync(4.669, -74.054, 4.648, -74.060);

        Assert.Equal(1.0, result.DelayFactor);
    }

    [Fact]
    public async Task CalculateAsync_VariosCercanos_AplicaElMayor()
    {
        // Con varios eventos cercanos, solo se aplica el factor más alto (peor caso)
        using var db = DbContextFactory.Create();
        db.TrafficEvents.AddRange(
            new TrafficEvent { Type = "obra",   Description = "T", Latitude = 4.669, Longitude = -74.054, DelayFactor = 1.5, IsActive = true },
            new TrafficEvent { Type = "lluvia", Description = "T", Latitude = 4.669, Longitude = -74.054, DelayFactor = 2.2, IsActive = true }
        );
        await db.SaveChangesAsync();

        var factory = new SingleClientFactory(new FakeHttpHandler(GeoJson));
        var svc = new RouteService(factory, db, BuildConfig());

        var result = await svc.CalculateAsync(4.669, -74.054, 4.648, -74.060);

        Assert.Equal(2.2, result.DelayFactor);
    }

    [Fact]
    public async Task CalculateAsync_HttpError_SuccessFalse()
    {
        using var db = DbContextFactory.Create();
        var factory = new SingleClientFactory(new FakeHttpHandler("{}", HttpStatusCode.Unauthorized));
        var svc = new RouteService(factory, db, BuildConfig());

        var result = await svc.CalculateAsync(4.669, -74.054, 4.648, -74.060);

        Assert.False(result.Success);
        Assert.NotEmpty(result.Error!);
    }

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
        // InvariantCulture garantiza "3.2 km" y no "3,2 km" en sistemas con locale español
        var r = new RouteResult { DistanceMeters = 3200 };
        Assert.Equal("3.2 km", r.DistanceFormatted);
    }
}
