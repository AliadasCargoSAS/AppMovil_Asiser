using System.Collections.ObjectModel;
using AsiserApp.Services;
using AsiserApp.Shared.Servicios;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.ViewModels;

public sealed class AvisoItem(NotificacionItem aviso)
{
    public int Id => aviso.Id;
    public int? ServicioId => aviso.ServicioId;
    public string Titulo => aviso.Titulo;
    public string Mensaje => aviso.Mensaje;
    public bool SinLeer => !aviso.Leida;
    public string Fecha => Models.AvisoEstilo.Cuando(aviso.Fecha);
    public Models.AvisoEstilo Estilo { get; } = Models.AvisoEstilo.De(aviso.Titulo);
}

// Bandeja de avisos: programación confirmada, cambios, servicios por aprobar, fallidos y aprobados.
public partial class AvisosViewModel(IServiciosApi api, INavigationService navegacion) : BaseViewModel
{
    [ObservableProperty] private string? error;
    [ObservableProperty] private bool hayPendientes;

    public ObservableCollection<AvisoItem> Items { get; } = [];

    [RelayCommand]
    private async Task CargarAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        Error = null;
        var resultado = await api.ObtenerAvisosAsync();
        IsBusy = false;

        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        Items.Clear();
        foreach (var aviso in resultado.Valor!)
            Items.Add(new AvisoItem(aviso));
        HayPendientes = Items.Any(a => a.SinLeer);
    }

    [RelayCommand]
    private Task RefrescarAsync() => RefrescarConAsync(CargarAsync);

    [RelayCommand]
    private async Task AbrirAsync(AvisoItem aviso)
    {
        if (aviso.SinLeer)
            await api.MarcarAvisoAsync(aviso.Id);

        if (aviso.ServicioId is { } id)
            await navegacion.IrAAsync($"{Rutas.Servicio}?id={id}");
        else
            await CargarAsync();
    }

    [RelayCommand]
    private async Task MarcarTodosAsync()
    {
        var resultado = await api.MarcarAvisosAsync();
        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        await CargarAsync();
    }

    [RelayCommand]
    private Task VolverAsync() => navegacion.VolverAsync();
}
