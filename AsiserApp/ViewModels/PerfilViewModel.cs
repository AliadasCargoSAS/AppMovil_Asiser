using AsiserApp.Services;
using AsiserApp.Shared.Auth;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.ViewModels;

public partial class PerfilViewModel(IAuthService auth, INavigationService navegacion, IDialogService dialogos) : SeccionViewModel
{
    [ObservableProperty] private string nombres = string.Empty;
    [ObservableProperty] private string cedula = string.Empty;
    [ObservableProperty] private string rol = string.Empty;
    [ObservableProperty] private IReadOnlyList<string> permisos = [];
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneHerramientas))]
    private bool puedeConfigurarRecargos;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneHerramientas))]
    private bool puedeDescargarInformes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneHerramientas))]
    private bool puedeVerRecargosCompletos;

    public bool TieneHerramientas => PuedeConfigurarRecargos || PuedeDescargarInformes || PuedeVerRecargosCompletos;

    public override async Task CargarAsync()
    {
        var usuario = await auth.ObtenerSesionAsync();
        if (usuario is null)
        {
            await navegacion.IrAAsync(Rutas.Login, false);
            return;
        }

        Nombres = usuario.Nombres;
        Cedula = $"C.C. {usuario.Cedula}";
        Rol = usuario.Rol.Nombre();
        PuedeConfigurarRecargos = usuario.Rol.Tiene(Permiso.ConfigurarRecargos);
        PuedeDescargarInformes = usuario.Rol.Tiene(Permiso.DescargarInformes);
        PuedeVerRecargosCompletos = usuario.Rol.Tiene(Permiso.VerRecargosCompletos);
        Permisos = Shared.Auth.Permisos.Descripciones(usuario.Rol);
    }

    [RelayCommand]
    private Task AbrirReglasAsync() => navegacion.IrAAsync(Rutas.ReglasRecargo);

    [RelayCommand]
    private Task AbrirInformesAsync() => navegacion.IrAAsync(Rutas.Informes);

    [RelayCommand]
    private Task AbrirRecargosCompletosAsync() => navegacion.IrAAsync(Rutas.RecargosCompletos);

    [RelayCommand]
    private async Task CerrarSesionAsync()
    {
        if (!await dialogos.ConfirmarAsync("Cerrar sesión", "¿Quieres cerrar tu sesión en este celular?", "Cerrar sesión", "Cancelar"))
            return;

        await auth.CerrarSesionAsync();
        await navegacion.IrAAsync(Rutas.Login);
    }
}
