namespace AsiserApp.Comportamientos;

/// <summary>
/// Los Behaviors no heredan el BindingContext de su control; esta base lo propaga para poder enlazar propiedades.
/// </summary>
public abstract class BehaviorBase<T> : Behavior<T> where T : VisualElement
{
    protected T? AssociatedObject { get; private set; }

    protected override void OnAttachedTo(T bindable)
    {
        base.OnAttachedTo(bindable);
        AssociatedObject = bindable;
        BindingContext = bindable.BindingContext;
        bindable.BindingContextChanged += AlCambiarContexto;
    }

    protected override void OnDetachingFrom(T bindable)
    {
        bindable.BindingContextChanged -= AlCambiarContexto;
        AssociatedObject = null;
        base.OnDetachingFrom(bindable);
    }

    private void AlCambiarContexto(object? sender, EventArgs e) => BindingContext = AssociatedObject?.BindingContext;
}
