using AsiserApp.Services;
using AsiserApp.Shared.Recargos;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace AsiserApp.ViewModels;

// Control descarga en Excel los servicios del periodo y los recargos para liquidar la nómina.
public partial class InformesViewModel(IServiciosApi api, INavigationService navegacion, ILogger<InformesViewModel> logger) : BaseViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeriodoTexto))]
    private DateTime desde = Quincena.De(DateOnly.FromDateTime(DateTime.Today)).Desde.ToDateTime(TimeOnly.MinValue);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeriodoTexto))]
    private DateTime hasta = Quincena.De(DateOnly.FromDateTime(DateTime.Today)).Hasta.ToDateTime(TimeOnly.MinValue);

    [ObservableProperty] private string? error;
    [ObservableProperty] private string? listo;

    public string PeriodoTexto => $"Del {Desde:d 'de' MMMM} al {Hasta:d 'de' MMMM 'de' yyyy}";

    [RelayCommand]
    private void QuincenaActual() => Usar(Quincena.De(DateOnly.FromDateTime(DateTime.Today)));

    [RelayCommand]
    private void QuincenaAnterior() => Usar(Quincena.De(DateOnly.FromDateTime(DateTime.Today)).Anterior());

    [RelayCommand]
    private void MesActual()
    {
        var hoy = DateTime.Today;
        Desde = new DateTime(hoy.Year, hoy.Month, 1);
        Hasta = Desde.AddMonths(1).AddDays(-1);
    }

    [RelayCommand]
    private Task ServiciosAsync() => DescargarAsync("servicios", "Servicios");

    [RelayCommand]
    private Task RecargosAsync() => DescargarAsync("recargos", "Recargos");

    [RelayCommand]
    private Task VolverAsync() => navegacion.VolverAsync();

    private void Usar(Quincena q)
    {
        Desde = q.Desde.ToDateTime(TimeOnly.MinValue);
        Hasta = q.Hasta.ToDateTime(TimeOnly.MinValue);
    }

    private async Task DescargarAsync(string tipo, string nombre)
    {
        Error = null;
        Listo = null;
        if (Hasta < Desde)
        {
            Error = "La fecha final debe ser igual o posterior a la inicial.";
            return;
        }

        var desde = DateOnly.FromDateTime(Desde);
        var hasta = DateOnly.FromDateTime(Hasta);
        var resultado = await api.DescargarInformeAsync(tipo, desde, hasta);
        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        var archivo = Path.Combine(FileSystem.CacheDirectory, $"{nombre}_{desde:yyyy-MM-dd}_a_{hasta:yyyy-MM-dd}.xlsx");
        await File.WriteAllBytesAsync(archivo, resultado.Valor!);

        try
        {
            // Lo abre en Excel u otra app de hojas de cálculo.
            await Launcher.Default.OpenAsync(new OpenFileRequest(nombre, new ReadOnlyFile(archivo)));
        }
        catch (Exception ex)
        {
            // Sin app para abrirlo, se ofrece compartirlo (correo, WhatsApp, Drive…).
            logger.LogWarning(ex, "No se pudo abrir el informe; se comparte");
            await Share.Default.RequestAsync(new ShareFileRequest($"Informe de {nombre.ToLowerInvariant()}", new ShareFile(archivo)));
        }

        Listo = $"Informe de {nombre.ToLowerInvariant()} descargado.";
    }
}
