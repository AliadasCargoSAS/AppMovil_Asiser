using AsiserApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AsiserApp.ViewModels;

public partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy), nameof(CargandoSinRefrescar))]
    private bool isBusy;

    // Deslizar hacia abajo para recargar: la ruedita de arriba ya indica que está cargando.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CargandoSinRefrescar))]
    private bool refrescando;

    public bool CargandoSinRefrescar => IsBusy && !Refrescando;

    protected async Task RefrescarConAsync(Func<Task> cargar)
    {
        try
        {
            await cargar();
        }
        finally
        {
            Refrescando = false;
        }
    }

    [ObservableProperty]
    private string title = string.Empty;

    public bool IsNotBusy => !IsBusy;

    protected async Task RunSafeAsync(Func<Task> action, IDialogService dialogs)
    {
        if (IsBusy) return;
        try
        {
            IsBusy = true;
            await action();
        }
        catch (Exception ex)
        {
            await dialogs.MostrarErrorAsync("Ocurrió un error", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
