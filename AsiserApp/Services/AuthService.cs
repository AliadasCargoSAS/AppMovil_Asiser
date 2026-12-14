using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AsiserApp.Shared.Auth;
using Microsoft.Extensions.Logging;

namespace AsiserApp.Services;

public class AuthService(HttpClient http, ILogger<AuthService> logger) : IAuthService
{
    public const string ClaveToken = "auth_token";
    private const string ClaveExpira = "auth_expira";
    private const string ClaveUsuario = "auth_usuario";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task<Resultado<UsuarioResponse>> IniciarSesionAsync(string cedula, string clave, CancellationToken ct = default) =>
        EnviarAsync("api/v1/auth/login", new LoginRequest(cedula.Trim(), clave), ct);

    public Task<Resultado<UsuarioResponse>> RegistrarAsync(string nombres, string cedula, string clave, CancellationToken ct = default) =>
        EnviarAsync("api/v1/auth/registro", new RegistroRequest(nombres.Trim(), cedula.Trim(), clave), ct);

    public async Task<UsuarioResponse?> ObtenerSesionAsync()
    {
        try
        {
            var expira = await SecureStorage.Default.GetAsync(ClaveExpira);
            var usuario = await SecureStorage.Default.GetAsync(ClaveUsuario);
            if (expira is null || usuario is null)
                return null;

            var fecha = DateTime.Parse(expira, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            if (fecha <= DateTime.UtcNow.AddMinutes(5))
            {
                await CerrarSesionAsync();
                return null;
            }

            return JsonSerializer.Deserialize<UsuarioResponse>(usuario, Json);
        }
        catch (Exception ex)
        {
            // Si el almacenamiento seguro está corrupto (p. ej. tras restaurar un respaldo), se pide login de nuevo.
            logger.LogWarning(ex, "No se pudo leer la sesión guardada");
            await CerrarSesionAsync();
            return null;
        }
    }

    public async Task<UsuarioResponse?> ActualizarSesionAsync(CancellationToken ct = default)
    {
        var guardado = await ObtenerSesionAsync();
        if (guardado is null)
            return null;

        try
        {
            using var peticion = new HttpRequestMessage(HttpMethod.Get, "api/v1/auth/yo");
            peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await SecureStorage.Default.GetAsync(ClaveToken));
            using var respuesta = await http.SendAsync(peticion, ct);

            if (respuesta.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.NotFound)
            {
                await CerrarSesionAsync();
                return null;
            }

            if (!respuesta.IsSuccessStatusCode)
                return guardado;

            var usuario = await respuesta.Content.ReadFromJsonAsync<UsuarioResponse>(Json, ct);
            if (usuario is null)
                return guardado;

            await SecureStorage.Default.SetAsync(ClaveUsuario, JsonSerializer.Serialize(usuario, Json));
            return usuario;
        }
        catch (Exception ex) when (ex is TaskCanceledException || ApiCliente.EsDeRed(ex))
        {
            // Sin conexión se sigue con la sesión guardada.
            logger.LogInformation(ex, "No se pudo refrescar la sesión");
            return guardado;
        }
    }

    public Task CerrarSesionAsync()
    {
        SecureStorage.Default.Remove(ClaveToken);
        SecureStorage.Default.Remove(ClaveExpira);
        SecureStorage.Default.Remove(ClaveUsuario);
        return Task.CompletedTask;
    }

    private async Task<Resultado<UsuarioResponse>> EnviarAsync<TRequest>(string ruta, TRequest request, CancellationToken ct)
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            return Resultado<UsuarioResponse>.Falla("No tienes conexión a internet. Conéctate e intenta de nuevo.");

        try
        {
            using var respuesta = await http.PostAsJsonAsync(ruta, request, Json, ct);

            if (respuesta.IsSuccessStatusCode)
            {
                var auth = await respuesta.Content.ReadFromJsonAsync<AuthResponse>(Json, ct)
                    ?? throw new InvalidOperationException("Respuesta vacía del servidor.");
                await GuardarSesionAsync(auth);
                return Resultado<UsuarioResponse>.Ok(auth.Usuario);
            }

            return Resultado<UsuarioResponse>.Falla(await LeerErrorAsync(respuesta, ct));
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return Resultado<UsuarioResponse>.Falla("El servidor tardó demasiado en responder. Intenta de nuevo.");
        }
        catch (Exception ex) when (ApiCliente.EsDeRed(ex))
        {
            logger.LogWarning(ex, "No se pudo conectar con la API");
            return Resultado<UsuarioResponse>.Falla("No pudimos conectar con el servidor. Revisa tu conexión e intenta de nuevo.");
        }
    }

    private async Task GuardarSesionAsync(AuthResponse auth)
    {
        await SecureStorage.Default.SetAsync(ClaveToken, auth.Token);
        await SecureStorage.Default.SetAsync(ClaveExpira, auth.ExpiraUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
        await SecureStorage.Default.SetAsync(ClaveUsuario, JsonSerializer.Serialize(auth.Usuario, Json));
    }

    public static async Task<string> LeerErrorAsync(HttpResponseMessage respuesta, CancellationToken ct)
    {
        try
        {
            var problema = await respuesta.Content.ReadFromJsonAsync<ProblemaApi>(Json, ct);
            var primerError = problema?.Errors?.Values.SelectMany(e => e).FirstOrDefault();
            if (primerError is not null)
                return primerError;
            if (!string.IsNullOrWhiteSpace(problema?.Title) && respuesta.StatusCode != HttpStatusCode.InternalServerError)
                return problema.Title;
        }
        catch (JsonException)
        {
            // Respuesta sin ProblemDetails: se usa el mensaje genérico.
        }

        return respuesta.StatusCode switch
        {
            HttpStatusCode.TooManyRequests => "Demasiados intentos. Espera un minuto e intenta de nuevo.",
            _ => "Ocurrió un problema en el servidor. Intenta de nuevo en unos minutos."
        };
    }

    private sealed record ProblemaApi(string? Title, Dictionary<string, string[]>? Errors);
}
