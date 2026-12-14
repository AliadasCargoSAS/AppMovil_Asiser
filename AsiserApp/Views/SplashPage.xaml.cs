using AsiserApp.ViewModels;

namespace AsiserApp.Views;

// El code-behind solo coordina la animación de entrada (lógica de presentación);
// la decisión de a dónde navegar vive en SplashViewModel.
public partial class SplashPage : ContentPage
{
    private readonly SplashViewModel _viewModel;
    private bool _animado;

    public SplashPage(SplashViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        PrepararEstadoInicial();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_animado) return;
        _animado = true;

        await AnimarLogoAsync();
        await _viewModel.ContinuarCommand.ExecuteAsync(null);
    }

    private void PrepararEstadoInicial()
    {
        Cuadro.Opacity = 0;
        Cuadro.TranslationX = -170;
        Cuadro.TranslationY = -170;
        Cuadro.Rotation = -180;
        Cuadro.Scale = 0.3;

        Pieza.Opacity = 0;
        Pieza.TranslationX = 190;
        Pieza.TranslationY = 190;
        Pieza.Scale = 0.6;

        Onda.Scale = 0;
        Onda.Opacity = 0.6;

        Texto.Opacity = 0;
        Texto.TranslationY = 24;
    }

    private async Task AnimarLogoAsync()
    {
        await Task.Delay(250);

        // 1. Las dos piezas del símbolo llegan desde esquinas opuestas.
        var cuadro = Task.WhenAll(
            Cuadro.FadeTo(1, 300),
            Cuadro.TranslateTo(0, 0, 750, Easing.CubicOut),
            Cuadro.RotateTo(0, 750, Easing.CubicOut),
            Cuadro.ScaleTo(1, 750, Easing.CubicOut));

        await Task.Delay(150);

        var pieza = Task.WhenAll(
            Pieza.FadeTo(1, 300),
            Pieza.TranslateTo(0, 0, 700, Easing.CubicOut),
            Pieza.ScaleTo(1, 700, Easing.CubicOut));

        await Task.WhenAll(cuadro, pieza);

        // 2. Al encajar: pulso del símbolo y una onda que se expande.
        _ = Task.WhenAll(
            Onda.ScaleTo(3, 800, Easing.CubicOut),
            Onda.FadeTo(0, 800, Easing.CubicIn));
        await Simbolo.ScaleTo(1.08, 120, Easing.CubicOut);
        await Simbolo.ScaleTo(1, 350, Easing.SpringOut);

        // 3. Aparece el nombre y los puntos de carga.
        await Task.WhenAll(
            Texto.FadeTo(1, 450, Easing.CubicOut),
            Texto.TranslateTo(0, 0, 450, Easing.CubicOut));

        await Puntos.FadeTo(1, 200);
        await AnimarPuntosAsync(vueltas: 2);

        // 4. Salida suave hacia la siguiente pantalla.
        await Task.WhenAll(
            Contenido.FadeTo(0, 300, Easing.CubicIn),
            Contenido.ScaleTo(1.08, 300, Easing.CubicIn));
    }

    private async Task AnimarPuntosAsync(int vueltas)
    {
        var puntos = new VisualElement[] { Punto1, Punto2, Punto3 };
        for (var i = 0; i < vueltas; i++)
        {
            foreach (var punto in puntos)
            {
                await punto.TranslateTo(0, -8, 120, Easing.CubicOut);
                _ = punto.TranslateTo(0, 0, 160, Easing.BounceOut);
            }
        }
        await Task.Delay(160);
    }
}
