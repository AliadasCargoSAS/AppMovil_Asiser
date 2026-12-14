using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AsiserApp.Services;

namespace AsiserApp
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            LeerAviso(Intent);
        }

        protected override void OnNewIntent(Intent? intent)
        {
            base.OnNewIntent(intent);
            LeerAviso(intent);
        }

        // Al tocar una notificación se abre el servicio del aviso.
        private static void LeerAviso(Intent? intent)
        {
            if (intent?.HasExtra(NotificacionesAndroid.ExtraAviso) != true) return;
            var aviso = intent.GetIntExtra(NotificacionesAndroid.ExtraAviso, 0);
            int? servicio = intent.HasExtra(NotificacionesAndroid.ExtraServicio) ? intent.GetIntExtra(NotificacionesAndroid.ExtraServicio, 0) : null;
            intent.RemoveExtra(NotificacionesAndroid.ExtraAviso);
            AvisoPendiente.Avisar(aviso, servicio);
        }
    }
}
