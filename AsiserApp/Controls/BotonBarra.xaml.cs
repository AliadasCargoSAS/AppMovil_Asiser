using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;

namespace AsiserApp.Controls;

public partial class BotonBarra : ContentView
{
    public static readonly BindableProperty TextoProperty = BindableProperty.Create(nameof(Texto), typeof(string), typeof(BotonBarra), string.Empty);
    public static readonly BindableProperty IconoProperty = BindableProperty.Create(nameof(Icono), typeof(Geometry), typeof(BotonBarra));
    public static readonly BindableProperty ActivoProperty = BindableProperty.Create(nameof(Activo), typeof(bool), typeof(BotonBarra), false,
        propertyChanged: (b, _, _) => ((BotonBarra)b).Actualizar(animar: true));
    public static readonly BindableProperty ResaltadoProperty = BindableProperty.Create(nameof(Resaltado), typeof(bool), typeof(BotonBarra), false,
        propertyChanged: (b, _, _) => ((BotonBarra)b).Actualizar());
    public static readonly BindableProperty ComandoProperty = BindableProperty.Create(nameof(Comando), typeof(ICommand), typeof(BotonBarra));
    public static readonly BindableProperty ParametroProperty = BindableProperty.Create(nameof(Parametro), typeof(object), typeof(BotonBarra));

    public string Texto { get => (string)GetValue(TextoProperty); set => SetValue(TextoProperty, value); }
    public Geometry? Icono { get => (Geometry?)GetValue(IconoProperty); set => SetValue(IconoProperty, value); }
    public bool Activo { get => (bool)GetValue(ActivoProperty); set => SetValue(ActivoProperty, value); }
    public bool Resaltado { get => (bool)GetValue(ResaltadoProperty); set => SetValue(ResaltadoProperty, value); }
    public ICommand? Comando { get => (ICommand?)GetValue(ComandoProperty); set => SetValue(ComandoProperty, value); }
    public object? Parametro { get => GetValue(ParametroProperty); set => SetValue(ParametroProperty, value); }

    public BotonBarra()
    {
        InitializeComponent();
        Actualizar();
    }

    private void Actualizar(bool animar = false)
    {
        var recursos = Application.Current!.Resources;
        var marca = (Color)recursos["Primary"];
        var blanco = (Color)recursos["White"];
        var color = Activo ? marca : (Color)recursos["TextSecondary"];

        Circulo.IsVisible = Resaltado;
        Circulo.Background = Activo ? (Brush)recursos["GradienteMarca"] : new SolidColorBrush((Color)recursos["Surface"]);
        Circulo.Stroke = new SolidColorBrush(Activo ? blanco : (Color)recursos["Border"]);
        Pildora.IsVisible = Activo && !Resaltado;

        // El botón resaltado dibuja su ícono dentro del círculo; los demás, sobre la leyenda.
        Figura.IsVisible = !Resaltado;
        Figura.Fill = Activo ? blanco : color;
        FiguraCentral.Fill = Activo ? blanco : marca;
        Leyenda.TextColor = color;

        if (animar && Activo)
        {
            View objetivo = Resaltado ? Circulo : Pildora;
            objetivo.Scale = 0.8;
            _ = objetivo.ScaleTo(1, 240, Easing.SpringOut);
        }
    }
}
