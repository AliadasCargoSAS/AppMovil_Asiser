using System.Windows.Input;

namespace AsiserApp.Controls;

public partial class PestanasDirectorio : ContentView
{
    public static readonly BindableProperty EnClientesProperty = BindableProperty.Create(nameof(EnClientes), typeof(bool), typeof(PestanasDirectorio), false,
        propertyChanged: (b, _, _) => ((PestanasDirectorio)b).Actualizar());
    public static readonly BindableProperty ComandoUsuariosProperty = BindableProperty.Create(nameof(ComandoUsuarios), typeof(ICommand), typeof(PestanasDirectorio));
    public static readonly BindableProperty ComandoClientesProperty = BindableProperty.Create(nameof(ComandoClientes), typeof(ICommand), typeof(PestanasDirectorio));

    public static readonly BindableProperty TextoUsuariosProperty = BindableProperty.Create(nameof(TextoUsuarios), typeof(string), typeof(PestanasDirectorio), "Usuarios");
    public static readonly BindableProperty TextoClientesProperty = BindableProperty.Create(nameof(TextoClientes), typeof(string), typeof(PestanasDirectorio), "Clientes");

    /// <summary>Texto de la primera y la segunda pestaña; por defecto Usuarios y Clientes.</summary>
    public string TextoUsuarios { get => (string)GetValue(TextoUsuariosProperty); set => SetValue(TextoUsuariosProperty, value); }
    public string TextoClientes { get => (string)GetValue(TextoClientesProperty); set => SetValue(TextoClientesProperty, value); }

    /// <summary>True si la pestaña activa es la segunda.</summary>
    public bool EnClientes { get => (bool)GetValue(EnClientesProperty); set => SetValue(EnClientesProperty, value); }
    public ICommand? ComandoUsuarios { get => (ICommand?)GetValue(ComandoUsuariosProperty); set => SetValue(ComandoUsuariosProperty, value); }
    public ICommand? ComandoClientes { get => (ICommand?)GetValue(ComandoClientesProperty); set => SetValue(ComandoClientesProperty, value); }

    public PestanasDirectorio()
    {
        InitializeComponent();
        Actualizar();
    }

    // La activa va en blanco con texto de marca; la otra, transparente con texto blanco.
    private void Actualizar()
    {
        var recursos = Application.Current!.Resources;
        Pintar(FondoUsuarios, EtiquetaUsuarios, !EnClientes, recursos);
        Pintar(FondoClientes, EtiquetaClientes, EnClientes, recursos);
    }

    private static void Pintar(Border fondo, Label texto, bool activa, ResourceDictionary recursos)
    {
        fondo.BackgroundColor = activa ? (Color)recursos["Surface"] : Colors.Transparent;
        texto.TextColor = (Color)recursos[activa ? "PrimaryDark" : "White"];
    }
}
