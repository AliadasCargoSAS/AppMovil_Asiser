using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;

namespace AsiserApp.Controls;

public partial class CampoTexto : ContentView
{
    public static readonly BindableProperty EtiquetaProperty = BindableProperty.Create(nameof(Etiqueta), typeof(string), typeof(CampoTexto), string.Empty);
    public static readonly BindableProperty TextoProperty = BindableProperty.Create(nameof(Texto), typeof(string), typeof(CampoTexto), string.Empty, BindingMode.TwoWay, propertyChanged: (b, _, _) => ((CampoTexto)b).ActualizarEtiqueta());
    public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(nameof(Placeholder), typeof(string), typeof(CampoTexto), string.Empty);
    public static readonly BindableProperty IconoProperty = BindableProperty.Create(nameof(Icono), typeof(Geometry), typeof(CampoTexto));
    public static readonly BindableProperty ErrorProperty = BindableProperty.Create(nameof(Error), typeof(string), typeof(CampoTexto), propertyChanged: (b, _, _) => ((CampoTexto)b).ActualizarEstado());
    public static readonly BindableProperty EsClaveProperty = BindableProperty.Create(nameof(EsClave), typeof(bool), typeof(CampoTexto), false);
    public static readonly BindableProperty TecladoProperty = BindableProperty.Create(nameof(Teclado), typeof(Keyboard), typeof(CampoTexto), Keyboard.Default);
    public static readonly BindableProperty LongitudMaximaProperty = BindableProperty.Create(nameof(LongitudMaxima), typeof(int), typeof(CampoTexto), int.MaxValue);
    public static readonly BindableProperty TipoRetornoProperty = BindableProperty.Create(nameof(TipoRetorno), typeof(ReturnType), typeof(CampoTexto), ReturnType.Next);
    public static readonly BindableProperty ComandoRetornoProperty = BindableProperty.Create(nameof(ComandoRetorno), typeof(ICommand), typeof(CampoTexto));

    public string Etiqueta { get => (string)GetValue(EtiquetaProperty); set => SetValue(EtiquetaProperty, value); }
    public string Texto { get => (string)GetValue(TextoProperty); set => SetValue(TextoProperty, value); }
    public string Placeholder { get => (string)GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }
    public Geometry? Icono { get => (Geometry?)GetValue(IconoProperty); set => SetValue(IconoProperty, value); }
    public string? Error { get => (string?)GetValue(ErrorProperty); set => SetValue(ErrorProperty, value); }
    public bool EsClave { get => (bool)GetValue(EsClaveProperty); set => SetValue(EsClaveProperty, value); }
    public Keyboard Teclado { get => (Keyboard)GetValue(TecladoProperty); set => SetValue(TecladoProperty, value); }
    public int LongitudMaxima { get => (int)GetValue(LongitudMaximaProperty); set => SetValue(LongitudMaximaProperty, value); }
    public ReturnType TipoRetorno { get => (ReturnType)GetValue(TipoRetornoProperty); set => SetValue(TipoRetornoProperty, value); }
    public ICommand? ComandoRetorno { get => (ICommand?)GetValue(ComandoRetornoProperty); set => SetValue(ComandoRetornoProperty, value); }

    // Posición de la etiqueta: en reposo queda a la altura del texto (después del ícono);
    // flotando se apoya sobre el borde superior del marco, más pequeña.
    private const double ReposoX = 42, FlotanteX = 10, FlotanteY = -27, EscalaFlotante = 0.8;
    private const uint DuracionEtiqueta = 180;

    private bool _claveVisible;
    private bool? _flotando;

    public CampoTexto()
    {
        InitializeComponent();
        Entrada.Focused += (_, _) => ActualizarEstado();
        Entrada.Unfocused += (_, _) => ActualizarEstado();
        Loaded += (_, _) => ActualizarEstado();
    }

    private bool TieneError => !string.IsNullOrEmpty(Error);

    // Borde, ícono y etiqueta según el estado: error (rojo), enfocado (azul de marca) o normal.
    private void ActualizarEstado()
    {
        var recursos = Application.Current!.Resources;
        var color = TieneError ? "Error" : Entrada.IsFocused ? "Primary" : null;

        Marco.Stroke = (Color)recursos[color ?? "Border"];
        Marco.StrokeThickness = color is null ? 1.5 : 2;
        IconoCampo.Fill = (Color)recursos[color ?? "Gray400"];
        EtiquetaFlotante.TextColor = (Color)recursos[color ?? "TextSecondary"];
        ActualizarEtiqueta();

        if (TieneError && !EtiquetaError.IsVisible)
        {
            EtiquetaError.Opacity = 0;
            EtiquetaError.IsVisible = true;
            _ = EtiquetaError.FadeTo(1, 200);
        }
        else if (!TieneError)
        {
            EtiquetaError.IsVisible = false;
        }
    }

    // La etiqueta sube al enfocar o si hay texto; baja solo si el campo queda vacío y sin foco.
    // El placeholder se muestra únicamente con la etiqueta arriba, para que no se encimen.
    private void ActualizarEtiqueta()
    {
        var flotar = Entrada.IsFocused || !string.IsNullOrEmpty(Texto);
        Entrada.Placeholder = flotar ? Placeholder : string.Empty;
        if (_flotando == flotar) return;

        var animar = _flotando is not null;
        _flotando = flotar;

        var x = flotar ? FlotanteX : ReposoX;
        var y = flotar ? FlotanteY : 0;
        var escala = flotar ? EscalaFlotante : 1;

        EtiquetaFlotante.CancelAnimations();
        if (!animar)
        {
            EtiquetaFlotante.TranslationX = x;
            EtiquetaFlotante.TranslationY = y;
            EtiquetaFlotante.Scale = escala;
            return;
        }

        _ = EtiquetaFlotante.TranslateTo(x, y, DuracionEtiqueta, Easing.CubicOut);
        _ = EtiquetaFlotante.ScaleTo(escala, DuracionEtiqueta, Easing.CubicOut);
    }

    private async void AlTocarVer(object? sender, TappedEventArgs e)
    {
        _claveVisible = !_claveVisible;
        Entrada.IsPassword = !_claveVisible;
        IconoVer.Data = (Geometry)Application.Current!.Resources[_claveVisible ? "IconoOjoTachado" : "IconoOjo"];
        await IconoVer.ScaleTo(0.75, 80);
        await IconoVer.ScaleTo(1, 120, Easing.SpringOut);
    }

    public void Enfocar() => Entrada.Focus();
}
