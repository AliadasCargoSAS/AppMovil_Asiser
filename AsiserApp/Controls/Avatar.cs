using Microsoft.Maui.Controls.Shapes;

namespace AsiserApp.Controls;

// Círculo de marca con las iniciales de la persona.
public class Avatar : ContentView
{
    public static readonly BindableProperty NombreProperty = BindableProperty.Create(nameof(Nombre), typeof(string), typeof(Avatar), string.Empty,
        propertyChanged: (b, _, _) => ((Avatar)b).Actualizar());
    public static readonly BindableProperty TamanoProperty = BindableProperty.Create(nameof(Tamano), typeof(double), typeof(Avatar), 44d,
        propertyChanged: (b, _, _) => ((Avatar)b).Actualizar());

    private readonly Label _iniciales = new()
    {
        FontFamily = "OpenSansSemibold",
        TextColor = Colors.White,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center
    };

    private readonly Border _circulo = new()
    {
        StrokeThickness = 0,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center
    };

    public string Nombre { get => (string)GetValue(NombreProperty); set => SetValue(NombreProperty, value); }
    public double Tamano { get => (double)GetValue(TamanoProperty); set => SetValue(TamanoProperty, value); }

    public Avatar()
    {
        _circulo.Background = (Brush)Application.Current!.Resources["GradienteMarca"];
        _circulo.Content = _iniciales;
        Content = _circulo;
        Actualizar();
    }

    private void Actualizar()
    {
        _iniciales.Text = string.Concat((Nombre ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(p => char.ToUpperInvariant(p[0])));
        _iniciales.FontSize = Tamano * 0.38;
        _circulo.WidthRequest = Tamano;
        _circulo.HeightRequest = Tamano;
        _circulo.StrokeShape = new RoundRectangle { CornerRadius = Tamano / 2 };
    }
}
