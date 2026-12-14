using System.Windows.Input;

namespace AsiserApp.Controls;

public partial class ChipFiltro : ContentView
{
    public static readonly BindableProperty TextoProperty = BindableProperty.Create(nameof(Texto), typeof(string), typeof(ChipFiltro), string.Empty);
    public static readonly BindableProperty SeleccionadoProperty = BindableProperty.Create(nameof(Seleccionado), typeof(bool), typeof(ChipFiltro), false,
        propertyChanged: (b, _, _) => ((ChipFiltro)b).Actualizar());
    public static readonly BindableProperty ComandoProperty = BindableProperty.Create(nameof(Comando), typeof(ICommand), typeof(ChipFiltro));
    public static readonly BindableProperty ParametroProperty = BindableProperty.Create(nameof(Parametro), typeof(object), typeof(ChipFiltro));

    public string Texto { get => (string)GetValue(TextoProperty); set => SetValue(TextoProperty, value); }
    public bool Seleccionado { get => (bool)GetValue(SeleccionadoProperty); set => SetValue(SeleccionadoProperty, value); }
    public ICommand? Comando { get => (ICommand?)GetValue(ComandoProperty); set => SetValue(ComandoProperty, value); }
    public object? Parametro { get => GetValue(ParametroProperty); set => SetValue(ParametroProperty, value); }

    public ChipFiltro()
    {
        InitializeComponent();
        Actualizar();
    }

    private void Actualizar()
    {
        var recursos = Application.Current!.Resources;
        Marco.BackgroundColor = (Color)recursos[Seleccionado ? "PrimaryDark" : "Surface"];
        Marco.Stroke = (Color)recursos[Seleccionado ? "PrimaryDark" : "Border"];
        Leyenda.TextColor = (Color)recursos[Seleccionado ? "White" : "TextSecondary"];
    }
}
