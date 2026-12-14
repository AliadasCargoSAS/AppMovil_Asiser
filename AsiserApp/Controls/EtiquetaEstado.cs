using AsiserApp.Converters;
using AsiserApp.Shared.Servicios;
using Microsoft.Maui.Controls.Shapes;

namespace AsiserApp.Controls;

// Etapa del servicio: punto de color más texto, para no depender solo del color.
public class EtiquetaEstado : ContentView
{
    public static readonly BindableProperty EstadoProperty = BindableProperty.Create(nameof(Estado), typeof(EstadoServicio), typeof(EtiquetaEstado), EstadoServicio.Planeado,
        propertyChanged: (b, _, _) => ((EtiquetaEstado)b).Actualizar());

    private readonly Ellipse _punto = new() { WidthRequest = 8, HeightRequest = 8, VerticalOptions = LayoutOptions.Center };
    private readonly Label _texto = new() { FontFamily = "OpenSansSemibold", FontSize = 13, VerticalOptions = LayoutOptions.Center };
    private readonly Border _marco = new()
    {
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = 12 },
        Padding = new Thickness(10, 4),
        HorizontalOptions = LayoutOptions.Start
    };

    public EstadoServicio Estado { get => (EstadoServicio)GetValue(EstadoProperty); set => SetValue(EstadoProperty, value); }

    public EtiquetaEstado()
    {
        _marco.Content = new HorizontalStackLayout { Spacing = 6, Children = { _punto, _texto } };
        Content = _marco;
        Actualizar();
    }

    private void Actualizar()
    {
        _texto.Text = Estado.Nombre();
        _texto.TextColor = ColoresEstado.Texto(Estado);
        _marco.BackgroundColor = ColoresEstado.Suave(Estado);
        _punto.Fill = ColoresEstado.Fuerte(Estado);
    }
}
