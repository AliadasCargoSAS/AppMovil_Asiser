using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AsiserApp.Shared.Recargos;
using AsiserApp.Shared.Servicios;
using AsiserApp.Shared.Usuarios;
using Microsoft.Extensions.Logging;

namespace AsiserApp.Services;

public interface IServiciosApi
{
    Task<Resultado<CatalogosResponse>> ObtenerCatalogosAsync(CancellationToken ct = default);
    /// <summary>Auxiliares activos. Con horario, marca quién ya tiene otro servicio que se cruza (excepto el servicio <paramref name="excluir"/>).</summary>
    Task<Resultado<List<AuxiliarResumen>>> ObtenerAuxiliaresAsync(DateTimeOffset? desde = null, DateTimeOffset? hasta = null, int? excluir = null, CancellationToken ct = default);
    Task<Resultado<CatalogoItem>> CrearClienteAsync(CrearClienteRequest request, CancellationToken ct = default);
    Task<Resultado<List<ClienteDetalle>>> ListarClientesAsync(CancellationToken ct = default);
    Task<Resultado<ClienteDetalle>> ActualizarClienteAsync(int id, ActualizarClienteRequest request, CancellationToken ct = default);
    Task<Resultado<PaginaResponse<ServicioResumen>>> ListarAsync(DateTimeOffset? desde, DateTimeOffset? hasta, EstadoServicio? estado, CancellationToken ct = default);
    Task<Resultado<ServicioDetalle>> ObtenerAsync(int id, CancellationToken ct = default);
    Task<Resultado<ServicioDetalle>> CrearAsync(CrearServicioRequest request, CancellationToken ct = default);
    Task<Resultado<ServicioDetalle>> ProgramarAsync(int id, ProgramacionRequest request, CancellationToken ct = default);
    Task<Resultado<ServicioDetalle>> ConfirmarAsync(int id, Ubicacion ubicacion, CancellationToken ct = default);
    Task<Resultado<ServicioDetalle>> FallidoAsync(int id, FallidoRequest request, CancellationToken ct = default);
    Task<Resultado<ServicioDetalle>> CorregirCierreAsync(int id, CorregirCierreRequest request, CancellationToken ct = default);
    Task<Resultado<ServicioDetalle>> AprobarAsync(int id, CancellationToken ct = default);
    Task<Resultado<ServicioDetalle>> SubirTransporteAsync(int id, MedioTransporte medio, decimal valor, byte[] contenido, CancellationToken ct = default);
    Task<Resultado<byte[]>> DescargarTransporteAsync(int id, int transporteId, CancellationToken ct = default);
    Task<Resultado<List<NotificacionItem>>> ObtenerAvisosAsync(CancellationToken ct = default);
    /// <summary>Recargos del periodo: coordinación recibe los de todos los auxiliares; el auxiliar, los suyos.</summary>
    Task<Resultado<List<RecargoMovimiento>>> ListarRecargosAsync(Quincena periodo, CancellationToken ct = default);
    /// <summary>Recargo como si el servicio en curso se cerrara ahora. Solo informativo.</summary>
    Task<Resultado<RecargoEstimado>> EstimarRecargoAsync(int id, CancellationToken ct = default);
    Task<Resultado<int>> ContarAvisosAsync(CancellationToken ct = default);
    Task<Resultado<bool>> MarcarAvisoAsync(int id, CancellationToken ct = default);
    Task<Resultado<bool>> MarcarAvisosAsync(CancellationToken ct = default);
    Task<Resultado<ServicioDetalle>> IniciarAsync(int id, Ubicacion ubicacion, CancellationToken ct = default);
    Task<Resultado<ServicioDetalle>> CerrarAsync(int id, CerrarServicioRequest request, CancellationToken ct = default);
    Task<Resultado<ServicioDetalle>> CancelarAsync(int id, string motivo, CancellationToken ct = default);
    Task<Resultado<bool>> EliminarAsync(int id, CancellationToken ct = default);
    Task<Resultado<int>> SubirFotoAsync(int id, byte[] contenido, CancellationToken ct = default);
    Task<Resultado<byte[]>> DescargarFotoAsync(int id, int fotoId, CancellationToken ct = default);
    Task<Resultado<bool>> EliminarFotoAsync(int id, int fotoId, CancellationToken ct = default);
    Task<Resultado<ServicioDetalle>> ReabrirAsync(int id, string motivo, CancellationToken ct = default);
    Task<Resultado<ReglasRecargo>> ObtenerReglasRecargoAsync(CancellationToken ct = default);
    Task<Resultado<ReglasRecargo>> GuardarReglasRecargoAsync(ReglasRecargo reglas, CancellationToken ct = default);
    /// <summary>Informe en Excel ("servicios" o "recargos") del periodo, con fechas inclusivas.</summary>
    Task<Resultado<byte[]>> DescargarInformeAsync(string tipo, DateOnly desde, DateOnly hasta, CancellationToken ct = default);

    /// <summary>Recargos completos (solo superadministrador): cada recargo y taxi por persona del periodo.</summary>
    Task<Resultado<List<RecargoCompleto>>> ListarRecargosCompletosAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default);

    /// <summary>Excel de recargos completos con las columnas de la plantilla de horas extra.</summary>
    Task<Resultado<byte[]>> DescargarRecargosCompletosAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default);
}

public class ServiciosApi(HttpClient http, ILogger<ServiciosApi> logger) : ApiCliente(logger), IServiciosApi
{
    private const string Ruta = "api/v1/servicios";
    private const int TamanoCalendario = 500;

    public Task<Resultado<CatalogosResponse>> ObtenerCatalogosAsync(CancellationToken ct = default) =>
        Obtener<CatalogosResponse>("api/v1/catalogos", ct);

    public Task<Resultado<List<AuxiliarResumen>>> ObtenerAuxiliaresAsync(DateTimeOffset? desde = null, DateTimeOffset? hasta = null, int? excluir = null, CancellationToken ct = default)
    {
        var filtros = new List<string>();
        if (desde is not null && hasta is not null && hasta > desde)
        {
            filtros.Add($"desde={Fecha(desde.Value)}");
            filtros.Add($"hasta={Fecha(hasta.Value)}");
            if (excluir is not null) filtros.Add($"excluir={excluir}");
        }

        var ruta = "api/v1/usuarios/auxiliares" + (filtros.Count > 0 ? "?" + string.Join('&', filtros) : "");
        return Obtener<List<AuxiliarResumen>>(ruta, ct);
    }

    public Task<Resultado<PaginaResponse<ServicioResumen>>> ListarAsync(DateTimeOffset? desde, DateTimeOffset? hasta, EstadoServicio? estado, CancellationToken ct = default)
    {
        var filtros = new List<string> { $"tamano={TamanoCalendario}" };
        if (desde is not null) filtros.Add($"desde={Fecha(desde.Value)}");
        if (hasta is not null) filtros.Add($"hasta={Fecha(hasta.Value)}");
        if (estado is not null) filtros.Add($"estado={(int)estado}");

        return Obtener<PaginaResponse<ServicioResumen>>($"{Ruta}?{string.Join('&', filtros)}", ct);
    }

    public Task<Resultado<ServicioDetalle>> ObtenerAsync(int id, CancellationToken ct = default) =>
        Obtener<ServicioDetalle>($"{Ruta}/{id}", ct);

    public Task<Resultado<ServicioDetalle>> CrearAsync(CrearServicioRequest request, CancellationToken ct = default) =>
        Publicar(Ruta, request, ct);

    public Task<Resultado<List<ClienteDetalle>>> ListarClientesAsync(CancellationToken ct = default) =>
        Obtener<List<ClienteDetalle>>("api/v1/catalogos/clientes", ct);

    public Task<Resultado<ClienteDetalle>> ActualizarClienteAsync(int id, ActualizarClienteRequest request, CancellationToken ct = default) =>
        EnviarAsync(() => http.PutAsJsonAsync($"api/v1/catalogos/clientes/{id}", request, Json, ct), Leer<ClienteDetalle>(ct), ct);

    public Task<Resultado<CatalogoItem>> CrearClienteAsync(CrearClienteRequest request, CancellationToken ct = default) =>
        EnviarAsync(() => http.PostAsJsonAsync("api/v1/catalogos/clientes", request, Json, ct), Leer<CatalogoItem>(ct), ct);

    public Task<Resultado<ServicioDetalle>> ProgramarAsync(int id, ProgramacionRequest request, CancellationToken ct = default) =>
        EnviarAsync(() => http.PutAsJsonAsync($"{Ruta}/{id}/programacion", request, Json, ct), Leer<ServicioDetalle>(ct), ct);

    public Task<Resultado<ServicioDetalle>> ConfirmarAsync(int id, Ubicacion ubicacion, CancellationToken ct = default) =>
        Publicar($"{Ruta}/{id}/confirmar", new ConfirmarServicioRequest(ubicacion), ct);

    public Task<Resultado<ServicioDetalle>> FallidoAsync(int id, FallidoRequest request, CancellationToken ct = default) =>
        Publicar($"{Ruta}/{id}/fallido", request, ct);

    public Task<Resultado<ServicioDetalle>> CorregirCierreAsync(int id, CorregirCierreRequest request, CancellationToken ct = default) =>
        EnviarAsync(() => http.PutAsJsonAsync($"{Ruta}/{id}/cierre", request, Json, ct), Leer<ServicioDetalle>(ct), ct);

    public Task<Resultado<ServicioDetalle>> AprobarAsync(int id, CancellationToken ct = default) =>
        EnviarAsync(() => http.PostAsync($"{Ruta}/{id}/aprobar", null, ct), Leer<ServicioDetalle>(ct), ct);

    public Task<Resultado<ServicioDetalle>> SubirTransporteAsync(int id, MedioTransporte medio, decimal valor, byte[] contenido, CancellationToken ct = default) =>
        EnviarAsync(() =>
        {
            var archivo = new ByteArrayContent(contenido);
            archivo.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            var formulario = new MultipartFormDataContent
            {
                { archivo, "foto", "transporte.jpg" },
                { new StringContent(((int)medio).ToString(CultureInfo.InvariantCulture)), "medio" },
                { new StringContent(valor.ToString(CultureInfo.InvariantCulture)), "valor" }
            };
            return http.PostAsync($"{Ruta}/{id}/transportes", formulario, ct);
        }, Leer<ServicioDetalle>(ct), ct);

    public Task<Resultado<byte[]>> DescargarTransporteAsync(int id, int transporteId, CancellationToken ct = default) =>
        EnviarAsync(() => http.GetAsync($"{Ruta}/{id}/transportes/{transporteId}/foto", ct), r => r.Content.ReadAsByteArrayAsync(ct), ct);

    public Task<Resultado<List<RecargoMovimiento>>> ListarRecargosAsync(Quincena periodo, CancellationToken ct = default) =>
        Obtener<List<RecargoMovimiento>>(
            $"api/v1/recargos?desde={periodo.Desde.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}&hasta={periodo.Hasta.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}", ct);

    public Task<Resultado<List<NotificacionItem>>> ObtenerAvisosAsync(CancellationToken ct = default) =>
        Obtener<List<NotificacionItem>>("api/v1/notificaciones", ct);

    public Task<Resultado<RecargoEstimado>> EstimarRecargoAsync(int id, CancellationToken ct = default) =>
        Obtener<RecargoEstimado>($"{Ruta}/{id}/recargo-estimado", ct);

    public Task<Resultado<int>> ContarAvisosAsync(CancellationToken ct = default) =>
        Obtener<int>("api/v1/notificaciones/pendientes", ct);

    public Task<Resultado<bool>> MarcarAvisoAsync(int id, CancellationToken ct = default) =>
        EnviarAsync(() => http.PostAsync($"api/v1/notificaciones/{id}/leida", null, ct), _ => Task.FromResult(true), ct);

    public Task<Resultado<bool>> MarcarAvisosAsync(CancellationToken ct = default) =>
        EnviarAsync(() => http.PostAsync("api/v1/notificaciones/leidas", null, ct), _ => Task.FromResult(true), ct);

    public Task<Resultado<ServicioDetalle>> IniciarAsync(int id, Ubicacion ubicacion, CancellationToken ct = default) =>
        Publicar($"{Ruta}/{id}/iniciar", new IniciarServicioRequest(ubicacion), ct);

    public Task<Resultado<ServicioDetalle>> CerrarAsync(int id, CerrarServicioRequest request, CancellationToken ct = default) =>
        Publicar($"{Ruta}/{id}/cerrar", request, ct);

    public Task<Resultado<ServicioDetalle>> CancelarAsync(int id, string motivo, CancellationToken ct = default) =>
        Publicar($"{Ruta}/{id}/cancelar", new CancelarServicioRequest(motivo), ct);

    public Task<Resultado<bool>> EliminarAsync(int id, CancellationToken ct = default) =>
        EnviarAsync(() => http.DeleteAsync($"{Ruta}/{id}", ct), _ => Task.FromResult(true), ct);

    public Task<Resultado<int>> SubirFotoAsync(int id, byte[] contenido, CancellationToken ct = default) =>
        EnviarAsync(() =>
        {
            var archivo = new ByteArrayContent(contenido);
            archivo.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            var formulario = new MultipartFormDataContent { { archivo, "foto", "foto.jpg" } };
            return http.PostAsync($"{Ruta}/{id}/fotos", formulario, ct);
        }, Leer<int>(ct), ct);

    public Task<Resultado<byte[]>> DescargarFotoAsync(int id, int fotoId, CancellationToken ct = default) =>
        EnviarAsync(() => http.GetAsync($"{Ruta}/{id}/fotos/{fotoId}", ct), r => r.Content.ReadAsByteArrayAsync(ct), ct);

    public Task<Resultado<bool>> EliminarFotoAsync(int id, int fotoId, CancellationToken ct = default) =>
        EnviarAsync(() => http.DeleteAsync($"{Ruta}/{id}/fotos/{fotoId}", ct), _ => Task.FromResult(true), ct);

    public Task<Resultado<ServicioDetalle>> ReabrirAsync(int id, string motivo, CancellationToken ct = default) =>
        Publicar($"{Ruta}/{id}/reabrir", new ReabrirServicioRequest(motivo), ct);

    public Task<Resultado<ReglasRecargo>> ObtenerReglasRecargoAsync(CancellationToken ct = default) =>
        Obtener<ReglasRecargo>("api/v1/recargos/reglas", ct);

    public Task<Resultado<ReglasRecargo>> GuardarReglasRecargoAsync(ReglasRecargo reglas, CancellationToken ct = default) =>
        EnviarAsync(() => http.PutAsJsonAsync("api/v1/recargos/reglas", reglas, Json, ct), Leer<ReglasRecargo>(ct), ct);

    public Task<Resultado<byte[]>> DescargarInformeAsync(string tipo, DateOnly desde, DateOnly hasta, CancellationToken ct = default) =>
        EnviarAsync(() => http.GetAsync(
                $"api/v1/informes/{tipo}?desde={desde.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}&hasta={hasta.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}", ct),
            r => r.Content.ReadAsByteArrayAsync(ct), ct);

    public Task<Resultado<List<RecargoCompleto>>> ListarRecargosCompletosAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default) =>
        Obtener<List<RecargoCompleto>>($"api/v1/recargos-completos?{Periodo(desde, hasta)}", ct);

    public Task<Resultado<byte[]>> DescargarRecargosCompletosAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default) =>
        EnviarAsync(() => http.GetAsync($"api/v1/recargos-completos/excel?{Periodo(desde, hasta)}", ct),
            r => r.Content.ReadAsByteArrayAsync(ct), ct);

    private static string Periodo(DateOnly desde, DateOnly hasta) =>
        $"desde={desde.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}&hasta={hasta.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";

    private Task<Resultado<T>> Obtener<T>(string ruta, CancellationToken ct) =>
        EnviarAsync(() => http.GetAsync(ruta, ct), Leer<T>(ct), ct);

    private Task<Resultado<ServicioDetalle>> Publicar<TRequest>(string ruta, TRequest request, CancellationToken ct) =>
        EnviarAsync(() => http.PostAsJsonAsync(ruta, request, Json, ct), Leer<ServicioDetalle>(ct), ct);

    private static Func<HttpResponseMessage, Task<T>> Leer<T>(CancellationToken ct) => async respuesta =>
        (await respuesta.Content.ReadFromJsonAsync<T>(Json, ct))!;

    private static string Fecha(DateTimeOffset fecha) =>
        Uri.EscapeDataString(fecha.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
}
