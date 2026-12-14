using AsiserApp.Shared.Servicios;
using Microsoft.Extensions.Logging;

namespace AsiserApp.Services;

// Revisa cada cierto tiempo si llegaron avisos nuevos mientras la app está abierta o en segundo plano.
// Los nuevos salen como notificación del teléfono y como aviso flotante dentro de la app.
public class VigilanteAvisos(IServiciosApi api, IAuthService auth, INotificacionesTelefono telefono, ILogger<VigilanteAvisos> logger)
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(30);
    private CancellationTokenSource? _ciclo;

    /// <summary>Un aviso nuevo, para mostrarlo flotante en la pantalla.</summary>
    public event Action<NotificacionItem>? NuevoAviso;

    /// <summary>Cantidad de avisos sin leer, para la campana.</summary>
    public event Action<int>? Pendientes;

    public void Iniciar()
    {
        if (_ciclo is not null) return;
        _ciclo = new CancellationTokenSource();
        _ = CicloAsync(_ciclo.Token);
    }

    public void Detener()
    {
        _ciclo?.Cancel();
        _ciclo = null;
    }

    public Task RevisarAhoraAsync() => RevisarAsync(CancellationToken.None);

    private async Task CicloAsync(CancellationToken ct)
    {
        await telefono.PedirPermisoAsync();
        while (!ct.IsCancellationRequested)
        {
            await RevisarAsync(ct);
            try { await Task.Delay(Intervalo, ct); }
            catch (TaskCanceledException) { return; }
        }
    }

    private async Task RevisarAsync(CancellationToken ct)
    {
        try
        {
            var usuario = await auth.ObtenerSesionAsync();
            if (usuario is null)
            {
                Detener();
                return;
            }

            var resultado = await api.ObtenerAvisosAsync(ct);
            if (!resultado.Exito) return;
            var avisos = resultado.Valor!;
            MainThread.BeginInvokeOnMainThread(() => Pendientes?.Invoke(avisos.Count(a => !a.Leida)));

            // La primera vez solo se toma la referencia, para no llenar el teléfono con avisos viejos.
            var clave = $"avisos_ultimo_{usuario.Id}";
            var ultimo = Preferences.Default.Get(clave, -1);
            var mayor = avisos.Count == 0 ? 0 : avisos.Max(a => a.Id);
            if (ultimo < 0)
            {
                Preferences.Default.Set(clave, mayor);
                return;
            }

            var nuevos = avisos.Where(a => a.Id > ultimo && !a.Leida).OrderBy(a => a.Id).ToList();
            if (mayor > ultimo) Preferences.Default.Set(clave, mayor);

            foreach (var aviso in nuevos)
            {
                telefono.Mostrar(aviso);
                MainThread.BeginInvokeOnMainThread(() => NuevoAviso?.Invoke(aviso));
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogInformation(ex, "No se pudieron revisar los avisos");
        }
    }
}
