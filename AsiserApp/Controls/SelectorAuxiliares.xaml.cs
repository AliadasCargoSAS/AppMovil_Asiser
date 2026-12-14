using System.Collections.ObjectModel;
using System.ComponentModel;
using AsiserApp.Models;

namespace AsiserApp.Controls;

public partial class SelectorAuxiliares : ContentView
{
    // Tope de filas en la lista desplegada para que no se llene la pantalla; el resto se encuentra escribiendo.
    private const int MaximoResultados = 8;

    public static readonly BindableProperty OpcionesProperty = BindableProperty.Create(nameof(Opciones), typeof(IReadOnlyList<AuxiliarOpcion>), typeof(SelectorAuxiliares),
        propertyChanged: (b, viejo, nuevo) => ((SelectorAuxiliares)b).CambiarOpciones((IReadOnlyList<AuxiliarOpcion>?)viejo, (IReadOnlyList<AuxiliarOpcion>?)nuevo));

    public IReadOnlyList<AuxiliarOpcion>? Opciones { get => (IReadOnlyList<AuxiliarOpcion>?)GetValue(OpcionesProperty); set => SetValue(OpcionesProperty, value); }

    public ObservableCollection<AuxiliarOpcion> Elegidos { get; } = [];
    public ObservableCollection<AuxiliarOpcion> Resultados { get; } = [];

    private bool _abierto;

    public SelectorAuxiliares() => InitializeComponent();

    private void CambiarOpciones(IReadOnlyList<AuxiliarOpcion>? viejo, IReadOnlyList<AuxiliarOpcion>? nuevo)
    {
        foreach (var opcion in viejo ?? [])
            opcion.PropertyChanged -= AlCambiarOpcion;
        foreach (var opcion in nuevo ?? [])
            opcion.PropertyChanged += AlCambiarOpcion;

        Entrada.Text = string.Empty;
        _abierto = false;
        Actualizar();
    }

    private void AlCambiarOpcion(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(AuxiliarOpcion.Seleccionado) or nameof(AuxiliarOpcion.Ocupado))) return;

        // Al agregar desde la búsqueda se limpia el texto para buscar al siguiente.
        if (sender is AuxiliarOpcion { Seleccionado: true } && !string.IsNullOrEmpty(Entrada.Text))
            Entrada.Text = string.Empty;
        Actualizar();
    }

    private void AlCambiarTexto(object? sender, TextChangedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(e.NewTextValue)) _abierto = true;
        Actualizar();
    }

    private void AlTocarFlecha(object? sender, TappedEventArgs e)
    {
        _abierto = !_abierto;
        Actualizar();
    }

    private void Actualizar()
    {
        var opciones = Opciones ?? [];

        Sincronizar(Elegidos, opciones.Where(o => o.Seleccionado).ToList());

        var consulta = Busqueda.Normalizar(Entrada.Text);
        // Primero los libres; los ocupados quedan al final para que se vea por qué no están disponibles.
        var coincidencias = opciones.Where(o => !o.Seleccionado && Busqueda.Coincide(consulta, o.TextoBusqueda))
            .OrderBy(o => o.EstaOcupado).ToList();
        Sincronizar(Resultados, _abierto ? coincidencias.Take(MaximoResultados).ToList() : []);

        Lista.IsVisible = _abierto;
        Flecha.Rotation = _abierto ? -90 : 90;

        var restantes = coincidencias.Count - Resultados.Count;
        Pie.Text = opciones.Count == 0 ? "No hay auxiliares activos. Créalos en Usuarios."
            : coincidencias.Count == 0 ? (consulta.Length > 0 ? "Ningún auxiliar coincide con la búsqueda." : "Ya elegiste a todos los auxiliares.")
            : restantes > 0 ? $"{restantes} más. Escribe para encontrarlos."
            : string.Empty;
        Pie.IsVisible = _abierto && Pie.Text.Length > 0;
    }

    // Reemplaza el contenido solo si cambió, para no redibujar la lista en cada letra.
    private static void Sincronizar(ObservableCollection<AuxiliarOpcion> destino, List<AuxiliarOpcion> nuevos)
    {
        if (destino.SequenceEqual(nuevos)) return;
        destino.Clear();
        foreach (var item in nuevos)
            destino.Add(item);
    }
}
