namespace AsiserApp.Controls;

public partial class CifraEncabezado : ContentView
{
    public static readonly BindableProperty ValorProperty = BindableProperty.Create(nameof(Valor), typeof(string), typeof(CifraEncabezado), "0");
    public static readonly BindableProperty TituloProperty = BindableProperty.Create(nameof(Titulo), typeof(string), typeof(CifraEncabezado), string.Empty);

    public string Valor { get => (string)GetValue(ValorProperty); set => SetValue(ValorProperty, value); }
    public string Titulo { get => (string)GetValue(TituloProperty); set => SetValue(TituloProperty, value); }

    public CifraEncabezado() => InitializeComponent();
}
