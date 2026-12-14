using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace AsiserApp.Services;

// Agrega el token de la sesión a cada petición autenticada.
public class TokenHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var token = await SecureStorage.Default.GetAsync(AuthService.ClaveToken);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await base.SendAsync(request, ct);
    }
}

// Convierte cualquier respuesta de la API en un Resultado con mensaje listo para mostrar.
public abstract class ApiCliente(ILogger logger)
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    protected async Task<Resultado<T>> EnviarAsync<T>(
        Func<Task<HttpResponseMessage>> enviar,
        Func<HttpResponseMessage, Task<T>> leer,
        CancellationToken ct)
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            return Resultado<T>.Falla("No tienes conexión a internet. Conéctate e intenta de nuevo.");

        try
        {
            using var respuesta = await enviar();

            if (respuesta.IsSuccessStatusCode)
                return Resultado<T>.Ok(await leer(respuesta));

            if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
                return Resultado<T>.Falla("Tu sesión venció. Cierra sesión e ingresa de nuevo.");

            return Resultado<T>.Falla(await AuthService.LeerErrorAsync(respuesta, ct));
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return Resultado<T>.Falla("El servidor tardó demasiado en responder. Intenta de nuevo.");
        }
        catch (Exception ex) when (EsDeRed(ex))
        {
            logger.LogWarning(ex, "No se pudo conectar con la API");
            return Resultado<T>.Falla("No pudimos conectar con el servidor. Revisa tu conexión e intenta de nuevo.");
        }
    }

    // En Android una falla de conexión puede llegar como excepción de Java o de E/S, no solo como HttpRequestException.
    public static bool EsDeRed(Exception ex) =>
        ex is HttpRequestException or IOException or WebException or System.Net.Sockets.SocketException
        || ex.GetType().FullName?.StartsWith("Java.", StringComparison.Ordinal) == true;
}
