using System.ComponentModel;
using AsiserApp.Services;

namespace AsiserApp.Controls;

public partial class CapaCarga : ContentView
{
    // Si termina en menos de esto no se alcanza a ver (evita parpadeos), pero los toques quedan bloqueados desde el primer instante.
    private const int EsperaAntesDeMostrar = 150;

    private readonly EstadoCarga _estado = EstadoCarga.Actual;
    private int _version;

    public CapaCarga()
    {
        InitializeComponent();
        BindingContext = _estado;
        _estado.PropertyChanged += AlCambiarEstado;
        Unloaded += (_, _) => _estado.PropertyChanged -= AlCambiarEstado;
        Loaded += (_, _) =>
        {
            _estado.PropertyChanged -= AlCambiarEstado;
            _estado.PropertyChanged += AlCambiarEstado;
            Aplicar(_estado.Visible);
        };
    }

    private void AlCambiarEstado(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(EstadoCarga.Visible))
            Aplicar(_estado.Visible);
    }

    private async void Aplicar(bool visible)
    {
        var version = ++_version;

        if (visible)
        {
            // Bloquea de inmediato, aunque todavía no se vea.
            Opacity = 0;
            IsVisible = true;

            await Task.Delay(EsperaAntesDeMostrar);
            if (version != _version) return;

            Tarjeta.Scale = 0.92;
            await Task.WhenAll(this.FadeTo(1, 160, Easing.CubicOut), Tarjeta.ScaleTo(1, 200, Easing.CubicOut));
            return;
        }

        if (!IsVisible) return;
        await this.FadeTo(0, 140, Easing.CubicIn);
        if (version == _version)
            IsVisible = false;
    }
}
