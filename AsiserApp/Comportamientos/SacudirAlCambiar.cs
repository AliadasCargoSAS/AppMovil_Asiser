namespace AsiserApp.Comportamientos;

/// <summary>
/// Sacude el elemento horizontalmente cada vez que <see cref="Disparador"/> cambia a un valor no vacío.
/// Se usa para llamar la atención sobre un error (p. ej. clave incorrecta).
/// </summary>
public class SacudirAlCambiar : BehaviorBase<VisualElement>
{
    public static readonly BindableProperty DisparadorProperty = BindableProperty.Create(
        nameof(Disparador), typeof(object), typeof(SacudirAlCambiar), propertyChanged: AlCambiarDisparador);

    public object? Disparador
    {
        get => GetValue(DisparadorProperty);
        set => SetValue(DisparadorProperty, value);
    }

    private static async void AlCambiarDisparador(BindableObject bindable, object? anterior, object? nuevo)
    {
        if (bindable is not SacudirAlCambiar comportamiento || comportamiento.AssociatedObject is not { } elemento)
            return;
        if (nuevo is null || (nuevo is string texto && string.IsNullOrEmpty(texto)))
            return;

        // Es solo un efecto: si el equipo no permite vibrar o animar, el error igual se muestra.
        try { HapticFeedback.Default.Perform(HapticFeedbackType.LongPress); }
        catch (Exception) { }

        try
        {
            foreach (var x in new double[] { -14, 12, -9, 7, -4, 0 })
                await elemento.TranslateTo(x, elemento.TranslationY, 55, Easing.SinInOut);
        }
        catch (Exception) { }
    }
}
