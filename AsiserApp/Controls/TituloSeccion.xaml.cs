using System.Windows.Input;

namespace AsiserApp.Controls;

public partial class TituloSeccion : ContentView
{
    public static readonly BindableProperty TituloProperty = BindableProperty.Create(nameof(Titulo), typeof(string), typeof(TituloSeccion), string.Empty);
    public static readonly BindableProperty AccionProperty = BindableProperty.Create(nameof(Accion), typeof(string), typeof(TituloSeccion),
        propertyChanged: (b, _, nuevo) => ((TituloSeccion)b).EtiquetaAccion.IsVisible = !string.IsNullOrEmpty((string?)nuevo));
    public static readonly BindableProperty ComandoProperty = BindableProperty.Create(nameof(Comando), typeof(ICommand), typeof(TituloSeccion));
    public static readonly BindableProperty ParametroProperty = BindableProperty.Create(nameof(Parametro), typeof(object), typeof(TituloSeccion));

    public string Titulo { get => (string)GetValue(TituloProperty); set => SetValue(TituloProperty, value); }
    public string? Accion { get => (string?)GetValue(AccionProperty); set => SetValue(AccionProperty, value); }
    public ICommand? Comando { get => (ICommand?)GetValue(ComandoProperty); set => SetValue(ComandoProperty, value); }
    public object? Parametro { get => GetValue(ParametroProperty); set => SetValue(ParametroProperty, value); }

    public TituloSeccion() => InitializeComponent();
}
