using System.Net;

namespace CityFlow.Tests.Helpers;

/// <summary>
/// HttpMessageHandler falso para tests unitarios.
/// Permite inyectar respuestas HTTP simuladas a RouteService sin hacer llamadas reales a ORS.
/// Se configura con un JSON de respuesta fijo y un status code (OK por defecto).
/// </summary>
public class FakeHttpHandler : HttpMessageHandler
{
    private readonly string _json;
    private readonly HttpStatusCode _status;

    public FakeHttpHandler(string json, HttpStatusCode status = HttpStatusCode.OK)
    {
        _json = json;
        _status = status;
    }

    /// <summary>
    /// Intercepta todas las peticiones HTTP y devuelve la respuesta configurada en el constructor.
    /// </summary>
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
