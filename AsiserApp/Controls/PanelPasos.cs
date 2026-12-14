namespace AsiserApp.Controls;

// Contenedor de un formulario por pasos: desliza el contenido según se avance o se retroceda.
public class PanelPasos : ContentView
{
    private const double Desplazamiento = 28;
    private const uint Duracion = 240;

    public static readonly BindableProperty PasoProperty = BindableProperty.Create(nameof(Paso), typeof(int), typeof(PanelPasos), 0,
        propertyChanged: (b, anterior, nuevo) => ((PanelPasos)b).Animar(avanza: (int)nuevo > (int)anterior));

    public int Paso { get => (int)GetValue(PasoProperty); set => SetValue(PasoProperty, value); }

    private void Animar(bool avanza)
    {
        if (Content is not { } contenido)
            return;

        contenido.CancelAnimations();
        contenido.Opacity = 0;
        contenido.TranslationX = avanza ? Desplazamiento : -Desplazamiento;
        _ = contenido.FadeTo(1, Duracion, Easing.CubicOut);
        _ = contenido.TranslateTo(0, 0, Duracion, Easing.CubicOut);
    }
}
