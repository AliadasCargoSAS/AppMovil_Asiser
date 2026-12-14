using AsiserApp.Services;
using AsiserApp.ViewModels;
using AsiserApp.Views;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Handlers;

namespace AsiserApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            builder.Services
                .AddAppServices()
                .AddViewModels()
                .AddViews();

            QuitarBordeNativoDeEntry();
            QuitarEfectoFinDeLista();
            AjustarSwitchEnWindows();

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }

        private static void AjustarSwitchEnWindows()
        {
#if WINDOWS
            Microsoft.Maui.Handlers.SwitchHandler.Mapper.AppendToMapping("SinTexto", (handler, _) =>
            {
                handler.PlatformView.MinWidth = 0;
                handler.PlatformView.OnContent = null;
                handler.PlatformView.OffContent = null;
            });
#endif
        }

        private static IServiceCollection AddAppServices(this IServiceCollection services)
        {
            services.AddSingleton<AppShell>();
            services.AddSingleton<INavigationService, NavigationService>();
            services.AddSingleton<IDialogService, DialogService>();
            services.AddSingleton<IDispositivoService, DispositivoService>();
            services.AddTransient<TokenHandler>();
            services.AddTransient<CargaHandler>();
            services.AddSingleton(EstadoCarga.Actual);
            services.AddSingleton<VigilanteAvisos>();
#if ANDROID
            services.AddSingleton<INotificacionesTelefono, NotificacionesAndroid>();
#else
            services.AddSingleton<INotificacionesTelefono, SinNotificacionesTelefono>();
#endif

            static void Configurar(HttpClient http)
            {
                http.BaseAddress = ApiConfig.BaseUrl;
                http.Timeout = ApiConfig.Timeout;
            }

            // CargaHandler muestra el loader global en cada guardado; TokenHandler agrega la sesión.
            services.AddHttpClient<IAuthService, AuthService>(Configurar).AddHttpMessageHandler<CargaHandler>();
            services.AddHttpClient<IServiciosApi, ServiciosApi>(Configurar).AddHttpMessageHandler<CargaHandler>().AddHttpMessageHandler<TokenHandler>();
            services.AddHttpClient<IUsuariosApi, UsuariosApi>(Configurar).AddHttpMessageHandler<CargaHandler>().AddHttpMessageHandler<TokenHandler>();
            return services;
        }

        private static IServiceCollection AddViewModels(this IServiceCollection services)
        {
            services.AddTransient<SplashViewModel>();
            services.AddTransient<LoginViewModel>();
            services.AddTransient<RegistroViewModel>();
            services.AddTransient<PrincipalViewModel>();
            services.AddTransient<CalendarioViewModel>();
            services.AddTransient<ServiciosViewModel>();
            services.AddTransient<RegistroServicioViewModel>();
            services.AddTransient<UsuariosViewModel>();
            services.AddTransient<ClientesViewModel>();
            services.AddTransient<RecargosViewModel>();
            services.AddTransient<PerfilViewModel>();
            services.AddTransient<ServicioDetalleViewModel>();
            services.AddTransient<CerrarServicioViewModel>();
            services.AddTransient<UsuarioEditarViewModel>();
            services.AddTransient<AvisosViewModel>();
            services.AddTransient<ReglasRecargoViewModel>();
            services.AddTransient<InformesViewModel>();
            services.AddTransient<RecargosCompletosViewModel>();
            return services;
        }

        private static IServiceCollection AddViews(this IServiceCollection services)
        {
            services.AddTransient<SplashPage>();
            services.AddTransient<LoginPage>();
            services.AddTransient<RegistroPage>();
            services.AddTransient<PrincipalPage>();
            services.AddTransient<ServicioDetallePage>();
            services.AddTransient<CerrarServicioPage>();
            services.AddTransient<UsuarioEditarPage>();
            services.AddTransient<AvisosPage>();
            services.AddTransient<ReglasRecargoPage>();
            services.AddTransient<InformesPage>();
            services.AddTransient<RecargosCompletosPage>();
            return services;
        }

        // El borde lo dibuja CampoTexto; se quita la línea/borde nativo de cada plataforma.
        private static void QuitarBordeNativoDeEntry()
        {
            EntryHandler.Mapper.AppendToMapping("SinBordeNativo", (handler, _) =>
            {
#if ANDROID
                handler.PlatformView.BackgroundTintList =
                    Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#elif IOS || MACCATALYST
                handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
#elif WINDOWS
                handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
                handler.PlatformView.Resources["TextControlBorderThemeThicknessFocused"] = new Microsoft.UI.Xaml.Thickness(0);
#endif
            });

            PickerHandler.Mapper.AppendToMapping("SinBordeNativo", (handler, _) =>
            {
#if ANDROID
                handler.PlatformView.BackgroundTintList =
                    Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#elif WINDOWS
                handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
#endif
            });

            EditorHandler.Mapper.AppendToMapping("SinBordeNativo", (handler, _) =>
            {
#if ANDROID
                handler.PlatformView.BackgroundTintList =
                    Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#elif WINDOWS
                handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
#endif
            });
        }

        // Android dibuja una sombra o un estiramiento oscuro al llegar al final de una lista o al inicio.
        // Se quita en listas y desplazamientos: el "deslizar para actualizar" sigue funcionando.
        private static void QuitarEfectoFinDeLista()
        {
#if ANDROID
            Microsoft.Maui.Controls.Handlers.Items.CollectionViewHandler.Mapper.AppendToMapping("SinEfectoFinal", (handler, _) =>
                handler.PlatformView.OverScrollMode = Android.Views.OverScrollMode.Never);
            ScrollViewHandler.Mapper.AppendToMapping("SinEfectoFinal", (handler, _) =>
                handler.PlatformView.OverScrollMode = Android.Views.OverScrollMode.Never);
#endif
        }
    }
}
