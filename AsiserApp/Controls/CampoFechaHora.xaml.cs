namespace AsiserApp.Controls;

public partial class CampoFechaHora : ContentView
{
    public static readonly BindableProperty EtiquetaProperty = BindableProperty.Create(nameof(Etiqueta), typeof(string), typeof(CampoFechaHora), string.Empty);
    public static readonly BindableProperty FechaProperty = BindableProperty.Create(nameof(Fecha), typeof(DateTime), typeof(CampoFechaHora), DateTime.Today, BindingMode.TwoWay);
    public static readonly BindableProperty HoraProperty = BindableProperty.Create(nameof(Hora), typeof(TimeSpan), typeof(CampoFechaHora), TimeSpan.Zero, BindingMode.TwoWay);

    public string Etiqueta { get => (string)GetValue(EtiquetaProperty); set => SetValue(EtiquetaProperty, value); }
    public DateTime Fecha { get => (DateTime)GetValue(FechaProperty); set => SetValue(FechaProperty, value); }
    public TimeSpan Hora { get => (TimeSpan)GetValue(HoraProperty); set => SetValue(HoraProperty, value); }

    public CampoFechaHora() => InitializeComponent();
}
