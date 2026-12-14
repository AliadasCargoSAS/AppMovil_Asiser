using System.Windows.Input;

namespace AsiserApp.Controls;

public partial class VisorFoto : ContentView
{
    public static readonly BindableProperty FotoProperty = BindableProperty.Create(nameof(Foto), typeof(byte[]), typeof(VisorFoto));
    public static readonly BindableProperty ComandoCerrarProperty = BindableProperty.Create(nameof(ComandoCerrar), typeof(ICommand), typeof(VisorFoto));

    public byte[]? Foto { get => (byte[]?)GetValue(FotoProperty); set => SetValue(FotoProperty, value); }
    public ICommand? ComandoCerrar { get => (ICommand?)GetValue(ComandoCerrarProperty); set => SetValue(ComandoCerrarProperty, value); }

    public VisorFoto() => InitializeComponent();
}
