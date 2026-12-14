namespace AsiserApp.Services;

public interface IDialogService
{
    Task MostrarErrorAsync(string titulo, string mensaje);
    Task<bool> ConfirmarAsync(string titulo, string mensaje, string aceptar, string cancelar);
    Task<string?> PedirTextoAsync(string titulo, string mensaje, string aceptar, int longitudMaxima);
    Task<string?> ElegirAsync(string titulo, string[] opciones);
}

public class DialogService : IDialogService
{
    public Task MostrarErrorAsync(string titulo, string mensaje) =>
        Shell.Current.DisplayAlert(titulo, mensaje, "Entendido");

    public Task<bool> ConfirmarAsync(string titulo, string mensaje, string aceptar, string cancelar) =>
        Shell.Current.DisplayAlert(titulo, mensaje, aceptar, cancelar);

    public Task<string?> PedirTextoAsync(string titulo, string mensaje, string aceptar, int longitudMaxima) =>
        Shell.Current.DisplayPromptAsync(titulo, mensaje, aceptar, "Volver", maxLength: longitudMaxima);

    // Devuelve null si la persona cierra la lista sin elegir.
    public async Task<string?> ElegirAsync(string titulo, string[] opciones)
    {
        var elegido = await Shell.Current.DisplayActionSheet(titulo, "Volver", null, opciones);
        return opciones.Contains(elegido) ? elegido : null;
    }
}
