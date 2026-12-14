using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using AsiserApp.Services;
using AsiserApp.Shared.Servicios;

namespace AsiserApp;

// Notificaciones de Android: canal "Avisos" con prioridad alta para que se vean como emergentes.
public class NotificacionesAndroid : INotificacionesTelefono
{
    public const string Canal = "avisos";
    public const string ExtraAviso = "aviso_id";
    public const string ExtraServicio = "servicio_id";

    public async Task PedirPermisoAsync()
    {
        CrearCanal();
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
            await MainThread.InvokeOnMainThreadAsync(() => Permissions.RequestAsync<PermisoNotificaciones>());
    }

    public void Mostrar(NotificacionItem aviso)
    {
        var contexto = Platform.AppContext;
        CrearCanal();

        var abrir = new Intent(contexto, typeof(MainActivity));
        abrir.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);
        abrir.PutExtra(ExtraAviso, aviso.Id);
        if (aviso.ServicioId is { } servicio) abrir.PutExtra(ExtraServicio, servicio);
        var pendiente = PendingIntent.GetActivity(contexto, aviso.Id, abrir, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        var notificacion = new NotificationCompat.Builder(contexto, Canal)
            .SetSmallIcon(Resource.Drawable.ic_aviso)
            .SetColor(Android.Graphics.Color.ParseColor("#008FC7"))
            .SetContentTitle(aviso.Titulo)
            .SetContentText(aviso.Mensaje)
            .SetStyle(new NotificationCompat.BigTextStyle().BigText(aviso.Mensaje))
            .SetPriority(NotificationCompat.PriorityHigh)
            .SetDefaults(NotificationCompat.DefaultAll)
            .SetAutoCancel(true)
            .SetContentIntent(pendiente)
            .Build();

        try
        {
            NotificationManagerCompat.From(contexto).Notify(aviso.Id, notificacion);
        }
        catch (Java.Lang.SecurityException)
        {
            // Sin permiso de notificaciones: el aviso igual se ve dentro de la app.
        }
    }

    private static void CrearCanal()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26)) return;
        var manager = (NotificationManager)Platform.AppContext.GetSystemService(Context.NotificationService)!;
        if (manager.GetNotificationChannel(Canal) is not null) return;
        manager.CreateNotificationChannel(new NotificationChannel(Canal, "Avisos de servicios", NotificationImportance.High)
        {
            Description = "Programación, cambios, cierres y aprobaciones de servicios."
        });
    }

    // Permiso POST_NOTIFICATIONS de Android 13 o superior.
    private sealed class PermisoNotificaciones : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            [(Android.Manifest.Permission.PostNotifications, true)];
    }
}
