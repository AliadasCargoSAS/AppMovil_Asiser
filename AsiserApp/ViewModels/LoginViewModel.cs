using AsiserApp.Services;
using AsiserApp.Shared.Auth;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.ViewModels;

public partial class LoginViewModel(IAuthService auth, INavigationService navegacion, IDialogService dialogos) : BaseViewModel
{
    [ObservableProperty]
    private string cedula = string.Empty;

    [ObservableProperty]
    private string clave = string.Empty;

    [ObservableProperty]
    private string? errorCedula;

    [ObservableProperty]
    private string? errorClave;

    /// <summary>Error general del formulario (credenciales incorrectas, sin conexión...).</summary>
    [ObservableProperty]
    private string? errorGeneral;

    partial void OnCedulaChanged(string value) => ErrorCedula = ErrorGeneral = null;
    partial void OnClaveChanged(string value) => ErrorClave = ErrorGeneral = null;

    [RelayCommand]
    private Task IniciarSesionAsync() => RunSafeAsync(async () =>
    {
        ErrorGeneral = null;
        ErrorCedula = AuthReglas.ValidarCedula(Cedula.Trim());
        ErrorClave = AuthReglas.ValidarClave(Clave);
        if (ErrorCedula is not null || ErrorClave is not null)
            return;

        var resultado = await auth.IniciarSesionAsync(Cedula, Clave);
        if (!resultado.Exito)
        {
            ErrorGeneral = resultado.Error;
            return;
        }

        Clave = string.Empty;
        await navegacion.IrAAsync(Rutas.Inicio);
    }, dialogos);

    [RelayCommand]
    private Task IrARegistroAsync() => navegacion.IrAAsync(Rutas.Registro);
}
