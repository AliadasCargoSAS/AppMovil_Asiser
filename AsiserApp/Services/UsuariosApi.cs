using System.Net.Http.Json;
using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Servicios;
using AsiserApp.Shared.Usuarios;
using Microsoft.Extensions.Logging;

namespace AsiserApp.Services;

public interface IUsuariosApi
{
    Task<Resultado<PaginaResponse<UsuarioDetalle>>> ListarAsync(string? buscar, Rol? rol, bool? activo, CancellationToken ct = default);
    Task<Resultado<UsuarioDetalle>> ObtenerAsync(int id, CancellationToken ct = default);
    Task<Resultado<UsuarioDetalle>> CrearAsync(CrearUsuarioRequest request, CancellationToken ct = default);
    Task<Resultado<UsuarioDetalle>> ActualizarAsync(int id, ActualizarUsuarioRequest request, CancellationToken ct = default);
    Task<Resultado<bool>> EliminarAsync(int id, CancellationToken ct = default);
    Task<Resultado<CatalogoItem>> CrearSedeAsync(string nombre, CancellationToken ct = default);
}

public class UsuariosApi(HttpClient http, ILogger<UsuariosApi> logger) : ApiCliente(logger), IUsuariosApi
{
    private const string Ruta = "api/v1/usuarios";

    public Task<Resultado<PaginaResponse<UsuarioDetalle>>> ListarAsync(string? buscar, Rol? rol, bool? activo, CancellationToken ct = default)
    {
        var url = $"{Ruta}?tamano=500";
        if (!string.IsNullOrWhiteSpace(buscar)) url += $"&buscar={Uri.EscapeDataString(buscar.Trim())}";
        if (rol is not null) url += $"&rol={(int)rol}";
        if (activo is not null) url += $"&activo={activo.Value.ToString().ToLowerInvariant()}";
        return EnviarAsync(() => http.GetAsync(url, ct), Leer<PaginaResponse<UsuarioDetalle>>(ct), ct);
    }

    public Task<Resultado<UsuarioDetalle>> ObtenerAsync(int id, CancellationToken ct = default) =>
        EnviarAsync(() => http.GetAsync($"{Ruta}/{id}", ct), Leer<UsuarioDetalle>(ct), ct);

    public Task<Resultado<UsuarioDetalle>> CrearAsync(CrearUsuarioRequest request, CancellationToken ct = default) =>
        EnviarAsync(() => http.PostAsJsonAsync(Ruta, request, Json, ct), Leer<UsuarioDetalle>(ct), ct);

    public Task<Resultado<UsuarioDetalle>> ActualizarAsync(int id, ActualizarUsuarioRequest request, CancellationToken ct = default) =>
        EnviarAsync(() => http.PutAsJsonAsync($"{Ruta}/{id}", request, Json, ct), Leer<UsuarioDetalle>(ct), ct);

    public Task<Resultado<bool>> EliminarAsync(int id, CancellationToken ct = default) =>
        EnviarAsync(() => http.DeleteAsync($"{Ruta}/{id}", ct), _ => Task.FromResult(true), ct);

    public Task<Resultado<CatalogoItem>> CrearSedeAsync(string nombre, CancellationToken ct = default) =>
        EnviarAsync(() => http.PostAsJsonAsync("api/v1/catalogos/sedes", new CrearSedeRequest(nombre), Json, ct), Leer<CatalogoItem>(ct), ct);

    private static Func<HttpResponseMessage, Task<T>> Leer<T>(CancellationToken ct) => async respuesta =>
        (await respuesta.Content.ReadFromJsonAsync<T>(Json, ct))!;
}
