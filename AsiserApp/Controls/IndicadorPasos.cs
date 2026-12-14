using Microsoft.Maui.Controls.Shapes;

namespace AsiserApp.Controls;

// Línea de pasos para el encabezado: los terminados con check, el actual con halo y los siguientes tenues.
public class IndicadorPasos : ContentView
{
    private const double TamanoCirculo = 30;
    private const double TamanoHalo = 40;

    public static readonly BindableProperty PasosProperty = BindableProperty.Create(nameof(Pasos), typeof(string), typeof(IndicadorPasos), string.Empty,
        propertyChanged: (b, _, _) => ((IndicadorPasos)b).Construir());
    public static readonly BindableProperty ActualProperty = BindableProperty.Create(nameof(Actual), typeof(int), typeof(IndicadorPasos), 0,
        propertyChanged: (b, _, _) => ((IndicadorPasos)b).Construir(animar: true));

    /// <summary>Nombres de los pasos separados por coma.</summary>
    public string Pasos { get => (string)GetValue(PasosProperty); set => SetValue(PasosProperty, value); }

    /// <summary>Índice del paso actual desde 0. Igual al total cuando todos terminaron.</summary>
    public int Actual { get => (int)GetValue(ActualProperty); set => SetValue(ActualProperty, value); }

    private void Construir(bool animar = false)
    {
        var nombres = Pasos.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var fila = new Grid();
        View? actual = null;

        for (var i = 0; i < nombres.Length; i++)
        {
            fila.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

            var (circulo, marca) = CrearCirculo(i);
            if (i == Actual) actual = marca;

            var celda = new Grid
            {
                RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) },
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star)
                },
                RowSpacing = 2
            };

            if (i > 0) celda.Add(CrearLinea(i <= Actual), 0, 0);
            celda.Add(circulo, 1, 0);
            if (i < nombres.Length - 1) celda.Add(CrearLinea(i < Actual), 2, 0);

            var nombre = CrearNombre(nombres[i], i == Actual);
            Grid.SetRow(nombre, 1);
            Grid.SetColumnSpan(nombre, 3);
            celda.Add(nombre);

            Grid.SetColumn(celda, i);
            fila.Add(celda);
        }

        Content = fila;

        if (animar && actual is not null)
        {
            actual.Scale = 0.7;
            _ = actual.ScaleTo(1, 280, Easing.SpringOut);
        }
    }

    private static BoxView CrearLinea(bool completa) => new()
    {
        HeightRequest = 2,
        VerticalOptions = LayoutOptions.Center,
        Color = Recurso(completa ? "White" : "BlancoVelo")
    };

    private static Label CrearNombre(string texto, bool activo) => new()
    {
        Text = texto,
        FontFamily = activo ? "OpenSansSemibold" : "OpenSansRegular",
        FontSize = 12,
        TextColor = Recurso(activo ? "White" : "BlancoTexto"),
        HorizontalOptions = LayoutOptions.Center,
        LineBreakMode = LineBreakMode.TailTruncation
    };

    private (View Contenedor, View Marca) CrearCirculo(int indice)
    {
        var terminado = indice < Actual;
        var activo = indice == Actual;

        View contenido = terminado
            ? new Microsoft.Maui.Controls.Shapes.Path
            {
                Data = (Geometry)Application.Current!.Resources["IconoCheck"],
                Fill = Recurso("PrimaryDark"),
                Aspect = Stretch.Uniform,
                WidthRequest = 14,
                HeightRequest = 14,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
            : new Label
            {
                Text = (indice + 1).ToString(),
                FontFamily = "OpenSansSemibold",
                FontSize = 13,
                TextColor = Recurso(activo ? "PrimaryDark" : "White"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };

        var circulo = new Border
        {
            WidthRequest = TamanoCirculo,
            HeightRequest = TamanoCirculo,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = TamanoCirculo / 2 },
            BackgroundColor = Recurso(terminado || activo ? "White" : "BlancoVelo"),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Content = contenido
        };

        var contenedor = new Grid { WidthRequest = TamanoHalo, HeightRequest = TamanoHalo };
        if (activo)
        {
            contenedor.Add(new Border
            {
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = TamanoHalo / 2 },
                BackgroundColor = Recurso("BlancoVelo")
            });
        }
        contenedor.Add(circulo);

        return (contenedor, contenedor);
    }

    private static Color Recurso(string clave) => (Color)Application.Current!.Resources[clave];
}
