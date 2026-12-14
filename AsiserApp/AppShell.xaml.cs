using AsiserApp.Services;
using AsiserApp.Views;

namespace AsiserApp
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute(Rutas.Registro, typeof(RegistroPage));
            Routing.RegisterRoute(Rutas.Servicio, typeof(ServicioDetallePage));
            Routing.RegisterRoute(Rutas.CerrarServicio, typeof(CerrarServicioPage));
            Routing.RegisterRoute(Rutas.Usuario, typeof(UsuarioEditarPage));
            Routing.RegisterRoute(Rutas.Avisos, typeof(AvisosPage));
            Routing.RegisterRoute(Rutas.ReglasRecargo, typeof(ReglasRecargoPage));
            Routing.RegisterRoute(Rutas.Informes, typeof(InformesPage));
            Routing.RegisterRoute(Rutas.RecargosCompletos, typeof(RecargosCompletosPage));
        }
    }
}
