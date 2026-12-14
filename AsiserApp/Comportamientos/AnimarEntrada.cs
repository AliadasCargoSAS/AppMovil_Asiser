namespace AsiserApp.Comportamientos;

/// <summary>
/// Hace aparecer el elemento deslizándose hacia arriba con un fundido. Con <see cref="Retraso"/> se escalonan varios elementos.
/// </summary>
public class AnimarEntrada : BehaviorBase<VisualElement>
{
    public int Retraso { get; set; }
    public double Desplazamiento { get; set; } = 32;
    public uint Duracion { get; set; } = 550;

    protected override void OnAttachedTo(VisualElement bindable)
    {
        base.OnAttachedTo(bindable);
        bindable.Opacity = 0;
        bindable.TranslationY = Desplazamiento;
        bindable.Loaded += AlCargar;
    }

    protected override void OnDetachingFrom(VisualElement bindable)
    {
        bindable.Loaded -= AlCargar;
        base.OnDetachingFrom(bindable);
    }

    private async void AlCargar(object? sender, EventArgs e)
    {
        if (sender is not VisualElement elemento)
            return;

        elemento.Loaded -= AlCargar;
        await Task.Delay(Retraso);
        await Task.WhenAll(
            elemento.FadeTo(1, Duracion, Easing.CubicOut),
            elemento.TranslateTo(0, 0, Duracion, Easing.CubicOut));
    }
}
