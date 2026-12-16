using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Servicios;
using AsiserApp.Shared.Usuarios;

namespace AsiserApp.Web.Services;

public sealed record Resultado<T>(T? Valor, string? Error)
{
    public bool Exito => Error is null;
    public static Resultado<T> Ok(T valor) => new(valor, null);
    public static Resultado<T> Falla(string error) => new(default, error);
}

// Agrega el token a cada llamada.
public sealed class TokenHandler(Sesion sesion) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (sesion.Token is { } token)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return base.SendAsync(request, ct);
    }
}

// Las mismas rutas que usa la app del celular (/api/v1/...).
public sealed class ApiCliente(HttpClient http, Sesion sesion)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const string SinConexion = "No pudimos conectar con el servidor. Revisa tu internet e intenta de nuevo.";

    public Task<Resultado<AuthResponse>> IniciarSesionAsync(string cedula, string clave, CancellationToken ct = default) =>
        EnviarAsync(() => http.PostAsJsonAsync("api/v1/auth/login", new LoginRequest(cedula.Trim(), clave), Json, ct),
            async r => (await r.Content.ReadFromJsonAsync<AuthResponse>(Json, ct))!, ct, esLogin: true);

    public Task<Resultado<PaginaResponse<ServicioResumen>>> ListarServiciosAsync(
        DateTimeOffset? desde, DateTimeOffset? hasta, EstadoServicio? estado, CancellationToken ct = default)
    {
        var filtros = new List<string> { "tamano=500" };
        if (desde is { } d) filtros.Add("desde=" + Uri.EscapeDataString(d.ToString("O")));
        if (hasta is { } h) filtros.Add("hasta=" + Uri.EscapeDataString(h.ToString("O")));
        if (estado is { } e) filtros.Add("estado=" + (int)e);
        return ObtenerAsync<PaginaResponse<ServicioResumen>>("api/v1/servicios?" + string.Join('&', filtros), ct);
    }

    public Task<Resultado<ServicioDetalle>> ObtenerServicioAsync(int id, CancellationToken ct = default) =>
        ObtenerAsync<ServicioDetalle>($"api/v1/servicios/{id}", ct);

    // Las fotos piden el token, así que no pueden ir directo en <img src>: se bajan y se muestran como data URL.
    public Task<Resultado<string>> FotoAsync(string ruta, CancellationToken ct = default) =>
        EnviarAsync(() => http.GetAsync(ruta, ct), async r =>
        {
            var bytes = await r.Content.ReadAsByteArrayAsync(ct);
            var tipo = r.Content.Headers.ContentType?.MediaType ?? "image/jpeg";
            return $"data:{tipo};base64,{Convert.ToBase64String(bytes)}";
        }, ct);

    private Task<Resultado<T>> ObtenerAsync<T>(string ruta, CancellationToken ct) =>
        EnviarAsync(() => http.GetAsync(ruta, ct), async r => (await r.Content.ReadFromJsonAsync<T>(Json, ct))!, ct);

    private async Task<Resultado<T>> EnviarAsync<T>(
        Func<Task<HttpResponseMessage>> enviar, Func<HttpResponseMessage, Task<T>> leer, CancellationToken ct, bool esLogin = false)
    {
        try
        {
            using var respuesta = await enviar();
            if (respuesta.IsSuccessStatusCode)
                return Resultado<T>.Ok(await leer(respuesta));

            if (respuesta.StatusCode == HttpStatusCode.Unauthorized && !esLogin)
            {
                await sesion.CerrarAsync();
                return Resultado<T>.Falla("Tu sesión terminó. Inicia sesión de nuevo.");
            }
            return Resultado<T>.Falla(await LeerErrorAsync(respuesta, ct));
        }
        catch (HttpRequestException)
        {
            return Resultado<T>.Falla(SinConexion);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return Resultado<T>.Falla(SinConexion);
        }
    }

    private static async Task<string> LeerErrorAsync(HttpResponseMessage respuesta, CancellationToken ct)
    {
        try
        {
            var problema = await respuesta.Content.ReadFromJsonAsync<ProblemaApi>(Json, ct);
            var primerError = problema?.Errors?.Values.SelectMany(e => e).FirstOrDefault();
            if (primerError is not null) return primerError;
            if (!string.IsNullOrWhiteSpace(problema?.Title) && respuesta.StatusCode != HttpStatusCode.InternalServerError)
                return problema.Title;
        }
        catch (JsonException) { }

        return respuesta.StatusCode switch
        {
            HttpStatusCode.Forbidden => "Tu rol no tiene permiso para ver esto.",
            HttpStatusCode.NotFound => "No encontramos lo que buscas.",
            HttpStatusCode.TooManyRequests => "Demasiados intentos. Espera un minuto e intenta de nuevo.",
            _ => "Ocurrió un problema en el servidor. Intenta de nuevo en unos minutos."
        };
    }

    private sealed record ProblemaApi(string? Title, Dictionary<string, string[]>? Errors);
}
