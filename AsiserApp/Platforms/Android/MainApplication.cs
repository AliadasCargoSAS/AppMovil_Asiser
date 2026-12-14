using Android.App;
using Android.Runtime;

namespace AsiserApp
{
#if DEBUG
    // Permite HTTP sin cifrar solo en Debug, para hablar con la API local (10.0.2.2:5054).
    [Application(UsesCleartextTraffic = true)]
#else
    [Application]
#endif
    public class MainApplication : MauiApplication
    {
        public MainApplication(IntPtr handle, JniHandleOwnership ownership)
            : base(handle, ownership)
        {
            // Si la app se cierra por un error, se guarda para mostrarlo al abrirla otra vez.
            AndroidEnvironment.UnhandledExceptionRaiser += (_, e) => global::AsiserApp.Services.RegistroFallas.Guardar(e.Exception);
            global::AsiserApp.Services.RegistroFallas.Iniciar();
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }
}
