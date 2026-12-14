using System.Windows.Input;

namespace AsiserApp.Controls;

public partial class TarjetaServicio : ContentView
{
    public static readonly BindableProperty ComandoProperty = BindableProperty.Create(nameof(Comando), typeof(ICommand), typeof(TarjetaServicio));
    public static readonly BindableProperty ComandoCancelarProperty = BindableProperty.Create(nameof(ComandoCancelar), typeof(ICommand), typeof(TarjetaServicio));
    public static readonly BindableProperty ComandoEliminarProperty = BindableProperty.Create(nameof(ComandoEliminar), typeof(ICommand), typeof(TarjetaServicio));

    public ICommand? Comando { get => (ICommand?)GetValue(ComandoProperty); set => SetValue(ComandoProperty, value); }
    public ICommand? ComandoCancelar { get => (ICommand?)GetValue(ComandoCancelarProperty); set => SetValue(ComandoCancelarProperty, value); }
    public ICommand? ComandoEliminar { get => (ICommand?)GetValue(ComandoEliminarProperty); set => SetValue(ComandoEliminarProperty, value); }

    public TarjetaServicio() => InitializeComponent();
}
