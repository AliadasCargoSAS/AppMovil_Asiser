using Microsoft.Maui.Controls.Shapes;

namespace AsiserApp.Controls;

public partial class DatoFila : ContentView
{
    public static readonly BindableProperty IconoProperty = BindableProperty.Create(nameof(Icono), typeof(Geometry), typeof(DatoFila));
    public static readonly BindableProperty TituloProperty = BindableProperty.Create(nameof(Titulo), typeof(string), typeof(DatoFila), string.Empty);
    public static readonly BindableProperty ValorProperty = BindableProperty.Create(nameof(Valor), typeof(string), typeof(DatoFila));

    public Geometry? Icono { get => (Geometry?)GetValue(IconoProperty); set => SetValue(IconoProperty, value); }
    public string Titulo { get => (string)GetValue(TituloProperty); set => SetValue(TituloProperty, value); }
    public string? Valor { get => (string?)GetValue(ValorProperty); set => SetValue(ValorProperty, value); }

    public DatoFila() => InitializeComponent();
}
