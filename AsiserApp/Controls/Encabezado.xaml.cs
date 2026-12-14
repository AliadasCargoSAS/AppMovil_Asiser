using System.Windows.Input;

namespace AsiserApp.Controls;

public partial class Encabezado : ContentView
{
    public static readonly BindableProperty TituloProperty = BindableProperty.Create(nameof(Titulo), typeof(string), typeof(Encabezado), string.Empty);
    public static readonly BindableProperty SubtituloProperty = BindableProperty.Create(nameof(Subtitulo), typeof(string), typeof(Encabezado), string.Empty);
    public static readonly BindableProperty MostrarAtrasProperty = BindableProperty.Create(nameof(MostrarAtras), typeof(bool), typeof(Encabezado), false);
    public static readonly BindableProperty ComandoAtrasProperty = BindableProperty.Create(nameof(ComandoAtras), typeof(ICommand), typeof(Encabezado));
    public static readonly BindableProperty ExtraProperty = BindableProperty.Create(nameof(Extra), typeof(View), typeof(Encabezado),
        propertyChanged: (b, _, nuevo) =>
        {
            var encabezado = (Encabezado)b;
            encabezado.Ranura.Content = (View?)nuevo;
            encabezado.Ranura.IsVisible = nuevo is not null;
        });

    public string Titulo { get => (string)GetValue(TituloProperty); set => SetValue(TituloProperty, value); }
    public string Subtitulo { get => (string)GetValue(SubtituloProperty); set => SetValue(SubtituloProperty, value); }
    public bool MostrarAtras { get => (bool)GetValue(MostrarAtrasProperty); set => SetValue(MostrarAtrasProperty, value); }
    public ICommand? ComandoAtras { get => (ICommand?)GetValue(ComandoAtrasProperty); set => SetValue(ComandoAtrasProperty, value); }

    /// <summary>Contenido propio de la pantalla debajo del título: pasos, cifras o datos de la persona.</summary>
    public View? Extra { get => (View?)GetValue(ExtraProperty); set => SetValue(ExtraProperty, value); }

    public Encabezado() => InitializeComponent();
}
