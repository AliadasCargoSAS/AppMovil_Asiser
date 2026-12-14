namespace AsiserApp.Controls;

public partial class FondoMarca : ContentView
{
    private const string NombreAnimacion = "Flotar";

    public FondoMarca()
    {
        InitializeComponent();
        Loaded += (_, _) => Iniciar();
        Unloaded += (_, _) => Detener();
    }

    private void Iniciar()
    {
        Flotar(Figura1, desplazamiento: 14, giro: 6, duracion: 7000);
        Flotar(Figura2, desplazamiento: -18, giro: -10, duracion: 5200);
        Flotar(Figura3, desplazamiento: -12, giro: 8, duracion: 8000);
        Flotar(Figura4, desplazamiento: 16, giro: -14, duracion: 6000);
    }

    private void Detener()
    {
        foreach (var figura in new[] { Figura1, Figura2, Figura3, Figura4 })
            figura.AbortAnimation(NombreAnimacion);
    }

    // Movimiento de ida y vuelta (seno) que se repite indefinidamente.
    private static void Flotar(VisualElement figura, double desplazamiento, double giro, uint duracion)
    {
        var rotacionBase = figura.Rotation;
        var animacion = new Animation(t =>
        {
            var onda = Math.Sin(t * Math.PI * 2);
            figura.TranslationY = onda * desplazamiento;
            figura.Rotation = rotacionBase + onda * giro;
        });
        animacion.Commit(figura, NombreAnimacion, length: duracion, easing: Easing.Linear, repeat: () => true);
    }
}
