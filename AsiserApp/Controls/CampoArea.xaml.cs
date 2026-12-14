namespace AsiserApp.Controls;

public partial class CampoArea : ContentView
{
    public static readonly BindableProperty EtiquetaProperty = BindableProperty.Create(nameof(Etiqueta), typeof(string), typeof(CampoArea), string.Empty);
    public static readonly BindableProperty AyudaProperty = BindableProperty.Create(nameof(Ayuda), typeof(string), typeof(CampoArea), string.Empty);
    public static readonly BindableProperty TextoProperty = BindableProperty.Create(nameof(Texto), typeof(string), typeof(CampoArea), string.Empty, BindingMode.TwoWay);
    public static readonly BindableProperty ErrorProperty = BindableProperty.Create(nameof(Error), typeof(string), typeof(CampoArea),
        propertyChanged: (b, _, nuevo) => ((CampoArea)b).EtiquetaError.IsVisible = !string.IsNullOrEmpty((string?)nuevo));

    public string Etiqueta { get => (string)GetValue(EtiquetaProperty); set => SetValue(EtiquetaProperty, value); }
    public string Ayuda { get => (string)GetValue(AyudaProperty); set => SetValue(AyudaProperty, value); }
    public string Texto { get => (string)GetValue(TextoProperty); set => SetValue(TextoProperty, value); }
    public string? Error { get => (string?)GetValue(ErrorProperty); set => SetValue(ErrorProperty, value); }

    public CampoArea() => InitializeComponent();
}
