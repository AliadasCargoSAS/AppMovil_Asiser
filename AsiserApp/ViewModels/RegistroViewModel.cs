using AsiserApp.Services;
using AsiserApp.Shared.Auth;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.ViewModels;

public partial class RegistroViewModel(IAuthService auth, INavigationService navegacion, IDialogService dialogos) : BaseViewModel
{
    [ObservableProperty]
    private string nombres = string.Empty;

    [ObservableProperty]
    private string cedula = string.Empty;

    [ObservableProperty]
    private string clave = string.Empty;

    [ObservableProperty]
    private string confirmarClave = string.Empty;

    [ObservableProperty]
    private string? errorNombres;

    [ObservableProperty]
    private string? errorCedula;

    [ObservableProperty]
    private string? errorClave;

    [ObservableProperty]
    private string? errorConfirmarClave;

    [ObservableProperty]
    private string? errorGeneral;

    partial void OnNombresChanged(string value) => ErrorNombres = ErrorGeneral = null;
    partial void OnCedulaChanged(string value) => ErrorCedula = ErrorGeneral = null;
    partial void OnClaveChanged(string value) => ErrorClave = ErrorGeneral = null;
    partial void OnConfirmarClaveChanged(string value) => ErrorConfirmarClave = ErrorGeneral = null;

    [RelayCommand]
    private Task RegistrarAsync() => RunSafeAsync(async () =>
    {
        ErrorGeneral = null;
        ErrorNombres = AuthReglas.ValidarNombres(Nombres);
        ErrorCedula = AuthReglas.ValidarCedula(Cedula.Trim());
        ErrorClave = AuthReglas.ValidarClave(Clave);
        ErrorConfirmarClave = Clave == ConfirmarClave ? null : "Las claves no coinciden.";
        if (ErrorNombres is not null || ErrorCedula is not null || ErrorClave is not null || ErrorConfirmarClave is not null)
            return;

        var resultado = await auth.RegistrarAsync(Nombres, Cedula, Clave);
        if (!resultado.Exito)
        {
            ErrorGeneral = resultado.Error;
            return;
        }

        await navegacion.IrAAsync(Rutas.Inicio);
    }, dialogos);

    [RelayCommand]
    private Task VolverAsync() => navegacion.VolverAsync();
}
