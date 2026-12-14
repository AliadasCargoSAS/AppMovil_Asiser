using AsiserApp.Shared.Servicios;

namespace AsiserApp.Services;

// Avisos en la barra de notificaciones del teléfono. En Windows no hace nada: ahí se ve la campana.
public interface INotificacionesTelefono
{
    Task PedirPermisoAsync();
    void Mostrar(NotificacionItem aviso);
}

public class SinNotificacionesTelefono : INotificacionesTelefono
{
    public Task PedirPermisoAsync() => Task.CompletedTask;
    public void Mostrar(NotificacionItem aviso) { }
}

// Servicio que se debe abrir al tocar una notificación del teléfono; la pantalla principal lo consume.
public static class AvisoPendiente
{
    public static (int AvisoId, int? ServicioId)? Abrir { get; set; }
    public static event Action? Llego;
    public static void Avisar(int avisoId, int? servicioId)
    {
        Abrir = (avisoId, servicioId);
        Llego?.Invoke();
    }
}
