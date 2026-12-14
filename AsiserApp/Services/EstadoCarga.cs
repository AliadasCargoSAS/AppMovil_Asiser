using CommunityToolkit.Mvvm.ComponentModel;

namespace AsiserApp.Services;

// Loader global: mientras haya algo en curso (un guardado, la ubicación), la capa de carga cubre la pantalla
// y bloquea los toques, para que no le den 30 veces al mismo botón. Admite varias operaciones a la vez.
public partial class EstadoCarga : ObservableObject
{
    public static EstadoCarga Actual { get; } = new();

    private int _activas;

    [ObservableProperty] private bool visible;
    [ObservableProperty] private string mensaje = "Cargando…";

    /// <summary>Muestra el loader hasta que se libere lo devuelto (usar con <c>using</c>).</summary>
    public IDisposable Iniciar(string mensaje)
    {
        Interlocked.Increment(ref _activas);
        MainThread.BeginInvokeOnMainThread(() =>
        {
            Mensaje = mensaje;
            Visible = Volatile.Read(ref _activas) > 0;
        });
        return new Operacion(this);
    }

    private void Terminar()
    {
        Interlocked.Decrement(ref _activas);
        MainThread.BeginInvokeOnMainThread(() => Visible = Volatile.Read(ref _activas) > 0);
    }

    private sealed class Operacion(EstadoCarga estado) : IDisposable
    {
        private int _terminada;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _terminada, 1) == 0)
                estado.Terminar();
        }
    }
}

// Activa el loader en todo lo que modifica datos (guardar, editar, eliminar, subir fotos, ingresar).
// Las consultas (GET) no lo activan, para que las recargas de fondo no hagan parpadear la pantalla.
public class CargaHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (request.Method == HttpMethod.Get)
            return await base.SendAsync(request, ct);

        using var _ = EstadoCarga.Actual.Iniciar(MensajePara(request));
        return await base.SendAsync(request, ct);
    }

    private static string MensajePara(HttpRequestMessage request)
    {
        var ruta = request.RequestUri?.AbsolutePath ?? string.Empty;
        if (ruta.EndsWith("/auth/login", StringComparison.OrdinalIgnoreCase)) return "Ingresando…";
        if (ruta.EndsWith("/auth/registro", StringComparison.OrdinalIgnoreCase)) return "Creando tu cuenta…";
        if (ruta.Contains("/fotos") || ruta.Contains("/transportes")) return "Subiendo foto…";
        if (request.Method == HttpMethod.Delete) return "Eliminando…";
        return "Guardando…";
    }
}
