using System.Windows.Input;

namespace AsiserApp.Controls;

public partial class AvisoError : ContentView
{
    public static readonly BindableProperty MensajeProperty = BindableProperty.Create(nameof(Mensaje), typeof(string), typeof(AvisoError),
        propertyChanged: (b, _, nuevo) => ((AvisoError)b).IsVisible = !string.IsNullOrEmpty((string?)nuevo));
    public static readonly BindableProperty ComandoProperty = BindableProperty.Create(nameof(Comando), typeof(ICommand), typeof(AvisoError),
        propertyChanged: (b, _, nuevo) => ((AvisoError)b).Reintentar.IsVisible = nuevo is not null);

    public string? Mensaje { get => (string?)GetValue(MensajeProperty); set => SetValue(MensajeProperty, value); }
    public ICommand? Comando { get => (ICommand?)GetValue(ComandoProperty); set => SetValue(ComandoProperty, value); }

    public AvisoError() => InitializeComponent();
}
