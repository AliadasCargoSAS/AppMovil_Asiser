using System.Windows.Input;
using AsiserApp.Models;

namespace AsiserApp.Controls;

public partial class AvisoFlotante : ContentView
{
    public static readonly BindableProperty VisibleProperty = BindableProperty.Create(nameof(Visible), typeof(bool), typeof(AvisoFlotante), false,
        propertyChanged: (b, _, n) => _ = ((AvisoFlotante)b).AnimarAsync((bool)n));
    public static readonly BindableProperty TituloProperty = BindableProperty.Create(nameof(Titulo), typeof(string), typeof(AvisoFlotante), string.Empty);
    public static readonly BindableProperty MensajeProperty = BindableProperty.Create(nameof(Mensaje), typeof(string), typeof(AvisoFlotante), string.Empty);
    public static readonly BindableProperty EstiloProperty = BindableProperty.Create(nameof(Estilo), typeof(AvisoEstilo), typeof(AvisoFlotante),
        propertyChanged: (b, _, n) => ((AvisoFlotante)b).Pintar(n as AvisoEstilo));
    public static readonly BindableProperty ComandoAbrirProperty = BindableProperty.Create(nameof(ComandoAbrir), typeof(ICommand), typeof(AvisoFlotante));
    public static readonly BindableProperty ComandoCerrarProperty = BindableProperty.Create(nameof(ComandoCerrar), typeof(ICommand), typeof(AvisoFlotante));

    public bool Visible { get => (bool)GetValue(VisibleProperty); set => SetValue(VisibleProperty, value); }
    public string Titulo { get => (string)GetValue(TituloProperty); set => SetValue(TituloProperty, value); }
    public string Mensaje { get => (string)GetValue(MensajeProperty); set => SetValue(MensajeProperty, value); }
    public AvisoEstilo? Estilo { get => (AvisoEstilo?)GetValue(EstiloProperty); set => SetValue(EstiloProperty, value); }
    public ICommand? ComandoAbrir { get => (ICommand?)GetValue(ComandoAbrirProperty); set => SetValue(ComandoAbrirProperty, value); }
    public ICommand? ComandoCerrar { get => (ICommand?)GetValue(ComandoCerrarProperty); set => SetValue(ComandoCerrarProperty, value); }

    public AvisoFlotante() => InitializeComponent();

    private void Pintar(AvisoEstilo? estilo)
    {
        if (estilo is null) return;
        Circulo.BackgroundColor = estilo.ColorFondo;
        Figura.Data = estilo.Geometria;
        Figura.Fill = estilo.ColorIcono;
    }

    private async Task AnimarAsync(bool mostrar)
    {
        try
        {
            if (mostrar)
            {
                Tarjeta.TranslationY = -140;
                Tarjeta.Opacity = 0;
                IsVisible = true;
                await Task.WhenAll(Tarjeta.TranslateTo(0, 0, 320, Easing.CubicOut), Tarjeta.FadeTo(1, 220));
            }
            else if (IsVisible)
            {
                await Task.WhenAll(Tarjeta.TranslateTo(0, -140, 240, Easing.CubicIn), Tarjeta.FadeTo(0, 200));
                if (!Visible) IsVisible = false;
            }
        }
        catch (Exception)
        {
            // Si la animación falla en algún dispositivo, igual se muestra u oculta.
            IsVisible = Visible;
        }
    }
}
