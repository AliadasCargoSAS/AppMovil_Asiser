using AsiserApp.Services;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.ViewModels;

public partial class SplashViewModel(IAuthService auth, INavigationService navegacion, IDialogService dialogos) : BaseViewModel
{
    /// <summary>Si hay una sesión vigente va directo al inicio; si no, al login.</summary>
    [RelayCommand]
    private async Task ContinuarAsync()
    {
        // Si la última vez la app se cerró por un error, se muestra para poder reportarlo.
        if (RegistroFallas.TomarUltimo() is { } error)
            await dialogos.MostrarErrorAsync("La app se cerró la última vez", error);

        var usuario = await auth.ObtenerSesionAsync();
        await navegacion.IrAAsync(usuario is null ? Rutas.Login : Rutas.Inicio, false);
    }
}
