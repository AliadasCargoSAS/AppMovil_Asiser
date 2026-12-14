using System.Collections;
using AsiserApp.Shared.Servicios;
using Microsoft.Maui.Controls.Shapes;

namespace AsiserApp.Controls;

public partial class CampoSeleccion : ContentView
{
    public static readonly BindableProperty EtiquetaProperty = BindableProperty.Create(nameof(Etiqueta), typeof(string), typeof(CampoSeleccion), string.Empty);
    public static readonly BindableProperty IconoProperty = BindableProperty.Create(nameof(Icono), typeof(Geometry), typeof(CampoSeleccion),
        propertyChanged: (b, _, nuevo) => ((CampoSeleccion)b).FiguraIcono.IsVisible = nuevo is not null);
    public static readonly BindableProperty ItemsProperty = BindableProperty.Create(nameof(Items), typeof(IList), typeof(CampoSeleccion));
    public static readonly BindableProperty SeleccionadoProperty = BindableProperty.Create(nameof(Seleccionado), typeof(object), typeof(CampoSeleccion), defaultBindingMode: BindingMode.TwoWay,
        propertyChanged: (b, _, _) => ((CampoSeleccion)b).ActualizarMarcador());
    public static readonly BindableProperty ErrorProperty = BindableProperty.Create(nameof(Error), typeof(string), typeof(CampoSeleccion),
        propertyChanged: (b, _, nuevo) => ((CampoSeleccion)b).EtiquetaError.IsVisible = !string.IsNullOrEmpty((string?)nuevo));

    public string Etiqueta { get => (string)GetValue(EtiquetaProperty); set => SetValue(EtiquetaProperty, value); }
    public Geometry? Icono { get => (Geometry?)GetValue(IconoProperty); set => SetValue(IconoProperty, value); }
    public IList? Items { get => (IList?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public object? Seleccionado { get => GetValue(SeleccionadoProperty); set => SetValue(SeleccionadoProperty, value); }
    public string? Error { get => (string?)GetValue(ErrorProperty); set => SetValue(ErrorProperty, value); }

    public CampoSeleccion()
    {
        InitializeComponent();
        Selector.ItemDisplayBinding = new Binding(nameof(CatalogoItem.Nombre));
        ActualizarMarcador();
    }

    private void ActualizarMarcador() =>
        Marcador.IsVisible = DeviceInfo.Platform == DevicePlatform.WinUI && Seleccionado is null;
}
