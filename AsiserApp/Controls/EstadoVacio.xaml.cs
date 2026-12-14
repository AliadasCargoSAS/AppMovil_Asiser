using Microsoft.Maui.Controls.Shapes;

namespace AsiserApp.Controls;

public partial class EstadoVacio : ContentView
{
    public static readonly BindableProperty IconoProperty = BindableProperty.Create(nameof(Icono), typeof(Geometry), typeof(EstadoVacio));
    public static readonly BindableProperty TituloProperty = BindableProperty.Create(nameof(Titulo), typeof(string), typeof(EstadoVacio), string.Empty);
    public static readonly BindableProperty MensajeProperty = BindableProperty.Create(nameof(Mensaje), typeof(string), typeof(EstadoVacio), string.Empty);

    public Geometry? Icono { get => (Geometry?)GetValue(IconoProperty); set => SetValue(IconoProperty, value); }
    public string Titulo { get => (string)GetValue(TituloProperty); set => SetValue(TituloProperty, value); }
    public string Mensaje { get => (string)GetValue(MensajeProperty); set => SetValue(MensajeProperty, value); }

    public EstadoVacio() => InitializeComponent();
}
